// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

namespace SixLabors.Fonts.Tables.Woff;

/// <summary>
/// Represents a table directory entry in a WOFF1 font file.
/// Each entry describes a single font table within the WOFF container,
/// including its compressed and original lengths.
/// See: <see href="https://www.w3.org/TR/WOFF/#TableDirectory"/>.
/// </summary>
internal sealed class WoffTableHeader : TableHeader
{
    /// <summary>
    /// The largest factor by which deflate can expand data. One length and distance
    /// pair takes at least two bits and gives at most 258 bytes.
    /// See "Maximum Compression Factor": <see href="https://zlib.net/zlib_tech.html"/>.
    /// </summary>
    private const uint MaxDeflateExpansion = 1032;

    /// <summary>
    /// The length of the pooled buffer for each read of decompressed WOFF data.
    /// The value sets only the size of each read. It does not change the limits on the data.
    /// </summary>
    private const int CopyBufferLength = 64 * 1024;

    /// <summary>
    /// Initializes a new instance of the <see cref="WoffTableHeader"/> class.
    /// </summary>
    /// <param name="tag">The 4-byte sfnt table identifier.</param>
    /// <param name="offset">The offset to the data from the beginning of the WOFF file.</param>
    /// <param name="compressedLength">The length of the compressed table data, excluding padding.</param>
    /// <param name="origLength">The length of the uncompressed table data, excluding padding.</param>
    /// <param name="checkSum">The checksum of the uncompressed table data.</param>
    public WoffTableHeader(string tag, uint offset, uint compressedLength, uint origLength, uint checkSum)
        : base(tag, checkSum, offset, origLength)
        => this.CompressedLength = compressedLength;

    /// <summary>
    /// Gets the length of the compressed table data, excluding padding.
    /// </summary>
    public uint CompressedLength { get; }

    /// <summary>
    /// Creates a <see cref="BigEndianBinaryReader"/> for the table data, decompressing with zlib if necessary.
    /// </summary>
    /// <param name="stream">The stream containing the WOFF font data.</param>
    /// <returns>A <see cref="BigEndianBinaryReader"/> positioned at the start of the uncompressed table data.</returns>
    public override BigEndianBinaryReader CreateReader(Stream stream)
    {
        if (this.Length == this.CompressedLength)
        {
            return base.CreateReader(stream);
        }

        // The stored data cannot be longer than the remainder of the file. The deflate limit
        // below is valid only if the stored length is real.
        if (this.CompressedLength > stream.Length - this.Offset)
        {
            throw new InvalidFontFileException($"The '{this.Tag}' table ends after the end of the file.");
        }

        stream.Seek(this.Offset, SeekOrigin.Begin);
        return this.CreateCompressedReader(stream);
    }

    /// <inheritdoc/>
    public override BigEndianBinaryReader? CreateBoundedReader(Stream stream)
    {
        // WOFF stores the original bytes when the stored and original lengths match.
        if (this.Length == this.CompressedLength)
        {
            return base.CreateBoundedReader(stream);
        }

        if (this.CompressedLength > stream.Length - this.Offset)
        {
            return null;
        }

        // Limit zlib to the stored bytes. The returned reader owns the
        // decompressed data, so the compressed view can close here.
        using IO.BoundedReadStream tableStream = new(stream, this.Offset, this.CompressedLength);
        return this.CreateCompressedReader(tableStream);
    }

    // WOFF TableDirectoryEntry
    // UInt32 | tag          | 4-byte sfnt table identifier.
    // UInt32 | offset       | Offset to the data, from beginning of WOFF file.
    // UInt32 | compLength   | Length of the compressed data, excluding padding.
    // UInt32 | origLength   | Length of the uncompressed table, excluding padding.
    // UInt32 | origChecksum | Checksum of the uncompressed table.

    /// <summary>
    /// Reads a <see cref="WoffTableHeader"/> from the given reader.
    /// </summary>
    /// <param name="reader">The big-endian binary reader.</param>
    /// <returns>The parsed <see cref="WoffTableHeader"/>.</returns>
    public static new WoffTableHeader Read(BigEndianBinaryReader reader) =>
        new WoffTableHeader(
            reader.ReadTag(),
            reader.ReadUInt32(),
            reader.ReadUInt32(),
            reader.ReadUInt32(),
            reader.ReadUInt32());

    /// <summary>
    /// Decompresses the table from a stream positioned at its compressed data.
    /// </summary>
    /// <param name="stream">The stream positioned at the start of the compressed table.</param>
    /// <returns>A reader for the decompressed table.</returns>
    private BigEndianBinaryReader CreateCompressedReader(Stream stream)
    {
        // The directory gives the length of the decompressed data, and the copy loop below
        // stops at that length. The file controls this length, so limit it to the deflate
        // limit. A larger length is false, because deflate cannot expand the stored bytes
        // by more than that factor.
        if (this.Length > (ulong)this.CompressedLength * MaxDeflateExpansion)
        {
            throw new InvalidFontFileException($"The '{this.Tag}' table has an invalid decompressed length: {this.Length}.");
        }

        using IO.ZlibInflateStream compressedStream = new(stream);

        // The output buffer grows only as the zlib stream gives data, so a length in the
        // directory cannot cause an allocation.
        MemoryStream memoryStream = new();
        using Buffer<byte> buffer = new(CopyBufferLength);
        Span<byte> span = buffer.GetSpan();
        int bytesRead;
        while ((bytesRead = compressedStream.Read(span)) > 0)
        {
            // The checks above validate only the declared lengths. The zlib stream can
            // decompress to more data than the directory declares, so compare the real
            // output with the declared length on each read.
            if (bytesRead > this.Length - memoryStream.Length)
            {
                throw new InvalidFontFileException($"The '{this.Tag}' table data is longer than the table directory length: {this.Length}.");
            }

            memoryStream.Write(span[..bytesRead]);
        }

        if (memoryStream.Length != this.Length)
        {
            throw new InvalidFontFileException($"Could not read compressed data! Expected bytes: {this.Length}, bytes read: {memoryStream.Length}");
        }

        memoryStream.Position = 0;
        return new BigEndianBinaryReader(memoryStream, false);
    }
}
