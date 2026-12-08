// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using SixLabors.Fonts.Tables;
using SixLabors.Fonts.Tables.Woff;

namespace SixLabors.Fonts;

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

    internal FontReader(Stream stream, TableLoader loader)
    {
        this.loader = loader;

        Func<BigEndianBinaryReader, TableHeader> loadHeader = TableHeader.Read;

        this.stream = stream;
        using var reader = new BigEndianBinaryReader(stream, true);

        // we should immediately read the table header to learn which tables we have and what order they are in
        uint version = reader.ReadUInt32();
        ushort tableCount;
        if (version == 0x774F4646)
        {
            // This is a woff file.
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
            this.OutlineType = (OutlineType)flavor;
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
            // This is a woff2 file.
            this.TableFormat = TableFormat.Woff2;

            uint flavor = reader.ReadUInt32();
            this.OutlineType = (OutlineType)flavor;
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
            var decompressedStream = new MemoryStream();
            using var input = new MemoryStream(compressedBuffer);
            using var decompressor = new BrotliStream(input, CompressionMode.Decompress);
            using var buffer = new Buffer<byte>(CopyBufferLength);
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

            this.OutlineType = (OutlineType)version;
            tableCount = reader.ReadUInt16();
            ushort searchRange = reader.ReadUInt16();
            ushort entrySelector = reader.ReadUInt16();
            ushort rangeShift = reader.ReadUInt16();
            this.CompressedTableData = false;
        }

        var headers = new Dictionary<string, TableHeader>(tableCount);
        for (int i = 0; i < tableCount; i++)
        {
            TableHeader tbl = loadHeader(reader);
            headers[tbl.Tag] = tbl;
        }

        this.Headers = new ReadOnlyDictionary<string, TableHeader>(headers);
    }

    public FontReader(Stream stream)
        : this(stream, TableLoader.Default)
    {
    }

    public TableFormat TableFormat { get; }

    public IReadOnlyDictionary<string, TableHeader> Headers { get; }

    public bool CompressedTableData { get; }

    public OutlineType OutlineType { get; }

    public TTableType? TryGetTable<TTableType>()
        where TTableType : Table
    {
        if (this.loadedTables.TryGetValue(typeof(TTableType), out Table? table))
        {
            return (TTableType)table;
        }
        else
        {
            TTableType? loadedTable = this.loader.Load<TTableType>(this);
            if (loadedTable is null)
            {
                return null;
            }

            table = loadedTable;
            this.loadedTables.Add(typeof(TTableType), loadedTable);
        }

        return (TTableType)table;
    }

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

    public TableHeader? GetHeader(string tag)
        => this.Headers.TryGetValue(tag, out TableHeader? header)
            ? header
            : null;

    public BigEndianBinaryReader GetReaderAtTablePosition(string tableName)
    {
        if (!this.TryGetReaderAtTablePosition(tableName, out BigEndianBinaryReader? reader))
        {
            throw new InvalidFontTableException($"Unable to find table {tableName}", tableName);
        }

        return reader!;
    }

    public bool TryGetReaderAtTablePosition(string tableName, [NotNullWhen(returnValue: true)] out BigEndianBinaryReader? reader)
        => this.TryGetReaderAtTablePosition(tableName, out reader, out _);

    public bool TryGetReaderAtTablePosition(string tableName, [NotNullWhen(returnValue: true)] out BigEndianBinaryReader? reader, [NotNullWhen(returnValue: true)] out TableHeader? header)
    {
        header = this.GetHeader(tableName);
        if (header == null)
        {
            reader = null;
            return false;
        }

        reader = header?.CreateReader(this.stream);
        return reader != null;
    }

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
