// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using SixLabors.Fonts.Unicode;

namespace SixLabors.Fonts.Tables.AdvancedTypographic.Shapers;

/// <summary>
/// This is a shaper for the Hangul script, used by the Korean language.
/// It composes and decomposes syllables as the HarfBuzz Hangul shaper does. The
/// arithmetic is that of the Unicode Standard, section 3.12, Conjoining Jamo Behavior.
/// </summary>
internal sealed class HangulShaper : DefaultShaper
{
    /// <summary>
    /// The 'ljmo' (leading Jamo forms) feature tag.
    /// </summary>
    private static readonly Tag LjmoTag = Tag.Parse("ljmo");

    /// <summary>
    /// The 'vjmo' (vowel Jamo forms) feature tag.
    /// </summary>
    private static readonly Tag VjmoTag = Tag.Parse("vjmo");

    /// <summary>
    /// The 'tjmo' (trailing Jamo forms) feature tag.
    /// </summary>
    private static readonly Tag TjmoTag = Tag.Parse("tjmo");

    /// <summary>
    /// The base code point for precomposed Hangul syllables (U+AC00).
    /// </summary>
    private const int HangulBase = 0xac00;

    /// <summary>
    /// The base code point for leading consonant Jamo (U+1100).
    /// </summary>
    private const int LBase = 0x1100; // lead

    /// <summary>
    /// The base code point for vowel Jamo (U+1161).
    /// </summary>
    private const int VBase = 0x1161; // vowel

    /// <summary>
    /// The base code point for trailing consonant Jamo (U+11A7).
    /// </summary>
    private const int TBase = 0x11a7; // trail

    /// <summary>
    /// The number of leading consonant Jamo.
    /// </summary>
    private const int LCount = 19;

    /// <summary>
    /// The number of vowel Jamo.
    /// </summary>
    private const int VCount = 21;

    /// <summary>
    /// The number of trailing consonant Jamo (including no-trail).
    /// </summary>
    private const int TCount = 28;

    /// <summary>
    /// The number of precomposed syllables that have one leading consonant.
    /// </summary>
    private const int NCount = VCount * TCount;

    /// <summary>
    /// The number of precomposed Hangul syllables.
    /// </summary>
    private const int SCount = LCount * NCount;

    /// <summary>
    /// The dotted circle code point (U+25CC) used as a placeholder base.
    /// </summary>
    private const int DottedCircle = 0x25cc;

    /// <summary>
    /// The font metrics used for glyph lookups during composition/decomposition.
    /// </summary>
    private readonly FontMetrics fontMetrics;

    /// <summary>
    /// Initializes a new instance of the <see cref="HangulShaper"/> class.
    /// </summary>
    /// <param name="script">The script classification.</param>
    /// <param name="textOptions">The text options.</param>
    /// <param name="fontMetrics">The font metrics for glyph lookups.</param>
    public HangulShaper(ScriptClass script, TextOptions textOptions, FontMetrics fontMetrics)
        : base(script, MarkZeroingMode.None, textOptions)
    {
        this.fontMetrics = fontMetrics;

        // The text is left exactly as it was written. This shaper composes and
        // decomposes syllables itself, by the rules the script's own features
        // describe, and a font of this script is not built to mix ready-made
        // syllables with the letters they are built from. Taking the text apart
        // beforehand would hand it text of both kinds at once.
        this.NormalizationMode = NormalizationMode.None;
    }

    /// <inheritdoc/>
    protected override void PlanFeatures(ShapingBuffer buffer, int index, int count)
    {
        this.AddFeature(buffer, index, count, LjmoTag, false);
        this.AddFeature(buffer, index, count, VjmoTag, false);
        this.AddFeature(buffer, index, count, TjmoTag, false);
    }

    /// <inheritdoc/>
    protected override void PlanPostprocessingFeatures(ShapingBuffer buffer, int index, int count, bool isVertical)
    {
        base.PlanPostprocessingFeatures(buffer, index, count, isVertical);

        // Certain fonts (Noto Sans CJK, Source Han Sans, etc) apply all of the
        // jamo lookups through contextual alternates, which is not desirable.
        // The feature is demoted from global to a varying feature whose mask is
        // off by default: no glyph applies it unless a later range registration
        // enables it, and feature assignment clears it on jamo even then, so the
        // jamo lookups such fonts hide behind the feature can never fire there.
        this.AddFeature(buffer, index, count, CaltTag, false);
    }

    /// <inheritdoc/>
    protected override void AssignFeatures(ShapingBuffer buffer, int index, int count)
    {
        // The masks do not change while the span is read, so find them one time.
        uint ljmoMask = this.Features.GetMask(LjmoTag);
        uint vjmoMask = this.Features.GetMask(VjmoTag);
        uint tjmoMask = this.Features.GetMask(TjmoTag);
        uint caltMask = this.Features.GetMask(CaltTag);

        // A decomposed syllable has at most three jamo, and a tone mark with its
        // dotted circle is two glyphs.
        Span<ushort> glyphs = stackalloc ushort[3];

        // The extent of the last syllable. It is valid only while start < end.
        // A tone mark moves to the start of the syllable that ends where the
        // tone mark begins.
        int start = index;
        int end = index;
        int i = index;
        while (i < buffer.SpanEnd)
        {
            int u = buffer[i].CodePoint.Value;

            if (IsTone(u))
            {
                if (start < end && end == i)
                {
                    // The tone mark follows a syllable. A tone mark with an advance
                    // goes before the syllable. A zero-width tone mark is made to
                    // overstrike, so it stays.
                    if (!this.IsZeroWidth(buffer, i))
                    {
                        buffer.CombineInputStarts(start, i + 1);
                        buffer.MoveGlyph(i, start);
                    }

                    i++;
                }
                else if (buffer.TryGetGlyphId(new CodePoint(DottedCircle), out ushort circleId))
                {
                    // The tone mark has no syllable, so a dotted circle is its base.
                    // The circle goes before a zero-width tone mark and after a tone
                    // mark with an advance.
                    int circleIndex = this.IsZeroWidth(buffer, i) ? i : i + 1;
                    glyphs[circleIndex - i] = circleId;
                    glyphs[i + 1 - circleIndex] = buffer[i].GlyphId;
                    buffer.Replace(i, glyphs[..2], KnownFeatureTags.GlyphCompositionDecomposition);

                    // The circle is a base, so it takes its own code point and not that
                    // of the tone mark it came from.
                    buffer[circleIndex].CodePoint = new CodePoint(DottedCircle);
                    i += 2;
                }
                else
                {
                    i++;
                }

                start = end = i;
                continue;
            }

            start = i;

            // The number of records from start that are the jamo of one syllable
            // which has no precomposed glyph.
            int jamoCount = 0;

            if (IsL(u) && i + 1 < buffer.SpanEnd)
            {
                int v = buffer[i + 1].CodePoint.Value;
                if (IsV(v))
                {
                    // <L,V> or <L,V,T>.
                    int t = 0;
                    if (i + 2 < buffer.SpanEnd)
                    {
                        t = buffer[i + 2].CodePoint.Value;
                        if (!IsT(t))
                        {
                            t = 0;
                        }
                    }

                    jamoCount = t == 0 ? 2 : 3;

                    // Only the modern jamo compose. A syllable with a trailing
                    // consonant composes as a whole or not at all.
                    if (IsCombiningL(u) && IsCombiningV(v) && (t == 0 || IsCombiningT(t)))
                    {
                        int tIndex = t == 0 ? 0 : t - TBase;
                        CodePoint s = new(HangulBase + ((u - LBase) * NCount) + ((v - VBase) * TCount) + tIndex);
                        if (buffer.TryGetGlyphId(s, out ushort id))
                        {
                            buffer.Replace(i, jamoCount - 1, id, KnownFeatureTags.GlyphCompositionDecomposition);
                            buffer[i].CodePoint = s;
                            i++;
                            end = i;
                            continue;
                        }
                    }
                }
            }
            else if (IsCombinedS(u))
            {
                // <LV>, <LVT> or <LV,T>.
                bool hasGlyph = buffer[i].GlyphId != 0;
                int sIndex = u - HangulBase;
                int lIndex = sIndex / NCount;
                int vIndex = (sIndex % NCount) / TCount;
                int tIndex = sIndex % TCount;
                int next = tIndex == 0 && i + 1 < buffer.SpanEnd ? buffer[i + 1].CodePoint.Value : 0;

                if (IsCombiningT(next))
                {
                    // <LV,T> composes when the font has the <LVT> glyph.
                    CodePoint s = new(u + next - TBase);
                    if (buffer.TryGetGlyphId(s, out ushort id))
                    {
                        buffer.Replace(i, 1, id, KnownFeatureTags.GlyphCompositionDecomposition);
                        buffer[i].CodePoint = s;
                        i++;
                        end = i;
                        continue;
                    }
                }

                // Decompose a syllable that the font cannot draw, and an <LV> whose
                // trailing consonant did not compose with it. The font must have
                // every jamo of the syllable.
                if (!hasGlyph || IsT(next))
                {
                    CodePoint l = new(LBase + lIndex);
                    CodePoint v = new(VBase + vIndex);
                    CodePoint t = new(TBase + tIndex);
                    if (buffer.TryGetGlyphId(l, out glyphs[0])
                        && buffer.TryGetGlyphId(v, out glyphs[1])
                        && (tIndex == 0 || buffer.TryGetGlyphId(t, out glyphs[2])))
                    {
                        jamoCount = tIndex == 0 ? 2 : 3;
                        buffer.Replace(i, glyphs[..jamoCount], KnownFeatureTags.GlyphCompositionDecomposition);
                        buffer[i].CodePoint = l;
                        buffer[i + 1].CodePoint = v;
                        if (tIndex != 0)
                        {
                            buffer[i + 2].CodePoint = t;
                        }

                        if (hasGlyph && tIndex == 0)
                        {
                            // The <LV> came apart because of the trailing consonant
                            // after it, so that consonant is part of the syllable.
                            jamoCount++;
                        }
                    }
                }

                if (jamoCount == 0 && hasGlyph)
                {
                    end = start + 1;
                }
            }
            else if (u == DottedCircle)
            {
                // A dotted circle in the text is already the base of a tone mark.
                end = start + 1;
            }

            if (jamoCount != 0)
            {
                // The jamo form one syllable. Each takes the feature of its position.
                // Contextual alternates stay off for jamo, because some fonts put
                // their jamo lookups in that feature.
                end = start + jamoCount;
                buffer.CombineInputStarts(start, end);
                buffer.EnableShapingFeature(start, ljmoMask);
                buffer.EnableShapingFeature(start + 1, vjmoMask);
                if (jamoCount == 3)
                {
                    buffer.EnableShapingFeature(start + 2, tjmoMask);
                }

                for (int j = start; j < end; j++)
                {
                    buffer.DisableShapingFeature(j, caltMask);
                }

                i = end;
                continue;
            }

            if (IsL(u) || IsV(u) || IsT(u))
            {
                // A jamo outside a syllable also keeps contextual alternates off.
                buffer.DisableShapingFeature(i, caltMask);
            }

            i++;
        }
    }

    /// <summary>
    /// Determines whether the font has a glyph with no advance for the code point
    /// of the record.
    /// </summary>
    /// <param name="buffer">The glyph shaping buffer.</param>
    /// <param name="index">The index of the record.</param>
    /// <returns><see langword="true"/> if the font has the glyph and its advance width is zero.</returns>
    private bool IsZeroWidth(ShapingBuffer buffer, int index)
    {
        ref GlyphShapingData data = ref buffer[index];
        TextRun textRun = buffer.TextRuns[data.TextRunIndex];
        ColorFontSupport colorFontSupport = textRun.ColorFontSupport ?? buffer.TextOptions.ColorFontSupport;
        FontPalette? fontPalette = textRun.FontPalette ?? buffer.TextOptions.FontPalette;

        return this.fontMetrics.TryGetGlyphMetrics(
            data.CodePoint,
            textRun.TextAttributes,
            textRun.TextDecorations,
            buffer.TextOptions.LayoutMode,
            colorFontSupport,
            fontPalette,
            out FontGlyphMetrics? metrics)
            && metrics.AdvanceWidth == 0;
    }

    /// <summary>
    /// Determines whether the code point is a leading consonant Jamo.
    /// </summary>
    /// <param name="value">The code point value to test.</param>
    /// <returns><see langword="true"/> if the code point is in U+1100..U+115F or U+A960..U+A97C.</returns>
    private static bool IsL(int value)
        => UnicodeUtility.IsInRangeInclusive((uint)value, 0x1100, 0x115F) || UnicodeUtility.IsInRangeInclusive((uint)value, 0xA960, 0xA97C);

    /// <summary>
    /// Determines whether the code point is a vowel Jamo.
    /// </summary>
    /// <param name="value">The code point value to test.</param>
    /// <returns><see langword="true"/> if the code point is in U+1160..U+11A7 or U+D7B0..U+D7C6.</returns>
    private static bool IsV(int value)
        => UnicodeUtility.IsInRangeInclusive((uint)value, 0x1160, 0x11A7) || UnicodeUtility.IsInRangeInclusive((uint)value, 0xD7B0, 0xD7C6);

    /// <summary>
    /// Determines whether the code point is a trailing consonant Jamo.
    /// </summary>
    /// <param name="value">The code point value to test.</param>
    /// <returns><see langword="true"/> if the code point is in U+11A8..U+11FF or U+D7CB..U+D7FB.</returns>
    private static bool IsT(int value)
        => UnicodeUtility.IsInRangeInclusive((uint)value, 0x11A8, 0x11FF) || UnicodeUtility.IsInRangeInclusive((uint)value, 0xD7CB, 0xD7FB);

    /// <summary>
    /// Determines whether the code point is a leading consonant Jamo that composes.
    /// </summary>
    /// <param name="value">The code point value to test.</param>
    /// <returns><see langword="true"/> if the code point is one of the 19 modern leading consonants.</returns>
    private static bool IsCombiningL(int value) => UnicodeUtility.IsInRangeInclusive((uint)value, LBase, LBase + LCount - 1);

    /// <summary>
    /// Determines whether the code point is a vowel Jamo that composes.
    /// </summary>
    /// <param name="value">The code point value to test.</param>
    /// <returns><see langword="true"/> if the code point is one of the 21 modern vowels.</returns>
    private static bool IsCombiningV(int value) => UnicodeUtility.IsInRangeInclusive((uint)value, VBase, VBase + VCount - 1);

    /// <summary>
    /// Determines whether the code point is a trailing consonant Jamo that composes.
    /// </summary>
    /// <param name="value">The code point value to test.</param>
    /// <returns><see langword="true"/> if the code point is one of the 27 modern trailing consonants.</returns>
    private static bool IsCombiningT(int value) => UnicodeUtility.IsInRangeInclusive((uint)value, TBase + 1, TBase + TCount - 1);

    /// <summary>
    /// Determines whether the code point is a precomposed Hangul syllable.
    /// </summary>
    /// <param name="value">The code point value to test.</param>
    /// <returns><see langword="true"/> if the code point is in U+AC00..U+D7A3.</returns>
    private static bool IsCombinedS(int value) => UnicodeUtility.IsInRangeInclusive((uint)value, HangulBase, HangulBase + SCount - 1);

    /// <summary>
    /// Determines whether the code point is a Hangul tone mark.
    /// </summary>
    /// <param name="value">The code point value to test.</param>
    /// <returns><see langword="true"/> if the code point is U+302E or U+302F.</returns>
    private static bool IsTone(int value) => UnicodeUtility.IsInRangeInclusive((uint)value, 0x302E, 0x302F);
}
