// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

namespace SixLabors.Fonts.Tests.Issues;

public class Issues_579
{
    [Fact]
    public void BitmapOnlyFontThrowsMissingFontTableExceptionWithCause()
    {
        const string text = "💁";

        FontFamily family = TestFonts.GetFontFamily(TestFonts.Issues.Issue579);

        Font font = family.CreateFont(12);

        TextOptions options = new(font);

        MissingFontTableException exception = Assert.Throws<MissingFontTableException>(() => TextMeasurer.MeasureBounds(text, options));
        Assert.Equal("loca", exception.Table);
        Assert.Equal(
            "Missing required 'loca' table. Fonts without outlines, such as fonts with only bitmap glyphs, are not supported.",
            exception.Message);
    }
}
