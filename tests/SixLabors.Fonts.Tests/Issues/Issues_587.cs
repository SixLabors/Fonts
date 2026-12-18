// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

namespace SixLabors.Fonts.Tests.Issues;

public class Issues_587
{
    // The font is the W3C WOFF2 decoder test "roundtrip-hmtx-lsb-001". It stores the 'hmtx' table in the transformed
    // format, without the left side bearings. The expected values are the 'hmtx' entries of the source font of that test.
    // See: https://www.w3.org/TR/WOFF2/#hmtx_table_format
    [Theory]
    [InlineData(0, 1536, 0)]
    [InlineData(1, 1536, 0)]
    [InlineData(2, 4719, 205)]
    [InlineData(3, 4708, 205)]
    public void Woff2TransformedHorizontalMetricsMatchSourceFont(ushort glyphId, ushort advanceWidth, short leftSideBearing)
    {
        Font font = TestFonts.GetFont(TestFonts.Issues.Issue587, 12);

        Assert.True(font.FontMetrics.TryGetGlyphMetrics(
            glyphId,
            TextAttributes.None,
            TextDecorations.None,
            LayoutMode.HorizontalTopBottom,
            ColorFontSupport.None,
            null,
            out FontGlyphMetrics metrics));

        Assert.Equal(advanceWidth, metrics.AdvanceWidth);
        Assert.Equal(leftSideBearing, metrics.LeftSideBearing);
    }
}
