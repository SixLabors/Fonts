// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using SixLabors.Fonts.Tables;
using SixLabors.Fonts.Tables.AdvancedTypographic;
using SixLabors.Fonts.Tables.Woff;

namespace SixLabors.Fonts;

/// <summary>
/// Reads the table directory of a font and loads the font tables on request.
/// The reader supports OpenType, WOFF 1 and WOFF 2 containers.
/// </summary>
internal sealed class FontReader : IDisposable
{
    /// <summary>
    /// The largest accepted ratio of the decompressed WOFF 2 table data length to the file length.
    /// The WOFF 2 reference decoder uses the same limit.
    /// See: <see href="https://github.com/google/woff2/blob/master/src/woff2_dec.cc"/>.
    /// </summary>
    private const uint MaxWoff2CompressionRatio = 100;

    /// <summary>
    /// The length of the pooled buffer for each read of decompressed WOFF 2 data.
    /// The value sets only the size of each read. It does not change the limits on the data.
    /// </summary>
    private const int CopyBufferLength = 64 * 1024;

    private readonly Stream stream;
    private readonly Dictionary<Type, Table> loadedTables = new();
    private readonly TableLoader loader;

    private readonly bool isOwnedStream;
    private bool isDisposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="FontReader"/> class.
    /// Reads the table directory and prepares the data source for table reads.
    /// </summary>
    /// <param name="stream">The stream that contains the font.</param>
    /// <param name="loader">The loader that maps font table types to table tags.</param>
    internal FontReader(Stream stream, TableLoader loader)
    {
        this.loader = loader;

        Func<BigEndianBinaryReader, TableHeader> loadHeader = TableHeader.Read;

        this.stream = stream;
        using BigEndianBinaryReader reader = new(stream, true);

        // The first four bytes identify the font container.
        uint version = reader.ReadUInt32();
        ushort tableCount;
        if (version == 0x774F4646)
        {
            // 'wOFF' identifies WOFF 1.
            this.TableFormat = TableFormat.Woff;

            // WOFFHeader
            // UInt32 | signature      | 0x774F4646 'wOFF'
            // UInt32 | flavor         | The "sfnt version" of the input font.
            // UInt32 | length         | Total size of the WOFF file.
            // UInt16 | numTables      | Number of entries in directory of font tables.
            // UInt16 | reserved       | Reserved; set to zero.
            // UInt32 | totalSfntSize  | Total size needed for the uncompressed font data, including the sfnt header, directory, and font tables(including padding).
            // UInt16 | majorVersion   | Major version of the WOFF file.
            // UInt16 | minorVersion   | Minor version of the WOFF file.
            // UInt32 | metaOffset     | Offset to metadata block, from beginning of WOFF file.
            // UInt32 | metaLength     | Length of compressed metadata block.
            // UInt32 | metaOrigLength | Uncompressed size of metadata block.
            // UInt32 | privOffset     | Offset to private data block, from beginning of WOFF file.
            // UInt32 | privLength     | Length of private data block.
            uint flavor = reader.ReadUInt32();
            this.OutlineType = GetOutlineType(flavor);
            uint length = reader.ReadUInt32();
            tableCount = reader.ReadUInt16();
            ushort reserved = reader.ReadUInt16();
            uint totalSfntSize = reader.ReadUInt32();
            ushort majorVersion = reader.ReadUInt16();
            ushort minorVersion = reader.ReadUInt16();
            uint metaOffset = reader.ReadUInt32();
            uint metaLength = reader.ReadUInt32();
            uint metaOrigLength = reader.ReadUInt32();
            uint privOffset = reader.ReadUInt32();
            uint privLength = reader.ReadUInt32();
            this.CompressedTableData = true;
            loadHeader = WoffTableHeader.Read;
        }
        else if (version == 0x774F4632)
        {
            // 'wOF2' identifies WOFF 2.
            this.TableFormat = TableFormat.Woff2;

            uint flavor = reader.ReadUInt32();
            this.OutlineType = GetOutlineType(flavor);
            uint length = reader.ReadUInt32();
            tableCount = reader.ReadUInt16();
            ushort reserved = reader.ReadUInt16();
            uint totalSfntSize = reader.ReadUInt32();
            uint totalCompressedSize = reader.ReadUInt32();
            ushort majorVersion = reader.ReadUInt16();
            ushort minorVersion = reader.ReadUInt16();
            uint metaOffset = reader.ReadUInt32();
            uint metaLength = reader.ReadUInt32();
            uint metaOrigLength = reader.ReadUInt32();
            uint privOffset = reader.ReadUInt32();
            uint privLength = reader.ReadUInt32();
            this.CompressedTableData = true;
            this.Headers = Woff2Utils.ReadWoff2Headers(reader, tableCount, out uint uncompressedSize);

            // The compressed data is the remainder of the file. A larger length in the header
            // is false, and the read below must not allocate a buffer from it.
            if (totalCompressedSize > stream.Length - stream.Position)
            {
                throw new InvalidFontFileException("The WOFF2 compressed data ends after the end of the file.");
            }

            // The directory gives the length of the decompressed data, and the copy loop below
            // stops at that length. The file controls this length, so limit it to a ratio of the
            // file length. Without this limit, a small file can declare and then decompress
            // a very large block of data.
            if (uncompressedSize > (ulong)stream.Length * MaxWoff2CompressionRatio)
            {
                throw new InvalidFontFileException($"The WOFF2 table directory has an invalid decompressed length: {uncompressedSize}.");
            }

            this.isOwnedStream = true;

            // WOFF 2 stores all tables in one Brotli stream. The directory
            // offsets refer to the decompressed data that this reader owns.
            // The output buffer grows only as the Brotli stream gives data, so a length in the
            // directory cannot cause an allocation.
            byte[] compressedBuffer = reader.ReadBytes((int)totalCompressedSize);
            MemoryStream decompressedStream = new();
            using MemoryStream input = new(compressedBuffer);
            using BrotliStream decompressor = new(input, CompressionMode.Decompress);
            using Buffer<byte> buffer = new(CopyBufferLength);
            Span<byte> span = buffer.GetSpan();
            int bytesRead;
            while ((bytesRead = decompressor.Read(span)) > 0)
            {
                // The checks above validate only the declared lengths. The Brotli stream can
                // decompress to more data than the directory declares, so compare the real
                // output with the declared length on each read.
                if (bytesRead > uncompressedSize - decompressedStream.Length)
                {
                    throw new InvalidFontFileException($"The WOFF2 compressed data is longer than the table directory length: {uncompressedSize}.");
                }

                decompressedStream.Write(span[..bytesRead]);
            }

            decompressedStream.Position = 0;
            this.stream = decompressedStream;
            return;
        }
        else
        {
            // This is a standard *.otf file (this is named the Offset Table).
            this.TableFormat = TableFormat.Otf;

            this.OutlineType = GetOutlineType(version);
            tableCount = reader.ReadUInt16();
            ushort searchRange = reader.ReadUInt16();
            ushort entrySelector = reader.ReadUInt16();
            ushort rangeShift = reader.ReadUInt16();
            this.CompressedTableData = false;
        }

        Dictionary<string, TableHeader> headers = new(tableCount);
        for (int i = 0; i < tableCount; i++)
        {
            TableHeader tbl = loadHeader(reader);
            headers[tbl.Tag] = tbl;
        }

        this.Headers = new ReadOnlyDictionary<string, TableHeader>(headers);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FontReader"/> class with the default table loader.
    /// </summary>
    /// <param name="stream">The stream that contains the font.</param>
    public FontReader(Stream stream)
        : this(stream, TableLoader.Default)
    {
    }

    /// <summary>
    /// Gets the container format of the font.
    /// </summary>
    public TableFormat TableFormat { get; }

    /// <summary>
    /// Gets the table directory entries, with the table tag as the key.
    /// </summary>
    public IReadOnlyDictionary<string, TableHeader> Headers { get; }

    /// <summary>
    /// Gets a value indicating whether the container stores compressed table data.
    /// </summary>
    public bool CompressedTableData { get; }

    /// <summary>
    /// Gets the outline type that the font header selects.
    /// </summary>
    public OutlineType OutlineType { get; }

    /// <summary>
    /// Gets the outline type that the sfnt version of a font selects.
    /// </summary>
    /// <param name="sfntVersion">The sfnt version from the font header, or the flavor from a WOFF header.</param>
    /// <returns>The outline type.</returns>
    private static OutlineType GetOutlineType(uint sfntVersion)

        // The Apple TrueType specification also permits the tag 'true' for fonts with TrueType outlines.
        // https://developer.apple.com/fonts/TrueType-Reference-Manual/RM06/Chap6.html
        => sfntVersion == 0x74727565 ? OutlineType.TrueType : (OutlineType)sfntVersion;

    /// <summary>
    /// Loads the requested table. A second request for the same table type returns the loaded instance.
    /// </summary>
    /// <typeparam name="TTableType">The table type.</typeparam>
    /// <returns>The table, or <see langword="null"/> when the font does not contain the table.</returns>
    public TTableType? TryGetTable<TTableType>()
        where TTableType : Table
    {
        if (this.loadedTables.TryGetValue(typeof(TTableType), out Table? table))
        {
            return (TTableType)table;
        }

        TTableType? loadedTable = this.loader.Load<TTableType>(this);
        if (loadedTable is null)
        {
            return null;
        }

        table = loadedTable;
        this.loadedTables.Add(typeof(TTableType), loadedTable);

        return (TTableType)table;
    }

    /// <summary>
    /// Loads the requested table. The font must contain the table.
    /// </summary>
    /// <typeparam name="TTableType">The table type.</typeparam>
    /// <returns>The table.</returns>
    /// <exception cref="MissingFontTableException">Thrown when the font does not contain the table.</exception>
    public TTableType GetTable<TTableType>()
      where TTableType : Table
    {
        TTableType? tbl = this.TryGetTable<TTableType>();

        if (tbl is null)
        {
            string tag = this.loader.GetTag<TTableType>();
            throw new MissingFontTableException($"Table '{tag}' is missing", tag!);
        }

        return tbl;
    }

    /// <summary>
    /// Gets the table directory entry for the given tag.
    /// </summary>
    /// <param name="tag">The table tag.</param>
    /// <returns>The table directory entry, or <see langword="null"/> when the font does not contain the table.</returns>
    public TableHeader? GetHeader(string tag)
        => this.Headers.TryGetValue(tag, out TableHeader? header)
            ? header
            : null;

    /// <summary>
    /// Opens a reader at the start of the requested table. The font must contain the table.
    /// </summary>
    /// <param name="tableName">The tag of the requested table.</param>
    /// <returns>The reader.</returns>
    /// <exception cref="InvalidFontTableException">Thrown when the font does not contain the table.</exception>
    public BigEndianBinaryReader GetReaderAtTablePosition(string tableName)
    {
        if (!this.TryGetReaderAtTablePosition(tableName, out BigEndianBinaryReader? reader))
        {
            throw new InvalidFontTableException($"Unable to find table {tableName}", tableName);
        }

        return reader!;
    }

    /// <summary>
    /// Opens a reader at the start of the requested table.
    /// </summary>
    /// <param name="tableName">The tag of the requested table.</param>
    /// <param name="reader">The reader on success.</param>
    /// <returns>Whether the table directory contains the requested table.</returns>
    public bool TryGetReaderAtTablePosition(string tableName, [NotNullWhen(returnValue: true)] out BigEndianBinaryReader? reader)
        => this.TryGetReaderAtTablePosition(tableName, out reader, out _);

    /// <summary>
    /// Opens a reader at the start of the requested table and returns its directory entry.
    /// </summary>
    /// <param name="tableName">The tag of the requested table.</param>
    /// <param name="reader">The reader on success.</param>
    /// <param name="header">The table directory entry on success.</param>
    /// <returns>Whether the table directory contains the requested table.</returns>
    public bool TryGetReaderAtTablePosition(
        string tableName,
        [NotNullWhen(returnValue: true)] out BigEndianBinaryReader? reader,
        [NotNullWhen(returnValue: true)] out TableHeader? header)
    {
        header = this.GetHeader(tableName);
        if (header is null)
        {
            reader = null;
            return false;
        }

        reader = header.CreateReader(this.stream);
        return true;
    }

    /// <summary>
    /// Opens a reader that can read only the requested table's bytes.
    /// </summary>
    /// <param name="tableName">The tag of the requested table.</param>
    /// <param name="reader">The table reader on success.</param>
    /// <returns>Whether the reader opened the complete table.</returns>
    public bool TryGetBoundedReaderAtTablePosition(string tableName, [NotNullWhen(returnValue: true)] out BigEndianBinaryReader? reader)
    {
        reader = this.GetHeader(tableName)?.CreateBoundedReader(this.stream);
        return reader is not null;
    }

    /// <summary>
    /// Reads the raw bytes of the requested table.
    /// </summary>
    /// <param name="tag">The table tag.</param>
    /// <param name="table">The table bytes on success.</param>
    /// <returns>Whether the table directory contains the requested table.</returns>
    public bool TryGetTableData(Tag tag, out ReadOnlyMemory<byte> table)
    {
        if (!this.TryGetReaderAtTablePosition(tag.ToString(), out BigEndianBinaryReader? reader, out TableHeader? header))
        {
            table = default;
            return false;
        }

        using (reader)
        {
            table = reader.ReadBytes(checked((int)header.Length));
        }

        return true;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (this.isDisposed)
        {
            return;
        }

        if (this.isOwnedStream)
        {
            this.stream.Dispose();
            this.isDisposed = true;
        }
    }
}
