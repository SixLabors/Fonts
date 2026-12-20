// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using SixLabors.Fonts.Tables.AdvancedTypographic;
using SixLabors.Fonts.Tables.General;
using SixLabors.Fonts.Tables.General.Kern;
using SixLabors.Fonts.Tables.General.Name;
using SixLabors.Fonts.Tables.General.Post;
using SixLabors.Fonts.Tables.TrueType;
using SixLabors.Fonts.Unicode;

namespace SixLabors.Fonts.Tests.Fakes;

internal class FakeFontInstance : StreamFontMetrics
{
    internal FakeFontInstance(string text)
        : this(CreateTrueTypeFontTables(text))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FakeFontInstance"/> class.
    /// Each test face has its own character map and needs a distinct source.
    /// </summary>
    /// <param name="tables">The tables for this face.</param>
    internal FakeFontInstance(TrueTypeFontTables tables)
        : base(tables, new SyntheticFontSource())
    {
    }

    /// <summary>
    /// Creates a test font with different values for its vertical metrics.
    /// </summary>
    /// <param name="text">The characters to include in the font.</param>
    /// <param name="fontName">The name to put in the font's naming table.</param>
    /// <returns>The test font metrics.</returns>
    public static FakeFontInstance CreateFontWithVaryingVerticalFontMetrics(string text, string fontName = "name")
    {
        List<FakeGlyphSource> glyphs = GetGlyphs(text);
        HeadTable head = GenerateHeadTable();
        HorizontalHeadTable hhea = GenerateHorizontalHeadTable();
        NameTable name = GenerateNameTable(fontName);
        MaximumProfileTable maxp = GenerateMaxpTable(glyphs);
        CMapTable cmap = GenerateCMapTable(glyphs);
        FakeGlyphTable glyf = new(glyphs);
        PostTable post = GeneratePostTable();
        KernTable kern = new(Array.Empty<KerningSubTable>());
        OS2Table os2 = GenerateOS2TableWithVaryingVerticalFontMetrics();
        HorizontalMetricsTable htmx = GenerateHorizontalMetricsTable(glyphs);
        VerticalHeadTable vhea = GenerateVerticalHeadTable();
        VerticalMetricsTable vmtx = GenerateVerticalMetricsTable(glyphs);
        IndexLocationTable loca = GenerateIndexLocationTable(glyphs);

        TrueTypeFontTables tables = new(cmap, head, hhea, htmx, maxp, name, os2, post, glyf, loca)
        {
            Kern = kern,
            Vhea = vhea,
            Vmtx = vmtx
        };

        return new FakeFontInstance(tables);
    }

    /// <summary>
    /// Creates the TrueType tables for a test font with the specified characters.
    /// </summary>
    /// <param name="text">The characters to include in the font.</param>
    /// <param name="fontName">The name to put in the font's naming table.</param>
    /// <returns>The test font tables.</returns>
    private static TrueTypeFontTables CreateTrueTypeFontTables(string text, string fontName = "name")
    {
        List<FakeGlyphSource> glyphs = GetGlyphs(text);
        HeadTable head = GenerateHeadTable();
        HorizontalHeadTable hhea = GenerateHorizontalHeadTable();
        NameTable name = GenerateNameTable(fontName);
        MaximumProfileTable maxp = GenerateMaxpTable(glyphs);
        CMapTable cmap = GenerateCMapTable(glyphs);
        FakeGlyphTable glyf = new(glyphs);
        PostTable post = GeneratePostTable();
        KernTable kern = new(Array.Empty<KerningSubTable>());
        OS2Table os2 = GenerateOS2Table();
        HorizontalMetricsTable htmx = GenerateHorizontalMetricsTable(glyphs);
        VerticalHeadTable vhea = GenerateVerticalHeadTable();
        VerticalMetricsTable vmtx = GenerateVerticalMetricsTable(glyphs);
        IndexLocationTable loca = GenerateIndexLocationTable(glyphs);

        return new(cmap, head, hhea, htmx, maxp, name, os2, post, glyf, loca)
        {
            Kern = kern,
            Vhea = vhea,
            Vmtx = vmtx
        };
    }

    /// <summary>
    /// Creates one test glyph for each distinct code point and reserves glyph ID zero for .notdef.
    /// </summary>
    /// <param name="text">The characters to include in the font.</param>
    /// <returns>The glyph sources in glyph ID order.</returns>
    private static List<FakeGlyphSource> GetGlyphs(string text)
    {
        // Glyph ID zero represents a missing glyph. Reserve it before adding the test characters.
        HashSet<CodePoint> codePoints =
        [
            default, .. text.AsSpan().EnumerateCodePoints()
        ];

        return [.. codePoints.Select((x, i) => new FakeGlyphSource(x, (ushort)i))];
    }

    private static NameTable GenerateNameTable(string name)
        => new(
            [
                new NameRecord(WellKnownIds.PlatformIDs.Windows, 0, WellKnownIds.KnownNameIds.FullFontName, name),
                new NameRecord(WellKnownIds.PlatformIDs.Windows, 0, WellKnownIds.KnownNameIds.FontFamilyName, name)
            ],
            Array.Empty<string>());

    private static CMapTable GenerateCMapTable(List<FakeGlyphSource> glyphs)
        => new(new[] { new FakeCmapSubtable(glyphs) });

    private static MaximumProfileTable GenerateMaxpTable(List<FakeGlyphSource> glyphs)
        => new((ushort)glyphs.Count);

    private static HorizontalHeadTable GenerateHorizontalHeadTable()
        => new(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1);

    private static VerticalHeadTable GenerateVerticalHeadTable()
        => new(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1);

    private static OS2Table GenerateOS2Table()
        => new(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, Array.Empty<byte>(), 1, 1, 1, 1, string.Empty, OS2Table.FontStyleSelection.USE_TYPO_METRICS, 1, 1, 20, 10, 20, 1, 1);

    private static OS2Table GenerateOS2TableWithVaryingVerticalFontMetrics()
        => new(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, Array.Empty<byte>(), 1, 1, 1, 1, string.Empty, OS2Table.FontStyleSelection.USE_TYPO_METRICS, 1, 1, 35, 8, 12, 33, 11);

    private static HorizontalMetricsTable GenerateHorizontalMetricsTable(List<FakeGlyphSource> glyphs)
        => new([.. glyphs.Select(_ => (ushort)30)], [.. glyphs.Select(_ => (short)10)]);

    private static VerticalMetricsTable GenerateVerticalMetricsTable(List<FakeGlyphSource> glyphs)
        => new([.. glyphs.Select(_ => (ushort)30)], [.. glyphs.Select(_ => (short)10)]);

    private static IndexLocationTable GenerateIndexLocationTable(List<FakeGlyphSource> glyphs)
        => new(new uint[glyphs.Count + 1]);

    private static HeadTable GenerateHeadTable()
        => new(
            HeadTable.HeadFlags.ForcePPEMToInt,
            HeadTable.HeadMacStyle.None,
            30,
            DateTime.Now,
            DateTime.Now,
            new Bounds(10, 10, 20, 20),
            1,
            HeadTable.IndexLocationFormats.Offset16);

    private static PostTable GeneratePostTable() => new(2, 0, 0, 200, 35, 0, 0, 0, 0, 0, Array.Empty<PostNameRecord>());

    private sealed class SyntheticFontSource : FontSource
    {
        /// <inheritdoc/>
        public override bool TryGetTableData(Tag tag, out ReadOnlyMemory<byte> table)
        {
            table = default;
            return false;
        }

        /// <inheritdoc/>
        public override Stream OpenStream() => new MemoryStream(Array.Empty<byte>(), writable: false);
    }
}
