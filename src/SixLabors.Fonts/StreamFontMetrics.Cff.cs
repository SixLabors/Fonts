// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Numerics;
using SixLabors.Fonts.Rendering;
using SixLabors.Fonts.Tables.AdvancedTypographic;
using SixLabors.Fonts.Tables.AdvancedTypographic.Aat;
using SixLabors.Fonts.Tables.AdvancedTypographic.Variations;
using SixLabors.Fonts.Tables.Cff;
using SixLabors.Fonts.Tables.General;
using SixLabors.Fonts.Tables.General.Colr;
using SixLabors.Fonts.Tables.General.Kern;
using SixLabors.Fonts.Tables.General.Name;
using SixLabors.Fonts.Tables.General.Post;
using SixLabors.Fonts.Tables.General.Svg;
using SixLabors.Fonts.Unicode;

namespace SixLabors.Fonts;

/// <content>
/// Contains CFF specific methods.
/// </content>
internal partial class StreamFontMetrics
{
    /// <summary>
    /// Loads the tables and metrics for a font with CFF outlines.
    /// </summary>
    /// <param name="reader">The font reader.</param>
    /// <param name="source">The source of the font data.</param>
    /// <returns>The font metrics.</returns>
    private static StreamFontMetrics LoadCompactFont(FontReader reader, FontSource source)
    {
        // Load using recommended order for best performance.
        // https://learn.microsoft.com/en-gb/typography/opentype/spec/recom#optimized-table-ordering
        // 'head', 'hhea', 'maxp', OS/2, 'name', 'cmap', 'post', 'CFF ' / 'CFF2'
        HeadTable head = reader.GetTable<HeadTable>();
        HorizontalHeadTable hhea = reader.GetTable<HorizontalHeadTable>();
        MaximumProfileTable maxp = reader.GetTable<MaximumProfileTable>();
        OS2Table os2 = reader.GetTable<OS2Table>();
        NameTable name = reader.GetTable<NameTable>();
        CMapTable cmap = reader.GetTable<CMapTable>();
        cmap.SetSymbolFontPage(os2.FontPage);
        PostTable post = reader.GetTable<PostTable>();
        ICffTable? cff =
            (reader.TryGetTable<Cff1Table>() ?? (ICffTable?)reader.TryGetTable<Cff2Table>())
            ?? throw new InvalidFontFileException(
                "Missing required CFF table. Fonts without outlines, such as fonts with only bitmap glyphs, are not supported.");

        // TODO: VORG
        HorizontalMetricsTable htmx = reader.GetTable<HorizontalMetricsTable>();
        VerticalHeadTable? vhea = reader.TryGetTable<VerticalHeadTable>();
        VerticalMetricsTable? vmtx = null;
        if (vhea is not null)
        {
            vmtx = reader.TryGetTable<VerticalMetricsTable>();
        }

        KernTable? kern = reader.TryGetTable<KernTable>();

        BaseTable? baseTable = reader.TryGetTable<BaseTable>();
        GlyphDefinitionTable? gdef = reader.TryGetTable<GlyphDefinitionTable>();
        GSubTable? gSub = reader.TryGetTable<GSubTable>();
        GPosTable? gPos = reader.TryGetTable<GPosTable>();
        MortTable? mort = reader.TryGetTable<MortTable>();
        MorxTable? morx = reader.TryGetTable<MorxTable>();
        KerxTable? kerx = KerxTable.Load(reader, maxp.GlyphCount);

        ColrTable? colr = reader.TryGetTable<ColrTable>();
        CpalTable? cpal = reader.TryGetTable<CpalTable>();
        SvgTable? svg = reader.TryGetTable<SvgTable>();

        // Variations related tables.
        FVarTable? fVar = reader.TryGetTable<FVarTable>();
        AVarTable? aVar = reader.TryGetTable<AVarTable>();
        GVarTable? gVar = reader.TryGetTable<GVarTable>();
        HVarTable? hVar = reader.TryGetTable<HVarTable>();
        VVarTable? vVar = reader.TryGetTable<VVarTable>();
        MVarTable? mVar = reader.TryGetTable<MVarTable>();

        GlyphVariationProcessor? glyphVariationProcessor = null;
        if (cff.ItemVariationStore != null)
        {
            if (fVar is null)
            {
                throw new InvalidFontFileException("missing fvar table required for glyph variations processing");
            }

            glyphVariationProcessor = new GlyphVariationProcessor(cff.ItemVariationStore, fVar, aVar, gVar, hVar, vVar, mVar);
        }

        CompactFontTables tables = new(cmap, head, hhea, htmx, maxp, name, os2, post, cff)
        {
            Kern = kern,
            Vhea = vhea,
            Vmtx = vmtx,
            Base = baseTable,
            Gdef = gdef,
            GSub = gSub,
            GPos = gPos,
            Mort = mort,
            Morx = morx,
            Kerx = kerx,
            Colr = colr,
            Cpal = cpal,
            FVar = fVar,
            AVar = aVar,
            GVar = gVar,
            HVar = hVar,
            VVar = vVar,
            MVar = mVar,
            Svg = svg
        };

        return new StreamFontMetrics(tables, source, glyphVariationProcessor);
    }

    /// <summary>
    /// Creates the metrics for a glyph with a CFF outline.
    /// A color glyph source replaces the outline when the font and <paramref name="colorSupport"/> permit it.
    /// </summary>
    /// <param name="codePoint">The code point that the glyph represents.</param>
    /// <param name="glyphId">The glyph identifier.</param>
    /// <param name="glyphType">The glyph type.</param>
    /// <param name="textAttributes">The text attributes to apply to the glyph.</param>
    /// <param name="textDecorations">The text decorations to apply to the glyph.</param>
    /// <param name="colorSupport">The color font formats that the caller permits.</param>
    /// <param name="isVerticalLayout">Whether the layout is vertical.</param>
    /// <param name="palette">The color palette, or <see langword="null"/> for the default palette.</param>
    /// <returns>The glyph metrics.</returns>
    private FontGlyphMetrics CreateCffGlyphMetrics(
        in CodePoint codePoint,
        ushort glyphId,
        GlyphType glyphType,
        TextAttributes textAttributes,
        TextDecorations textDecorations,
        ColorFontSupport colorSupport,
        bool isVerticalLayout,
        FontPalette? palette)
    {
        CompactFontTables tables = this.compactFontTables!;
        ICffTable cff = tables.Cff;
        HorizontalMetricsTable htmx = tables.Htmx;
        VerticalMetricsTable? vtmx = tables.Vmtx;
        FVarTable? fVar = tables.FVar;
        AVarTable? aVar = tables.AVar;
        GVarTable? gVar = tables.GVar;

        CffGlyphData vector = cff.GetGlyph(glyphId);
        vector.FVar = fVar;
        vector.AVar = aVar;
        vector.GVar = gVar;
        Bounds bounds = vector.GetBounds();

        // Apply the CFF FontMatrix to transform bounds from charstring space to design units.
        if (vector.FontMatrix is double[] fm)
        {
            float upm = this.UnitsPerEm;
            Vector2 fmScale = new((float)(fm[0] * upm), (float)(fm[3] * upm));
            bounds = new Bounds(bounds.Min * fmScale, bounds.Max * fmScale);
        }

        ushort advanceWidth = htmx.GetAdvancedWidth(glyphId);
        short lsb = htmx.GetLeftSideBearing(glyphId);

        // Apply HVAR advance width adjustment if available.
        if (this.GlyphVariationProcessor is not null)
        {
            advanceWidth = (ushort)Math.Max(0, advanceWidth + this.GlyphVariationProcessor.AdvanceAdjustment(glyphId, 0));
        }

        IMetricsHeader metrics = isVerticalLayout ? this.VerticalMetrics : this.HorizontalMetrics;
        ushort advancedHeight = (ushort)(metrics.Ascender - metrics.Descender);
        short tsb = (short)(metrics.Ascender - bounds.Max.Y);
        if (vtmx != null)
        {
            advancedHeight = vtmx.GetAdvancedHeight(glyphId);
            tsb = vtmx.GetTopSideBearing(glyphId);
        }

        // Apply VVAR advance height adjustment if available.
        if (this.GlyphVariationProcessor is not null)
        {
            advancedHeight = (ushort)Math.Max(0, advancedHeight + this.GlyphVariationProcessor.VerticalAdvanceAdjustment(glyphId, 0));
        }

        // TODO: Support CFF based COLR glyphs.
        // This requires parsing the CFF charstrings to extract the glyph vectors.
        SvgTable? svg = tables.Svg;
        if ((colorSupport & ColorFontSupport.Svg) == ColorFontSupport.Svg && svg?.ContainsGlyph(glyphId) == true)
        {
            return new PaintedGlyphMetrics(
                this,
                glyphId,
                codePoint,
                this.GetOrCreateSvgGlyphSource(svg),
                null,
                bounds,
                advanceWidth,
                advancedHeight,
                lsb,
                tsb,
                this.UnitsPerEm,
                textAttributes,
                textDecorations);
        }

        return new CffGlyphMetrics(
            this,
            glyphId,
            codePoint,
            vector,
            bounds,
            advanceWidth,
            advancedHeight,
            lsb,
            tsb,
            this.UnitsPerEm,
            textAttributes,
            textDecorations,
            glyphType);
    }
}
