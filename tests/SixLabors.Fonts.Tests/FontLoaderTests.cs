// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Numerics;
using SixLabors.Fonts.Unicode;

namespace SixLabors.Fonts.Tests;

public class FontLoaderTests
{
    [Fact]
    public void Issue21_LoopDetectedLoadingGlyphs()
    {
        Font font = TestFonts.GetFont(TestFonts.CarterOneFile, 12);

        Assert.True(font.FontMetrics.TryGetGlyphMetrics(
            new CodePoint('\0'),
            TextAttributes.None,
            TextDecorations.None,
            LayoutMode.HorizontalTopBottom,
            ColorFontSupport.None,
            null,
            out FontGlyphMetrics _));
    }

    [Fact]
    public void LoadFontMetadata()
    {
        FontDescription description = FontDescription.LoadDescription(TestFonts.SimpleFontFileData());

        Assert.Equal("SixLaborsSampleAB regular", description.FontNameInvariantCulture);
        Assert.Equal("Regular", description.FontSubFamilyNameInvariantCulture);
    }

    [Fact]
    public void LoadFontMetadataWoff()
    {
        FontDescription description = FontDescription.LoadDescription(TestFonts.SimpleFontFileWoffData());

        Assert.Equal("SixLaborsSampleAB regular", description.FontNameInvariantCulture);
        Assert.Equal("Regular", description.FontSubFamilyNameInvariantCulture);
    }

    [Fact]
    public void LoadFont_WithTtfFormat()
    {
        Font font = TestFonts.GetFont(TestFonts.OpenSansFile, 12);

        Assert.True(font.TryGetGlyphs(new CodePoint('A'), ColorFontSupport.None, out Glyph? glyph));

        GlyphRenderer r = new();
        glyph.Value.RenderTo(r, 0, Vector2.Zero, Vector2.Zero, new Vector2(-1F), GlyphLayoutMode.Horizontal, new TextOptions(font));

        Assert.Equal(23, r.ControlPoints.Count);
        Assert.Single(r.GlyphKeys);
        Assert.Single(r.GlyphRects);
    }

    [Fact]
    public void LoadFont_WithWoff1Format()
    {
        Font font = TestFonts.GetFont(TestFonts.OpenSansFileWoff1, 12);

        Assert.True(font.TryGetGlyphs(new CodePoint('A'), ColorFontSupport.None, out Glyph? glyph));
        GlyphRenderer r = new();
        glyph.Value.RenderTo(r, 0, Vector2.Zero, Vector2.Zero, new Vector2(-1F), GlyphLayoutMode.Horizontal, new TextOptions(font));

        Assert.Equal(23, r.ControlPoints.Count);
        Assert.Single(r.GlyphKeys);
        Assert.Single(r.GlyphRects);
    }

    [Fact]
    public void LoadFontMetadata_WithWoff1Format()
    {
        FontDescription description = FontDescription.LoadDescription(TestFonts.OpensSansWoff1Data());

        Assert.Equal("Open Sans Regular", description.FontNameInvariantCulture);
        Assert.Equal("Regular", description.FontSubFamilyNameInvariantCulture);
    }

    [Fact]
    public void LoadFontMetadata_WithWoff2Format()
    {
        FontDescription description = FontDescription.LoadDescription(TestFonts.OpensSansWoff2Data());

        Assert.Equal("Open Sans Regular", description.FontNameInvariantCulture);
        Assert.Equal("Regular", description.FontSubFamilyNameInvariantCulture);
    }

    [Fact]
    public void LoadFont_WithWoff2Format()
    {
        Font font = TestFonts.GetFont(TestFonts.OpenSansFileWoff2, 12);

        Assert.True(font.TryGetGlyphs(new CodePoint('A'), ColorFontSupport.None, out Glyph? glyph));
        GlyphRenderer r = new();
        glyph.Value.RenderTo(r, 0, Vector2.Zero, Vector2.Zero, new Vector2(-1F), GlyphLayoutMode.Horizontal, new TextOptions(font));

        Assert.Equal(23, r.ControlPoints.Count);
        Assert.Single(r.GlyphKeys);
        Assert.Single(r.GlyphRects);
    }

    [Fact]
    public void LoadFont_WithAppleTrueSfntVersion()
    {
        Font font = TestFonts.GetFont(TestFonts.ZyconFile, 12);

        Assert.True(font.TryGetGlyphs(new CodePoint(0x1F98E), ColorFontSupport.None, out Glyph? glyph));
        Assert.Equal(5, glyph.Value.GlyphMetrics.GlyphId);
    }

    [Fact]
    public void LoadFont()
    {
        Font font = TestFonts.GetFont(TestFonts.SimpleFontFile, 12);

        Assert.Equal("SixLaborsSampleAB regular", font.FontMetrics.Description.FontNameInvariantCulture);
        Assert.Equal("Regular", font.FontMetrics.Description.FontSubFamilyNameInvariantCulture);

        Assert.True(font.TryGetGlyphs(new CodePoint('a'), ColorFontSupport.None, out Glyph? glyph));
        GlyphRenderer r = new();
        glyph.Value.RenderTo(r, 0, Vector2.Zero, Vector2.Zero, new Vector2(-1F), GlyphLayoutMode.Horizontal, new TextOptions(font));

        // the test font only has characters .notdef, 'a' & 'b' defined
        Assert.Equal(6, r.ControlPoints.Distinct().Count());
    }

    [Fact]
    public void LoadFontWoff()
    {
        Font font = TestFonts.GetFont(TestFonts.SimpleFontFileWoff, 12);

        Assert.Equal("SixLaborsSampleAB regular", font.FontMetrics.Description.FontNameInvariantCulture);
        Assert.Equal("Regular", font.FontMetrics.Description.FontSubFamilyNameInvariantCulture);

        Assert.True(font.TryGetGlyphs(new CodePoint('a'), ColorFontSupport.None, out Glyph? glyph));
        GlyphRenderer r = new();
        glyph.Value.RenderTo(r, 0, Vector2.Zero, Vector2.Zero, new Vector2(-1F), GlyphLayoutMode.Horizontal, new TextOptions(font));

        // the test font only has characters .notdef, 'a' & 'b' defined
        Assert.Equal(6, r.ControlPoints.Distinct().Count());
    }

    [Fact]
    public void LoadFontWoff_ThrowsOnOversizedTableLength()
    {
        // The 'head' table stores 12 bytes. Its directory entry gives a decompressed length of 2,146,435,069 bytes.
        // Deflate cannot expand 12 bytes to that length, so the reader must reject the table before it reads the data.
        FontCollection collection = new();

        InvalidFontFileException exception = Assert.Throws<InvalidFontFileException>(() => collection.Add(TestFonts.Woff1OversizedTableLength));

        Assert.Equal("The 'head' table has an invalid decompressed length: 2146435069.", exception.Message);
    }

    [Fact]
    public void LoadFontWoff2_ThrowsOnOversizedCompressedSize()
    {
        // The file has 48 bytes. Its header gives a compressed data length of 2,146,435,069 bytes.
        // The reader must reject the header before it allocates the buffer for the compressed data.
        FontCollection collection = new();

        InvalidFontFileException exception = Assert.Throws<InvalidFontFileException>(() => collection.Add(TestFonts.Woff2OversizedCompressedSize));

        Assert.Equal("The WOFF2 compressed data ends after the end of the file.", exception.Message);
    }

    [Fact]
    public void LoadFontWoff2_ThrowsOnDecompressionBomb()
    {
        // The file has 453 bytes and an empty table directory. Its Brotli stream decompresses to 256 MiB of zeros.
        // The reader must stop at the first decompressed data that the table directory does not describe.
        FontCollection collection = new();

        InvalidFontFileException exception = Assert.Throws<InvalidFontFileException>(() => collection.Add(TestFonts.Woff2DecompressionBomb));

        Assert.Equal("The WOFF2 compressed data is longer than the table directory length: 0.", exception.Message);
    }

    [Fact]
    public void LoadFontWoff2_ThrowsOnOversizedContourCount()
    {
        // The transformed 'glyf' table gives 65,535 glyphs with 32,767 contours each and an empty point count stream.
        // The reader must reject the table before it allocates one point count for each contour.
        Font font = TestFonts.GetFont(TestFonts.Woff2OversizedContourCount, 12);

        InvalidFontFileException exception = Assert.Throws<InvalidFontFileException>(() => font.FontMetrics.UnitsPerEm);

        Assert.Equal("The WOFF2 'glyf' table has an invalid contour count: 2147385345.", exception.Message);
    }

    [Fact]
    public void LoadFontWithIncorrectClassDefinitionTableOffset()
    {
        // The following font contains a ClassDefinitionTable with an invalid offset.
        // See https://forum.stimulsoft.com/viewtopic.php?t=60972
        Font font = TestFonts.GetFont(TestFonts.THSarabunFile, 12);

        FontRectangle advance = TextMeasurer.MeasureAdvance("เราใช้คุกกี้เพื่อพัฒนาประสิทธิภาพ และประสบการณ์ที่ดีในการใช้เว็บไซต์ของคุณ คุณสามารถศึกษารายละเอียดได้ที่", new(font));

        Assert.NotEqual(default, advance);
    }
}
