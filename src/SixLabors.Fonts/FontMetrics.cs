// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using SixLabors.Fonts.Tables.AdvancedTypographic;
using SixLabors.Fonts.Tables.AdvancedTypographic.Variations;
using SixLabors.Fonts.Unicode;

namespace SixLabors.Fonts;

/// <summary>
/// Represents a font face with metrics, which is a set of glyphs with a specific style (regular, italic, bold etc).
/// </summary>
public abstract class FontMetrics
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FontMetrics"/> class.
    /// </summary>
    /// <param name="source">The source of the font face and its tables.</param>
    internal FontMetrics(FontSource source)
    {
        this.Source = source;
    }

    /// <summary>
    /// Gets the basic description of the face.
    /// </summary>
    public abstract FontDescription Description { get; }

    /// <summary>
    /// Gets the number of font units per EM square for this face.
    /// </summary>
    public abstract ushort UnitsPerEm { get; }

    /// <summary>
    /// Gets the scale factor that is applied to all glyphs in this face.
    /// Calculated as 72 * <see cref="UnitsPerEm"/> so that 1pt = 1px.
    /// </summary>
    public abstract float ScaleFactor { get; }

    /// <summary>
    /// Gets the metrics specific to horizontal text.
    /// </summary>
    public abstract HorizontalMetrics HorizontalMetrics { get; }

    /// <summary>
    /// Gets the metrics specific to vertical text.
    /// </summary>
    public abstract VerticalMetrics VerticalMetrics { get; }

    /// <summary>
    /// Gets a value indicating whether the font declares Unicode variation sequences.
    /// When it does not, glyph lookup never consumes the following codepoint, so
    /// shaping can skip decoding it. The conservative default reports support.
    /// </summary>
    internal virtual bool HasUnicodeVariationSequences => true;

    /// <summary>
    /// Gets the recommended horizontal size in font design units for subscripts for this font.
    /// </summary>
    public abstract short SubscriptXSize { get; }

    /// <summary>
    /// Gets the recommended vertical size in font design units for subscripts for this font.
    /// </summary>
    public abstract short SubscriptYSize { get; }

    /// <summary>
    /// Gets the recommended horizontal offset in font design units for subscripts for this font.
    /// </summary>
    public abstract short SubscriptXOffset { get; }

    /// <summary>
    /// Gets the recommended vertical offset in font design units for subscripts for this font.
    /// </summary>
    public abstract short SubscriptYOffset { get; }

    /// <summary>
    /// Gets the recommended horizontal size in font design units for superscripts for this font.
    /// </summary>
    public abstract short SuperscriptXSize { get; }

    /// <summary>
    /// Gets the recommended vertical size in font design units for superscripts for this font.
    /// </summary>
    public abstract short SuperscriptYSize { get; }

    /// <summary>
    /// Gets the recommended horizontal offset in font design units for superscripts for this font.
    /// </summary>
    public abstract short SuperscriptXOffset { get; }

    /// <summary>
    /// Gets the recommended vertical offset in font design units for superscripts for this font.
    /// </summary>
    public abstract short SuperscriptYOffset { get; }

    /// <summary>
    /// Gets thickness of the strikeout stroke in font design units.
    /// </summary>
    public abstract short StrikeoutSize { get; }

    /// <summary>
    /// Gets the x-height in font design units, or 0 when the font does not provide it.
    /// </summary>
    public abstract short XHeight { get; }

    /// <summary>
    /// Gets the cap height in font design units, or 0 when the font does not provide it.
    /// </summary>
    public abstract short CapHeight { get; }

    /// <summary>
    /// Gets the position of the top of the strikeout stroke relative to the baseline in font design units.
    /// </summary>
    public abstract short StrikeoutPosition { get; }

    /// <summary>
    /// Gets the suggested distance of the top of the underline from the baseline (negative values indicate below baseline).
    /// </summary>
    public abstract short UnderlinePosition { get; }

    /// <summary>
    /// Gets the suggested values for the underline thickness. In general, the underline thickness should match the thickness of
    /// the underscore character (U+005F LOW LINE), and should also match the strikeout thickness, which is specified in the OS/2 table.
    /// </summary>
    public abstract short UnderlineThickness { get; }

    /// <summary>
    /// Gets the italic angle in counter-clockwise degrees from the vertical. Zero for upright text, negative for text that leans to the right (forward).
    /// </summary>
    public abstract float ItalicAngle { get; }

    /// <summary>
    /// Gets the source shared by all variations of this face.
    /// Each face in a font collection has its own source at its own offset.
    /// </summary>
    internal FontSource Source { get; }

    /// <summary>
    /// Attempts to get the OpenType table data for the specified tag.
    /// </summary>
    /// <param name="tag">The table tag.</param>
    /// <param name="table">
    /// When this method returns, contains the table data if the table exists; otherwise, the default value.
    /// This parameter is passed uninitialized.
    /// </param>
    /// <returns><see langword="true"/> if the table exists; otherwise, <see langword="false"/>.</returns>
    public abstract bool TryGetTableData(Tag tag, out ReadOnlyMemory<byte> table);

    /// <summary>
    /// Opens a readable stream positioned at the font face data.
    /// </summary>
    /// <returns>A readable stream positioned at the font face data.</returns>
    public abstract Stream OpenStream();

    /// <summary>
    /// Gets the specified glyph id matching the codepoint.
    /// </summary>
    /// <param name="codePoint">The codepoint.</param>
    /// <param name="glyphId">
    /// When this method returns, contains the glyph id associated with the specified codepoint,
    /// if the codepoint is found; otherwise, <value>0</value>.
    /// This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the face contains a glyph for the specified codepoint; otherwise, <see langword="false"/>.
    /// </returns>
    internal abstract bool TryGetGlyphId(CodePoint codePoint, out ushort glyphId);

    /// <summary>
    /// Gets the specified glyph id matching the codepoint pair.
    /// </summary>
    /// <param name="codePoint">The codepoint.</param>
    /// <param name="nextCodePoint">The next codepoint. Can be null.</param>
    /// <param name="glyphId">
    /// When this method returns, contains the glyph id associated with the specified codepoint,
    /// if the codepoint is found; otherwise, <value>0</value>.
    /// This parameter is passed uninitialized.
    /// </param>
    /// <param name="skipNextCodePoint">
    /// When this method return, contains a value indicating whether the next codepoint should be skipped.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the face contains a glyph for the specified codepoint; otherwise, <see langword="false"/>.
    /// </returns>
    internal abstract bool TryGetGlyphId(CodePoint codePoint, CodePoint? nextCodePoint, out ushort glyphId, out bool skipNextCodePoint);

    /// <summary>
    /// Gets the specified glyph id matching the codepoint.
    /// </summary>
    /// <param name="glyphId">The glyph identifier.</param>
    /// <param name="codePoint">
    /// When this method returns, contains the codepoint associated with the specified glyph id,
    /// if the glyph id is found; otherwise, <value>default</value>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the face contains a codepoint for the specified glyph id; otherwise, <see langword="false"/>.
    /// </returns>
    internal abstract bool TryGetCodePoint(ushort glyphId, out CodePoint codePoint);

    /// <summary>
    /// Tries to get the glyph class for a given glyph id.
    /// The font needs to have a GDEF table defined.
    /// </summary>
    /// <param name="glyphId">The glyph identifier.</param>
    /// <param name="glyphClass">The glyph class.</param>
    /// <returns>true, if the glyph class could be retrieved.</returns>
    internal abstract bool TryGetGlyphClass(ushort glyphId, [NotNullWhen(true)] out GlyphClassDef? glyphClass);

    /// <summary>
    /// Tries to get the mark attachment class for a given glyph id.
    /// The font needs to have a GDEF table defined.
    /// </summary>
    /// <param name="glyphId">The glyph identifier.</param>
    /// <param name="markAttachmentClass">The mark attachment class.</param>
    /// <returns>true, if the mark attachment class could be retrieved.</returns>
    internal abstract bool TryGetMarkAttachmentClass(ushort glyphId, [NotNullWhen(true)] out GlyphClassDef? markAttachmentClass);

    /// <summary>
    /// Tries to get the variation axes that this font supports.
    /// The font needs to have a fvar table.
    /// </summary>
    /// <param name="variationAxes">A read-only memory region containing the variation axes.</param>
    /// <returns>True, if fvar table is present.</returns>
    public abstract bool TryGetVariationAxes(out ReadOnlyMemory<VariationAxis> variationAxes);

    /// <summary>
    /// Returns a value indicating whether the specified glyph is in the given mark filtering set.
    /// The font needs to have a GDEF table defined.
    /// </summary>
    /// <param name="markGlyphSetIndex">The mark glyph set index.</param>
    /// <param name="glyphId">The glyph identifier.</param>
    /// <returns>
    /// true, if the glyph is in the mark filtering set.
    /// </returns>
    internal abstract bool IsInMarkFilteringSet(ushort markGlyphSetIndex, ushort glyphId);

    /// <summary>
    /// Gets the glyph metrics for a given code point.
    /// </summary>
    /// <param name="codePoint">The Unicode code point to get the glyph for.</param>
    /// <param name="textAttributes">The text attributes applied to the glyph.</param>
    /// <param name="textDecorations">The text decorations applied to the glyph.</param>
    /// <param name="layoutMode">The layout mode applied to the glyph.</param>
    /// <param name="support">Options for enabling color font support during layout and rendering.</param>
    /// <param name="palette">The color palette selection for color fonts, or <see langword="null"/> for the font's default palette.</param>
    /// <param name="metrics">
    /// When this method returns, contains the metrics for the given codepoint and color support if the metrics
    /// are found; otherwise the default value. This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the face contains glyph metrics for the specified codepoint; otherwise, <see langword="false"/>.
    /// </returns>
    public abstract bool TryGetGlyphMetrics(
        CodePoint codePoint,
        TextAttributes textAttributes,
        TextDecorations textDecorations,
        LayoutMode layoutMode,
        ColorFontSupport support,
        FontPalette? palette,
        [NotNullWhen(true)] out FontGlyphMetrics? metrics);

    /// <summary>
    /// Gets the glyph metrics for a given glyph id.
    /// </summary>
    /// <param name="glyphId">The glyph identifier.</param>
    /// <param name="textAttributes">The text attributes applied to the glyph.</param>
    /// <param name="textDecorations">The text decorations applied to the glyph.</param>
    /// <param name="layoutMode">The layout mode applied to the glyph.</param>
    /// <param name="support">Options for enabling color font support during layout and rendering.</param>
    /// <param name="palette">The color palette selection for color fonts, or <see langword="null"/> for the font's default palette.</param>
    /// <param name="metrics">
    /// When this method returns, contains the metrics for the given glyph id and color support if the metrics
    /// are found; otherwise the default value. This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the face contains glyph metrics for the specified glyph id; otherwise, <see langword="false"/>.
    /// </returns>
    public abstract bool TryGetGlyphMetrics(
        ushort glyphId,
        TextAttributes textAttributes,
        TextDecorations textDecorations,
        LayoutMode layoutMode,
        ColorFontSupport support,
        FontPalette? palette,
        [NotNullWhen(true)] out FontGlyphMetrics? metrics);

    /// <summary>
    /// Gets the unicode codepoints for which a glyph exists in the font.
    /// </summary>
    /// <returns>A read-only memory region containing the available codepoints.</returns>
    public abstract ReadOnlyMemory<CodePoint> GetAvailableCodePoints();

    /// <summary>
    /// Gets the glyph metrics for a given code point and glyph id.
    /// </summary>
    /// <param name="codePoint">The Unicode codepoint.</param>
    /// <param name="glyphId">
    /// The previously matched or substituted glyph id for the codepoint in the face.
    /// If this value equals <value>0</value> the default fallback metrics are returned.
    /// </param>
    /// <param name="textAttributes">The text attributes applied to the glyph.</param>
    /// <param name="textDecorations">The text decorations applied to the glyph.</param>
    /// <param name="layoutMode">The layout mode applied to the glyph.</param>
    /// <param name="colorSupport">Options for enabling color font support during layout and rendering.</param>
    /// <param name="palette">The color palette selection for color fonts, or <see langword="null"/> for the font's default palette.</param>
    /// <returns>The font glyph metrics.</returns>
    internal abstract FontGlyphMetrics GetGlyphMetrics(
        CodePoint codePoint,
        ushort glyphId,
        TextAttributes textAttributes,
        TextDecorations textDecorations,
        LayoutMode layoutMode,
        ColorFontSupport colorSupport,
        FontPalette? palette);

    /// <summary>
    /// Gets a value indicating whether the font carries a color table of a kind
    /// <paramref name="colorSupport"/> enables: COLR for COLR v0, COLR version 1 for
    /// COLR v1, or SVG.
    /// </summary>
    /// <param name="colorSupport">Options for enabling color font support during layout and rendering.</param>
    /// <returns><see langword="true"/> when the font has an enabled color table.</returns>
    internal abstract bool HasColorTable(ColorFontSupport colorSupport);

    /// <summary>
    /// Tries to get the GSUB table.
    /// </summary>
    /// <param name="gSubTable">The GSUB table.</param>
    /// <returns>true, if the glyph class could be retrieved.</returns>
    internal abstract bool TryGetGSubTable([NotNullWhen(true)] out GSubTable? gSubTable);

    /// <summary>
    /// Tries to get the glyph positioning table.
    /// </summary>
    /// <param name="gPosTable">The glyph positioning table.</param>
    /// <returns><see langword="true"/> when the font contains the table; otherwise, <see langword="false"/>.</returns>
    internal abstract bool TryGetGPosTable([NotNullWhen(true)] out GPosTable? gPosTable);

    /// <summary>
    /// Tries to get the coordinate of the named baseline from the font's baseline table for
    /// the given layout direction, read from the default script record of the matching axis.
    /// </summary>
    /// <param name="baselineTag">The baseline identification tag, for example 'hang' or 'ideo'.</param>
    /// <param name="isVerticalLayout">
    /// Whether to read the vertical axis, whose coordinates are X values, rather than the
    /// horizontal axis, whose coordinates are Y values.
    /// </param>
    /// <param name="coordinate">
    /// The baseline coordinate in design units, measured from the zero position on the
    /// relevant axis.
    /// </param>
    /// <returns><see langword="true"/> when the font defines the named baseline; otherwise <see langword="false"/>.</returns>
    internal abstract bool TryGetBaselineCoordinate(Tag baselineTag, bool isVerticalLayout, out short coordinate);

    /// <summary>
    /// Applies any available substitutions to the buffer of glyphs.
    /// </summary>
    /// <param name="buffer">The glyph substitution buffer.</param>
    internal abstract void ApplySubstitution(ShapingBuffer buffer);

    /// <summary>
    /// Gets the amount, in font units, the <paramref name="currentId"/> glyph should be offset if it is followed by
    /// the <paramref name="nextId"/> glyph.
    /// </summary>
    /// <param name="currentId">The current glyph id.</param>
    /// <param name="nextId">The next glyph id.</param>
    /// <param name="vector">
    /// When this method returns, contains the offset, in font units, that should be applied to the
    /// <paramref name="currentId"/> glyph, if the offset is found; otherwise the default vector value.
    /// This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the face contains and offset for the glyph combination; otherwise, <see langword="false"/>.
    /// </returns>
    internal abstract bool TryGetKerningOffset(ushort currentId, ushort nextId, out Vector2 vector);

    /// <summary>
    /// Applies any available positioning updates to the buffer of glyphs.
    /// </summary>
    /// <param name="buffer">The glyph positioning buffer.</param>
    internal abstract void UpdatePositions(ShapingBuffer buffer);

    /// <summary>
    /// Computes a GPOS/GSUB variation delta for the given packed VariationIndex.
    /// The delta is computed using the GDEF ItemVariationStore and the current
    /// variation coordinates from the GlyphVariationProcessor.
    /// </summary>
    /// <param name="packedVariationIndex">
    /// The packed VariationIndex: (outerIndex &lt;&lt; 16) | innerIndex.
    /// A value of 0 returns 0.
    /// </param>
    /// <returns>The delta value in design units, or 0 if no variation data is available.</returns>
    internal abstract float GetGDefVariationDelta(uint packedVariationIndex);

    /// <summary>
    /// Gets the normalized variation coordinates for this font instance.
    /// Returns an empty span for non-variable fonts or fonts at default coordinates.
    /// </summary>
    /// <returns>The normalized coordinates, or an empty span.</returns>
    internal abstract ReadOnlySpan<float> GetNormalizedCoordinates();

    /// <summary>
    /// Checks whether two instances use the same face and variation settings.
    /// </summary>
    /// <param name="other">The metrics selected for the other run.</param>
    /// <returns>Whether both instances use the same variation of the same face.</returns>
    internal bool HasSameVariation(FontMetrics other)
    {
        // Different faces can have identical coordinates at their default weights.
        // Compare the axes only after confirming that both use the same source.
        return ReferenceEquals(this, other)
            || (ReferenceEquals(this.Source, other.Source)
                && this.GetNormalizedCoordinates().SequenceEqual(other.GetNormalizedCoordinates()));
    }
}
