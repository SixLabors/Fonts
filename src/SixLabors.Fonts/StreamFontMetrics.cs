// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using SixLabors.Fonts.Tables;
using SixLabors.Fonts.Tables.AdvancedTypographic;
using SixLabors.Fonts.Tables.AdvancedTypographic.Aat;
using SixLabors.Fonts.Tables.AdvancedTypographic.Variations;
using SixLabors.Fonts.Tables.Cff;
using SixLabors.Fonts.Tables.General;
using SixLabors.Fonts.Tables.General.Colr;
using SixLabors.Fonts.Tables.General.Kern;
using SixLabors.Fonts.Tables.General.Post;
using SixLabors.Fonts.Tables.General.Svg;
using SixLabors.Fonts.Tables.TrueType;
using SixLabors.Fonts.Tables.TrueType.Hinting;
using SixLabors.Fonts.Unicode;

namespace SixLabors.Fonts;

/// <summary>
/// <para>
/// Represents a font face with metrics, which is a set of glyphs with a specific style (regular, italic, bold etc).
/// </para>
/// <para>The font source is a stream.</para>
/// </summary>
internal partial class StreamFontMetrics : FontMetrics
{
    private readonly TrueTypeFontTables? trueTypeFontTables;
    private readonly CompactFontTables? compactFontTables;
    private readonly OutlineType outlineType;

    // https://docs.microsoft.com/en-us/typography/opentype/spec/otff#font-tables
    private readonly ConcurrentDictionary<(
        int CodePoint,
        ushort Id,
        TextAttributes Attributes,
        ColorFontSupport ColorSupport,
        bool IsVerticalLayout,
        FontPalette? Palette), FontGlyphMetrics> glyphCache;

    private readonly ConcurrentDictionary<(int CodePoint, int NextCodePoint), (bool Success, ushort GlyphId, bool SkipNextCodePoint)> glyphIdCache;
    private readonly ConcurrentDictionary<ushort, (bool Success, CodePoint CodePoint)> codePointCache;
    private readonly FontSource source;
    private SvgGlyphSource? svgGlyphSource;
    private readonly FontDescription description;
    private readonly HorizontalMetrics horizontalMetrics;
    private readonly VerticalMetrics verticalMetrics;
    private ushort unitsPerEm;
    private float scaleFactor;
    private short subscriptXSize;
    private short subscriptYSize;
    private short subscriptXOffset;
    private short subscriptYOffset;
    private short superscriptXSize;
    private short superscriptYSize;
    private short superscriptXOffset;
    private short superscriptYOffset;
    private short strikeoutSize;
    private short strikeoutPosition;
    private short xHeight;
    private short capHeight;
    private short underlinePosition;
    private short underlineThickness;
    private float italicAngle;

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamFontMetrics"/> class.
    /// </summary>
    /// <param name="tables">The True Type font tables.</param>
    /// <param name="source">The source used to retrieve table data for this face.</param>
    /// <param name="glyphVariationProcessor">An optional glyph variation processor for handling variable fonts.</param>
    public StreamFontMetrics(TrueTypeFontTables tables, FontSource source, GlyphVariationProcessor? glyphVariationProcessor = null)
    {
        this.trueTypeFontTables = tables;
        this.outlineType = OutlineType.TrueType;
        this.description = new FontDescription(tables.Name, tables.Os2, tables.Head);
        this.GlyphVariationProcessor = glyphVariationProcessor;
        this.glyphIdCache = new();
        this.codePointCache = new();
        this.glyphCache = new();
        this.source = source;

        (HorizontalMetrics HorizontalMetrics, VerticalMetrics VerticalMetrics) metrics = this.Initialize(tables);
        this.horizontalMetrics = metrics.HorizontalMetrics;
        this.verticalMetrics = metrics.VerticalMetrics;

        this.interpreterPool = new ObjectPool<TrueTypeInterpreter>(new TrueTypeInterpreterPooledObjectPolicy(this));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamFontMetrics"/> class.
    /// </summary>
    /// <param name="tables">The Compact Font tables.</param>
    /// <param name="source">The source used to retrieve table data for this face.</param>
    /// <param name="glyphVariationProcessor">An optional glyph variation processor for handling variable fonts.</param>
    public StreamFontMetrics(CompactFontTables tables, FontSource source, GlyphVariationProcessor? glyphVariationProcessor = null)
    {
        this.compactFontTables = tables;
        this.outlineType = OutlineType.CFF;
        this.description = new FontDescription(tables.Name, tables.Os2, tables.Head);
        this.GlyphVariationProcessor = glyphVariationProcessor;
        this.glyphIdCache = new();
        this.codePointCache = new();
        this.glyphCache = new();
        this.source = source;

        (HorizontalMetrics HorizontalMetrics, VerticalMetrics VerticalMetrics) metrics = this.Initialize(tables);
        this.horizontalMetrics = metrics.HorizontalMetrics;
        this.verticalMetrics = metrics.VerticalMetrics;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamFontMetrics"/> class as a variation instance,
    /// sharing variation-independent caches from the base instance.
    /// Only the glyph cache (which depends on variation coordinates) is fresh.
    /// </summary>
    private StreamFontMetrics(
        TrueTypeFontTables tables,
        GlyphVariationProcessor processor,
        ConcurrentDictionary<(int CodePoint, int NextCodePoint), (bool Success, ushort GlyphId, bool SkipNextCodePoint)> sharedGlyphIdCache,
        ConcurrentDictionary<ushort, (bool Success, CodePoint CodePoint)> sharedCodePointCache,
        SvgGlyphSource? svgGlyphSource,
        FontSource source)
    {
        this.trueTypeFontTables = tables;
        this.outlineType = OutlineType.TrueType;
        this.description = new FontDescription(tables.Name, tables.Os2, tables.Head);
        this.GlyphVariationProcessor = processor;
        this.glyphIdCache = sharedGlyphIdCache;
        this.codePointCache = sharedCodePointCache;
        this.glyphCache = new();
        this.svgGlyphSource = svgGlyphSource;
        this.source = source;

        (HorizontalMetrics HorizontalMetrics, VerticalMetrics VerticalMetrics) metrics = this.Initialize(tables);
        this.horizontalMetrics = metrics.HorizontalMetrics;
        this.verticalMetrics = metrics.VerticalMetrics;

        this.interpreterPool = new ObjectPool<TrueTypeInterpreter>(new TrueTypeInterpreterPooledObjectPolicy(this));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StreamFontMetrics"/> class as a variation instance,
    /// sharing variation-independent caches from the base instance.
    /// Only the glyph cache (which depends on variation coordinates) is fresh.
    /// </summary>
    private StreamFontMetrics(
        CompactFontTables tables,
        GlyphVariationProcessor processor,
        ConcurrentDictionary<(int CodePoint, int NextCodePoint), (bool Success, ushort GlyphId, bool SkipNextCodePoint)> sharedGlyphIdCache,
        ConcurrentDictionary<ushort, (bool Success, CodePoint CodePoint)> sharedCodePointCache,
        SvgGlyphSource? svgGlyphSource,
        FontSource source)
    {
        this.compactFontTables = tables;
        this.outlineType = OutlineType.CFF;
        this.description = new FontDescription(tables.Name, tables.Os2, tables.Head);
        this.GlyphVariationProcessor = processor;
        this.glyphIdCache = sharedGlyphIdCache;
        this.codePointCache = sharedCodePointCache;
        this.glyphCache = new();
        this.svgGlyphSource = svgGlyphSource;
        this.source = source;

        (HorizontalMetrics HorizontalMetrics, VerticalMetrics VerticalMetrics) metrics = this.Initialize(tables);
        this.horizontalMetrics = metrics.HorizontalMetrics;
        this.verticalMetrics = metrics.VerticalMetrics;
    }

    public HeadTable.HeadFlags HeadFlags { get; private set; }

    public GlyphVariationProcessor? GlyphVariationProcessor { get; private set; }

    /// <inheritdoc/>
    public override FontDescription Description => this.description;

    /// <inheritdoc/>
    public override ushort UnitsPerEm => this.unitsPerEm;

    /// <inheritdoc/>
    public override float ScaleFactor => this.scaleFactor;

    /// <inheritdoc/>
    public override HorizontalMetrics HorizontalMetrics => this.horizontalMetrics;

    /// <inheritdoc/>
    public override VerticalMetrics VerticalMetrics => this.verticalMetrics;

    /// <inheritdoc/>
    internal override bool HasUnicodeVariationSequences
    {
        get
        {
            CMapTable cmap = this.outlineType == OutlineType.TrueType
                ? this.trueTypeFontTables!.Cmap
                : this.compactFontTables!.Cmap;

            return cmap.HasVariationSequences;
        }
    }

    /// <inheritdoc/>
    public override short SubscriptXSize => this.subscriptXSize;

    /// <inheritdoc/>
    public override short SubscriptYSize => this.subscriptYSize;

    /// <inheritdoc/>
    public override short SubscriptXOffset => this.subscriptXOffset;

    /// <inheritdoc/>
    public override short SubscriptYOffset => this.subscriptYOffset;

    /// <inheritdoc/>
    public override short SuperscriptXSize => this.superscriptXSize;

    /// <inheritdoc/>
    public override short SuperscriptYSize => this.superscriptYSize;

    /// <inheritdoc/>
    public override short SuperscriptXOffset => this.superscriptXOffset;

    /// <inheritdoc/>
    public override short SuperscriptYOffset => this.superscriptYOffset;

    /// <inheritdoc/>
    public override short StrikeoutSize => this.strikeoutSize;

    /// <inheritdoc/>
    public override short XHeight => this.xHeight;

    /// <inheritdoc/>
    public override short CapHeight => this.capHeight;

    /// <inheritdoc/>
    public override short StrikeoutPosition => this.strikeoutPosition;

    /// <inheritdoc/>
    public override short UnderlinePosition => this.underlinePosition;

    /// <inheritdoc/>
    public override short UnderlineThickness => this.underlineThickness;

    /// <inheritdoc/>
    public override float ItalicAngle => this.italicAngle;

    /// <summary>
    /// Gets the shared table set for this outline format.
    /// </summary>
    private IFontTables FontTables => this.outlineType == OutlineType.TrueType
        ? this.trueTypeFontTables!
        : this.compactFontTables!;

    /// <inheritdoc/>
    public override bool TryGetTableData(Tag tag, out ReadOnlyMemory<byte> table)
        => this.source.TryGetTableData(tag, out table);

    /// <inheritdoc/>
    public override Stream OpenStream()
        => this.source.OpenStream();

    /// <inheritdoc/>
    internal override bool TryGetGlyphId(CodePoint codePoint, out ushort glyphId)
        => this.TryGetGlyphId(codePoint, null, out glyphId, out bool _);

    /// <inheritdoc/>
    internal override bool TryGetGlyphId(CodePoint codePoint, CodePoint? nextCodePoint, out ushort glyphId, out bool skipNextCodePoint)
    {
        CMapTable cmap = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Cmap
            : this.compactFontTables!.Cmap;

        (bool success, ushort id, bool skip) = this.glyphIdCache.GetOrAdd(
                       (codePoint.Value, nextCodePoint?.Value ?? -1),
                       static (_, arg) =>
                       {
                           bool success = arg.cmap.TryGetGlyphId(arg.codePoint, arg.nextCodePoint, out ushort id, out bool skip);
                           return (success, id, skip);
                       },
                       (cmap, codePoint, nextCodePoint));

        glyphId = id;
        skipNextCodePoint = skip;
        return success;
    }

    /// <inheritdoc/>
    internal override bool TryGetCodePoint(ushort glyphId, out CodePoint codePoint)
    {
        CMapTable cmap = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Cmap
            : this.compactFontTables!.Cmap;

        (bool success, CodePoint value) = this.codePointCache.GetOrAdd(
            glyphId,
            static (glyphId, arg) =>
            {
                bool success = arg.TryGetCodePoint(glyphId, out CodePoint codePoint);
                return (success, codePoint);
            },
            cmap);

        codePoint = value;
        return success;
    }

    /// <inheritdoc/>
    internal override bool TryGetGlyphClass(ushort glyphId, [NotNullWhen(true)] out GlyphClassDef? glyphClass)
    {
        GlyphDefinitionTable? gdef = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Gdef
            : this.compactFontTables!.Gdef;

        glyphClass = null;
        return gdef is not null && gdef.TryGetGlyphClass(glyphId, out glyphClass);
    }

    /// <inheritdoc/>
    internal override bool TryGetMarkAttachmentClass(ushort glyphId, [NotNullWhen(true)] out GlyphClassDef? markAttachmentClass)
    {
        GlyphDefinitionTable? gdef = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Gdef
            : this.compactFontTables!.Gdef;

        markAttachmentClass = null;
        return gdef is not null && gdef.TryGetMarkAttachmentClass(glyphId, out markAttachmentClass);
    }

    /// <inheritdoc/>
    public override bool TryGetVariationAxes(out ReadOnlyMemory<VariationAxis> variationAxes)
    {
        FVarTable? fvar = this.trueTypeFontTables?.Fvar ?? this.compactFontTables?.FVar;
        Tables.General.Name.NameTable? names = this.trueTypeFontTables?.Name ?? this.compactFontTables?.Name;

        if (fvar == null)
        {
            variationAxes = ReadOnlyMemory<VariationAxis>.Empty;
            return false;
        }

        VariationAxis[] axes = new VariationAxis[fvar.Axes.Length];
        for (int i = 0; i < fvar.Axes.Length; i++)
        {
            VariationAxisRecord axis = fvar.Axes[i];
            string name = names != null ? names.GetNameById(CultureInfo.InvariantCulture, axis.AxisNameId) : string.Empty;
            axes[i] = new VariationAxis()
            {
                Tag = axis.Tag,
                Min = axis.MinValue,
                Max = axis.MaxValue,
                Default = axis.DefaultValue,
                Name = name
            };
        }

        variationAxes = axes;
        return true;
    }

    /// <inheritdoc/>
    internal override bool IsInMarkFilteringSet(ushort markGlyphSetIndex, ushort glyphId)
    {
        GlyphDefinitionTable? gdef = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Gdef
            : this.compactFontTables!.Gdef;

        return gdef is not null && gdef.IsInMarkGlyphSet(markGlyphSetIndex, glyphId);
    }

    /// <inheritdoc/>
    public override bool TryGetGlyphMetrics(
        CodePoint codePoint,
        TextAttributes textAttributes,
        TextDecorations textDecorations,
        LayoutMode layoutMode,
        ColorFontSupport support,
        FontPalette? palette,
        [NotNullWhen(true)] out FontGlyphMetrics? metrics)
    {
        // We return metrics for the special glyph representing a missing character, commonly known as .notdef.
        this.TryGetGlyphId(codePoint, out ushort glyphId);
        metrics = this.GetGlyphMetrics(codePoint, glyphId, textAttributes, textDecorations, layoutMode, support, palette);
        return true;
    }

    /// <inheritdoc/>
    public override bool TryGetGlyphMetrics(
        ushort glyphId,
        TextAttributes textAttributes,
        TextDecorations textDecorations,
        LayoutMode layoutMode,
        ColorFontSupport support,
        FontPalette? palette,
        [NotNullWhen(true)] out FontGlyphMetrics? metrics)
    {
        ushort glyphCount = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Maxp.GlyphCount
            : this.compactFontTables!.Maxp.GlyphCount;

        if (glyphId >= glyphCount)
        {
            metrics = null;
            return false;
        }

        // The outline is keyed by glyph id, not codepoint, so a glyph renders regardless of whether the
        // reverse cmap lookup succeeds. Ligatures, substituted glyphs and .notdef have no codepoint, and
        // bailing here would drop them entirely. Recover the codepoint when possible (it only feeds the
        // skip/whitespace heuristics and GlyphRendererParameters.CodePoint); otherwise fall back to default.
        _ = this.TryGetCodePoint(glyphId, out CodePoint codePoint);
        metrics = this.GetGlyphMetrics(codePoint, glyphId, textAttributes, textDecorations, layoutMode, support, palette);
        return true;
    }

    /// <inheritdoc/>
    internal override FontGlyphMetrics GetGlyphMetrics(
        CodePoint codePoint,
        ushort glyphId,
        TextAttributes textAttributes,
        TextDecorations textDecorations,
        LayoutMode layoutMode,
        ColorFontSupport support,
        FontPalette? palette)

        // We overwrite the cache entry for this type should the attributes change.
        => this.glyphCache.GetOrAdd(
            CreateCacheKey(
                in codePoint,
                glyphId,
                textAttributes,
                support,
                AdvancedTypographicUtils.IsVerticalGlyph(codePoint, layoutMode),
                palette),
            static (key, arg) =>

            arg.Item3.CreateGlyphMetrics(
                in arg.codePoint,
                key.Id,
                key.Id == 0 ? GlyphType.Fallback : GlyphType.Standard,
                key.Attributes,
                arg.textDecorations,
                key.ColorSupport,
                key.IsVerticalLayout,
                key.Palette),
            (textDecorations, codePoint, this));

    /// <inheritdoc/>
    internal override bool HasColorTable(ColorFontSupport colorSupport)
    {
        ColrTable? colr = this.trueTypeFontTables?.Colr ?? this.compactFontTables?.Colr;
        if (colr is not null &&
            ((colorSupport & ColorFontSupport.ColrV0) == ColorFontSupport.ColrV0 ||
                ((colorSupport & ColorFontSupport.ColrV1) == ColorFontSupport.ColrV1 && colr.Version >= 1)))
        {
            return true;
        }

        SvgTable? svg = this.trueTypeFontTables?.Svg ?? this.compactFontTables?.Svg;
        return svg is not null && (colorSupport & ColorFontSupport.Svg) == ColorFontSupport.Svg;
    }

    /// <inheritdoc />
    public override ReadOnlyMemory<CodePoint> GetAvailableCodePoints()
    {
        CMapTable cmap = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Cmap
            : this.compactFontTables!.Cmap;

        return cmap.GetAvailableCodePoints();
    }

    /// <inheritdoc/>
    internal override bool TryGetGSubTable([NotNullWhen(true)] out GSubTable? gSubTable)
    {
        gSubTable = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.GSub
            : this.compactFontTables!.GSub;

        return gSubTable is not null;
    }

    /// <inheritdoc/>
    internal override bool TryGetGPosTable([NotNullWhen(true)] out GPosTable? gPosTable)
    {
        gPosTable = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.GPos
            : this.compactFontTables!.GPos;

        return gPosTable is not null;
    }

    /// <inheritdoc/>
    internal override bool TryGetBaselineCoordinate(Tag baselineTag, bool isVerticalLayout, out short coordinate)
    {
        BaseTable? baseTable = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Base
            : this.compactFontTables!.Base;

        if (baseTable is null)
        {
            coordinate = 0;
            return false;
        }

        return baseTable.TryGetBaselineCoordinate(baselineTag, isVerticalLayout, out coordinate);
    }

    /// <inheritdoc/>
    internal override ShapePlan ApplySubstitution(ShapingBuffer buffer, ScriptItemizer.ShapingRun run)
    {
        IFontTables tables = this.FontTables;
        MorphTable? morph = tables.Morx;
        morph ??= tables.Mort;
        GSubTable? gsub = tables.GSub;

        // Prefer morx to mort. Follow HarfBuzz's substitution rule for a font
        // with both AAT and GSUB. Use GSUB for vertical spans and AAT for horizontal spans.
        if (morph is not null && (gsub is null || !run.IsVertical))
        {
            return morph.ApplySubstitution(this, buffer, run);
        }

        if (gsub is not null)
        {
            return gsub.ApplySubstitution(this, buffer, run);
        }

        // Text preparation also applies to fonts with no substitution table.
        return ScriptItemizer.PlanRun(this, buffer, run, buffer.SpanStart);
    }

    /// <inheritdoc/>
    internal override bool TryGetKerningOffset(ushort currentId, ushort nextId, out Vector2 vector)
    {
        IFontTables tables = this.FontTables;
        if (tables.Kerx is KerxTable kerx && kerx.TryGetKerningOffset(currentId, nextId, out vector))
        {
            return true;
        }

        if (tables.Kern is KernTable kern)
        {
            return kern.TryGetKerningOffset(currentId, nextId, out vector);
        }

        vector = default;
        return false;
    }

    /// <inheritdoc/>
    internal override void UpdatePositions(ShapingBuffer buffer, ShapePlan plan, bool vertical)
    {
        IFontTables tables = this.FontTables;
        GPosTable? gpos = tables.GPos;
        KerxTable? kerx = tables.Kerx;

        bool kerned = false;
        KerningMode kerningMode = buffer.TextOptions.KerningMode;

        // GPOS runs the shaper's mark-zeroing stages around its lookups.
        if (gpos is not null)
        {
            GPosTable.KerningFallback? kerningFallback = kerningMode != KerningMode.None ? kerx?.PairKerningFallback : null;
            gpos.TryUpdatePositions(this, buffer, plan, vertical, kerningFallback, out kerned);
        }
        else if (kerx is not null)
        {
            // HarfBuzz keeps mark advances when kerx handles positioning.
            kerx.TryUpdatePositions(this, buffer, vertical, out kerned);
        }
        else
        {
            // The fallback runs the shaper's early mark-zeroing stage before legacy kerning.
            this.ZeroMarkAdvances(buffer, plan, MarkZeroingMode.PreGPos);
        }

        // A positioning table can place marks and leave pair spacing to legacy kern.
        if (!kerned && kerningMode != KerningMode.None)
        {
            KernTable? kern = tables.Kern;
            if (kern?.Count > 0)
            {
                // Calculate the legacy kerning bound from the active span's end index.
                int maxCount = AdvancedTypographicUtils.GetMaxAllowableShapingCollectionCount(buffer.SpanEnd);
                int end = Math.Min(buffer.SpanEnd - 1, maxCount);
                if (buffer.HorizontalScriptDirection == ScriptHorizontalDirection.LeftToRight)
                {
                    // Forced right-to-left text keeps the glyph order within each
                    // grapheme. Across graphemes, the later grapheme draws first.
                    // Keep the first and last non-mark glyphs to find each pair
                    // in drawing order while leaving the buffer in input order.
                    int first = -1;
                    int last = -1;
                    int precedingFirst = -1;
                    for (int index = buffer.SpanStart; index <= end; index++)
                    {
                        ref GlyphShapingData glyph = ref buffer[index];
                        if (glyph.IsHidden || glyph.IsDefaultIgnorable || CodePoint.IsMark(glyph.CodePoint))
                        {
                            continue;
                        }

                        if (first < 0 || glyph.GraphemeIndex != buffer[first].GraphemeIndex)
                        {
                            if (precedingFirst >= 0)
                            {
                                kern.UpdatePositions(this, buffer, last, precedingFirst);
                            }

                            precedingFirst = first;
                            first = index;
                        }
                        else
                        {
                            kern.UpdatePositions(this, buffer, last, index);
                        }

                        last = index;
                    }

                    if (precedingFirst >= 0)
                    {
                        kern.UpdatePositions(this, buffer, last, precedingFirst);
                    }
                }
                else
                {
                    for (int index = buffer.SpanStart; index < end; index++)
                    {
                        kern.UpdatePositions(this, buffer, index, index + 1);
                    }
                }
            }
        }

        if (gpos is null && kerx is null)
        {
            // Place fallback marks after kerning so their offsets use the adjusted advances.
            this.ZeroMarkAdvances(buffer, plan, MarkZeroingMode.PostGpos);
            if (plan.Shaper.FallbackMarkPositioning)
            {
                FallbackMarkPositioner.Apply(this, buffer);
            }
        }
    }

    /// <summary>
    /// Applies a script's mark-zeroing stage when the font has no positioning table to host that stage.
    /// </summary>
    /// <param name="buffer">The positioned glyph buffer.</param>
    /// <param name="plan">The shape plan for the active span.</param>
    /// <param name="mode">The mark-zeroing stage to apply.</param>
    private void ZeroMarkAdvances(ShapingBuffer buffer, ShapePlan plan, MarkZeroingMode mode)
    {
        if (plan.Shaper.MarkZeroingMode != mode)
        {
            return;
        }

        // AAT shapers use MarkZeroingMode.None. For this plan, use the
        // removed advance to keep the mark over its base.
        int index = buffer.SpanStart;
        AdvancedTypographicUtils.ZeroMarkAdvances(this, buffer, index, buffer.SpanEnd - index, true);
    }

    /// <inheritdoc/>
    internal override float GetGDefVariationDelta(uint packedVariationIndex)
    {
        if (packedVariationIndex == 0 || this.GlyphVariationProcessor is null)
        {
            return 0;
        }

        GlyphDefinitionTable? gdef = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables!.Gdef
            : this.compactFontTables!.Gdef;

        if (gdef?.ItemVariationStore is null)
        {
            return 0;
        }

        // Remove the one-based encoding before separating the two uint16 indices.
        packedVariationIndex--;

        // The packed index encodes two uint16 values:
        // - Upper 16 bits: outer index (selects the ItemVariationData subtable)
        // - Lower 16 bits: inner index (selects the DeltaSet within that subtable)
        int outerIndex = (int)(packedVariationIndex >> 16);
        int innerIndex = (int)(packedVariationIndex & 0xFFFF);
        return this.GlyphVariationProcessor.Delta(gdef.ItemVariationStore, outerIndex, innerIndex);
    }

    /// <inheritdoc/>
    internal override ReadOnlySpan<float> GetNormalizedCoordinates()
        => this.GlyphVariationProcessor is not null
            ? this.GlyphVariationProcessor.NormalizedCoordinates
            : [];

    /// <summary>
    /// Creates a new <see cref="StreamFontMetrics"/> instance that shares all immutable table data
    /// with this instance but uses a new <see cref="GlyphVariationProcessor"/> initialized
    /// to the specified variation axis settings.
    /// </summary>
    /// <param name="variations">The variation axis settings to apply.</param>
    /// <returns>A new <see cref="StreamFontMetrics"/> configured for the requested variation.</returns>
    public StreamFontMetrics CreateVariationInstance(FontVariation[] variations)
    {
        FVarTable? fvar = this.outlineType == OutlineType.TrueType
            ? this.trueTypeFontTables?.Fvar
            : this.compactFontTables?.FVar;

        if (fvar is null)
        {
            // Not a variable font; return this instance unchanged.
            return this;
        }

        // Map FontVariation tags to user coordinate array (indexed by fvar axis order).
        // Start with default axis values so unspecified axes remain at their defaults.
        float[] userCoordinates = new float[fvar.AxisCount];
        for (int i = 0; i < fvar.AxisCount; i++)
        {
            userCoordinates[i] = fvar.Axes[i].DefaultValue;
        }

        for (int v = 0; v < variations.Length; v++)
        {
            FontVariation variation = variations[v];
            for (int i = 0; i < fvar.AxisCount; i++)
            {
                if (fvar.Axes[i].Tag == variation.Tag)
                {
                    // A malformed but usable font can repeat an axis tag. A tag-value setting applies to every matching axis.
                    userCoordinates[i] = variation.Value;
                }
            }
        }

        // Create a new processor with the user coordinates. Shares all table references.
        if (this.outlineType == OutlineType.TrueType)
        {
            TrueTypeFontTables tables = this.trueTypeFontTables!;
            ItemVariationStore? itemVariationStore = tables.Hvar?.ItemVariationStore ?? tables.Vvar?.ItemVariationStore;
            GlyphVariationProcessor processor = new(
                itemVariationStore,
                fvar,
                tables.Avar,
                tables.Gvar,
                tables.Hvar,
                tables.Vvar,
                tables.Mvar,
                tables.Cvar,
                userCoordinates);

            return new StreamFontMetrics(tables, processor, this.glyphIdCache, this.codePointCache, this.svgGlyphSource, this.source);
        }
        else
        {
            CompactFontTables tables = this.compactFontTables!;
            ItemVariationStore? itemVariationStore = tables.Cff.ItemVariationStore;
            GlyphVariationProcessor processor = new(
                itemVariationStore,
                fvar,
                tables.AVar,
                tables.GVar,
                tables.HVar,
                tables.VVar,
                tables.MVar,
                userCoordinates: userCoordinates);

            return new StreamFontMetrics(tables, processor, this.glyphIdCache, this.codePointCache, this.svgGlyphSource, this.source);
        }
    }

    /// <summary>
    /// Reads a <see cref="StreamFontMetrics"/> from the specified stream.
    /// </summary>
    /// <param name="stream">The stream positioned at the font face data.</param>
    /// <param name="source">The source used to retrieve raw font data for this face.</param>
    /// <returns>A <see cref="StreamFontMetrics"/>.</returns>
    public static StreamFontMetrics LoadFont(Stream stream, FontSource source)
    {
        using FontReader reader = new(stream);
        return LoadFont(reader, source);
    }

    private static StreamFontMetrics LoadFont(FontReader reader, FontSource source)
    {
        if (reader.OutlineType == OutlineType.TrueType)
        {
            return LoadTrueTypeFont(reader, source);
        }

        return LoadCompactFont(reader, source);
    }

    private (HorizontalMetrics HorizontalMetrics, VerticalMetrics VerticalMetrics) Initialize<T>(T tables)
        where T : IFontTables
    {
        HeadTable head = tables.Head;
        HorizontalHeadTable hhea = tables.Hhea;
        VerticalHeadTable? vhea = tables.Vhea;
        OS2Table os2 = tables.Os2;
        PostTable post = tables.Post;

        this.HeadFlags = head.Flags;
        this.unitsPerEm = head.UnitsPerEm;
        this.scaleFactor = this.unitsPerEm * 72F; // 72 * UnitsPerEm means 1pt = 1px
        this.subscriptXSize = os2.SubscriptXSize;
        this.subscriptYSize = os2.SubscriptYSize;
        this.subscriptXOffset = os2.SubscriptXOffset;
        this.subscriptYOffset = os2.SubscriptYOffset;
        this.superscriptXSize = os2.SuperscriptXSize;
        this.superscriptYSize = os2.SuperscriptYSize;
        this.superscriptXOffset = os2.SuperscriptXOffset;
        this.superscriptYOffset = os2.SuperscriptYOffset;
        this.strikeoutSize = os2.StrikeoutSize;
        this.strikeoutPosition = os2.StrikeoutPosition;
        this.xHeight = os2.XHeight;
        this.capHeight = os2.CapHeight;
        this.underlinePosition = post.UnderlinePosition;
        this.underlineThickness = post.UnderlineThickness;
        this.italicAngle = post.ItalicAngle;

        HorizontalMetrics horizontalMetrics = InitializeHorizontalMetrics(hhea, vhea, os2);
        VerticalMetrics verticalMetrics = InitializeVerticalMetrics(horizontalMetrics, vhea);

        // Apply MVAR deltas for the current variation coordinates.
        if (this.GlyphVariationProcessor is not null)
        {
            this.ApplyMVarDeltas(horizontalMetrics, verticalMetrics);
        }

        return (horizontalMetrics, verticalMetrics);
    }

    private static HorizontalMetrics InitializeHorizontalMetrics(HorizontalHeadTable hhea, VerticalHeadTable? vhea, OS2Table os2)
    {
        short ascender;
        short descender;
        short lineGap;
        short lineHeight;
        short advanceWidthMax;
        short advanceHeightMax;

        // https://www.microsoft.com/typography/otspec/recom.htm#tad
        // We use the same approach as FreeType for calculating the the global  ascender, descender,  and
        // height of  OpenType fonts for consistency.
        //
        // 1.If the OS/ 2 table exists and the fsSelection bit 7 is set (USE_TYPO_METRICS), trust the font
        //   and use the Typo* metrics.
        // 2.Otherwise, use the HorizontalHeadTable "hhea" table's metrics.
        // 3.If they are zero and the OS/ 2 table exists,
        //    - Use the OS/ 2 table's sTypo* metrics if they are non-zero.
        //    - Otherwise, use the OS / 2 table's usWin* metrics.
        bool useTypoMetrics = (os2.FontStyle & OS2Table.FontStyleSelection.USE_TYPO_METRICS) == OS2Table.FontStyleSelection.USE_TYPO_METRICS;
        if (useTypoMetrics)
        {
            ascender = os2.TypoAscender;
            descender = os2.TypoDescender;
            lineGap = os2.TypoLineGap;
            lineHeight = (short)(ascender - descender + lineGap);
        }
        else
        {
            ascender = hhea.Ascender;
            descender = hhea.Descender;
            lineGap = hhea.LineGap;
            lineHeight = (short)(ascender - descender + lineGap);
        }

        if (ascender == 0 || descender == 0)
        {
            if (os2.TypoAscender != 0 || os2.TypoDescender != 0)
            {
                ascender = os2.TypoAscender;
                descender = os2.TypoDescender;
                lineGap = os2.TypoLineGap;
                lineHeight = (short)(ascender - descender + lineGap);
            }
            else
            {
                ascender = (short)os2.WinAscent;
                descender = (short)-os2.WinDescent;
                lineHeight = (short)(ascender - descender);
            }
        }

        advanceWidthMax = (short)hhea.AdvanceWidthMax;
        advanceHeightMax = vhea == null ? lineHeight : vhea.AdvanceHeightMax;

        return new()
        {
            Ascender = ascender,
            Descender = descender,
            LineGap = lineGap,
            LineHeight = lineHeight,
            AdvanceWidthMax = advanceWidthMax,
            AdvanceHeightMax = advanceHeightMax
        };
    }

    private static VerticalMetrics InitializeVerticalMetrics(HorizontalMetrics metrics, VerticalHeadTable? vhea)
    {
        VerticalMetrics verticalMetrics = new()
        {
            Ascender = metrics.Ascender,
            Descender = metrics.Descender,
            LineGap = metrics.LineGap,
            LineHeight = metrics.LineHeight,
            AdvanceWidthMax = metrics.AdvanceWidthMax,
            AdvanceHeightMax = metrics.AdvanceHeightMax,
            Synthesized = true
        };

        if (vhea is null)
        {
            return verticalMetrics;
        }

        short ascender = vhea.Ascender;

        // Always negative due to the grid orientation.
        short descender = (short)(vhea.Descender > 0 ? -vhea.Descender : vhea.Descender);
        short lineGap = vhea.LineGap;
        short lineHeight = (short)(ascender - descender + lineGap);

        verticalMetrics.Ascender = ascender;
        verticalMetrics.Descender = descender;
        verticalMetrics.LineGap = lineGap;
        verticalMetrics.LineHeight = lineHeight;
        verticalMetrics.Synthesized = false;

        return verticalMetrics;
    }

    /// <summary>
    /// Applies MVAR (Metrics Variations) deltas to all font-wide metrics.
    /// MVAR adjusts global metrics (ascender, descender, line gap, strikeout, underline, etc.)
    /// based on the current variation coordinates.
    /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/mvar"/>
    /// </summary>
    private void ApplyMVarDeltas(HorizontalMetrics horizontalMetrics, VerticalMetrics verticalMetrics)
    {
        GlyphVariationProcessor processor = this.GlyphVariationProcessor!;

        // MVAR tags are 4-byte big-endian ASCII values.
        // Horizontal metrics from OS/2 or hhea.
        horizontalMetrics.Ascender += (short)MathF.Round(processor.GetMVarDelta(MVarTag.HorizontalAscender));
        horizontalMetrics.Descender += (short)MathF.Round(processor.GetMVarDelta(MVarTag.HorizontalDescender));
        horizontalMetrics.LineGap += (short)MathF.Round(processor.GetMVarDelta(MVarTag.HorizontalLineGap));
        horizontalMetrics.LineHeight = (short)(horizontalMetrics.Ascender - horizontalMetrics.Descender + horizontalMetrics.LineGap);

        // Vertical metrics from vhea.
        if (!verticalMetrics.Synthesized)
        {
            verticalMetrics.Ascender += (short)MathF.Round(processor.GetMVarDelta(MVarTag.VerticalAscender));
            verticalMetrics.Descender += (short)MathF.Round(processor.GetMVarDelta(MVarTag.VerticalDescender));
            verticalMetrics.LineGap += (short)MathF.Round(processor.GetMVarDelta(MVarTag.VerticalLineGap));
            verticalMetrics.LineHeight = (short)(verticalMetrics.Ascender - verticalMetrics.Descender + verticalMetrics.LineGap);
        }

        // OS/2 subscript metrics.
        this.subscriptXSize += (short)MathF.Round(processor.GetMVarDelta(MVarTag.SubscriptXSize));
        this.subscriptYSize += (short)MathF.Round(processor.GetMVarDelta(MVarTag.SubscriptYSize));
        this.subscriptXOffset += (short)MathF.Round(processor.GetMVarDelta(MVarTag.SubscriptXOffset));
        this.subscriptYOffset += (short)MathF.Round(processor.GetMVarDelta(MVarTag.SubscriptYOffset));

        // OS/2 superscript metrics.
        this.superscriptXSize += (short)MathF.Round(processor.GetMVarDelta(MVarTag.SuperscriptXSize));
        this.superscriptYSize += (short)MathF.Round(processor.GetMVarDelta(MVarTag.SuperscriptYSize));
        this.superscriptXOffset += (short)MathF.Round(processor.GetMVarDelta(MVarTag.SuperscriptXOffset));
        this.superscriptYOffset += (short)MathF.Round(processor.GetMVarDelta(MVarTag.SuperscriptYOffset));

        // OS/2 strikeout metrics.
        this.strikeoutSize += (short)MathF.Round(processor.GetMVarDelta(MVarTag.StrikeoutSize));
        this.strikeoutPosition += (short)MathF.Round(processor.GetMVarDelta(MVarTag.StrikeoutPosition));

        // post underline metrics.
        this.underlinePosition += (short)MathF.Round(processor.GetMVarDelta(MVarTag.UnderlinePosition));
        this.underlineThickness += (short)MathF.Round(processor.GetMVarDelta(MVarTag.UnderlineThickness));
    }

    private static (
        int CodePoint,
        ushort Id,
        TextAttributes Attributes,
        ColorFontSupport ColorSupport,
        bool IsVerticalLayout,
        FontPalette? Palette) CreateCacheKey(
        in CodePoint codePoint,
        ushort glyphId,
        TextAttributes textAttributes,
        ColorFontSupport colorSupport,
        bool isVerticalLayout,
        FontPalette? palette)
        => (codePoint.Value, glyphId, textAttributes, colorSupport, isVerticalLayout, palette);

    private FontGlyphMetrics CreateGlyphMetrics(
        in CodePoint codePoint,
        ushort glyphId,
        GlyphType glyphType,
        TextAttributes textAttributes,
        TextDecorations textDecorations,
        ColorFontSupport colorSupport,
        bool isVerticalLayout,
        FontPalette? palette)
        => this.outlineType switch
        {
            OutlineType.TrueType => this.CreateTrueTypeGlyphMetrics(
                in codePoint,
                glyphId,
                glyphType,
                textAttributes,
                textDecorations,
                colorSupport,
                isVerticalLayout,
                palette),
            OutlineType.CFF => this.CreateCffGlyphMetrics(
                in codePoint,
                glyphId,
                glyphType,
                textAttributes,
                textDecorations,
                colorSupport,
                isVerticalLayout,
                palette),
            _ => throw new NotSupportedException(),
        };

    private SvgGlyphSource GetOrCreateSvgGlyphSource(SvgTable svgTable)
        => this.svgGlyphSource ??= new SvgGlyphSource(svgTable);
}
