// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

namespace SixLabors.Fonts.Tables.Woff;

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

    public WoffTableHeader(string tag, uint offset, uint compressedLength, uint origLength, uint checkSum)
        : base(tag, checkSum, offset, origLength)
        => this.CompressedLength = compressedLength;

    public uint CompressedLength { get; }

    public override BigEndianBinaryReader CreateReader(Stream stream)
    {
        // Stream is not compressed.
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

        // The directory gives the length of the decompressed data, and the copy loop below
        // stops at that length. The file controls this length, so limit it to the deflate
        // limit. A larger length is false, because deflate cannot expand the stored bytes
        // by more than that factor.
        if (this.Length > (ulong)this.CompressedLength * MaxDeflateExpansion)
        {
            throw new InvalidFontFileException($"The '{this.Tag}' table has an invalid decompressed length: {this.Length}.");
        }

        // Read all data from the compressed stream.
        stream.Seek(this.Offset, SeekOrigin.Begin);
        using var compressedStream = new IO.ZlibInflateStream(stream);

        // The output buffer grows only as the zlib stream gives data, so a length in the
        // directory cannot cause an allocation.
        var memoryStream = new MemoryStream();
        using var buffer = new Buffer<byte>(CopyBufferLength);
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

    // WOFF TableDirectoryEntry
    // UInt32 | tag          | 4-byte sfnt table identifier.
    // UInt32 | offset       | Offset to the data, from beginning of WOFF file.
    // UInt32 | compLength   | Length of the compressed data, excluding padding.
    // UInt32 | origLength   | Length of the uncompressed table, excluding padding.
    // UInt32 | origChecksum | Checksum of the uncompressed table.
    public static new WoffTableHeader Read(BigEndianBinaryReader reader) =>
        new WoffTableHeader(
            reader.ReadTag(),
            reader.ReadUInt32(),
            reader.ReadUInt32(),
            reader.ReadUInt32(),
            reader.ReadUInt32());
}
