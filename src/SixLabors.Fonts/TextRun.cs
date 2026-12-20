// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Globalization;
using System.Runtime.CompilerServices;
using SixLabors.Fonts.Tables.AdvancedTypographic;
using SixLabors.Fonts.Unicode;

namespace SixLabors.Fonts;

/// <summary>
/// Represents a run of text spanning a series of graphemes within a string.
/// </summary>
public class TextRun
{
    private Font? resolvedFont;

    /// <summary>
    /// Gets or sets the inclusive start index of the first grapheme in this <see cref="TextRun"/>.
    /// </summary>
    public int Start { get; set; }

    /// <summary>
    /// Gets or sets the exclusive end index of the last grapheme in this <see cref="TextRun"/>.
    /// </summary>
    public int End { get; set; }

    /// <summary>
    /// Gets or sets the font for this run.
    /// </summary>
    public Font? Font { get; set; }

    /// <summary>
    /// Gets or sets the font weight for this run, or <see langword="null"/> to use the weight
    /// supplied by the owning text options.
    /// </summary>
    public FontWeight? FontWeight { get; set; }

    /// <summary>
    /// Gets or sets the script to use for this run, or <see langword="null"/> to
    /// use the script selection supplied by the owning text options.
    /// </summary>
    public ScriptClass? Script { get; set; }

    /// <summary>
    /// Gets or sets the culture used to select language-specific shaping for this
    /// run, or <see langword="null"/> to use the culture supplied by the owning
    /// text options.
    /// </summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>
    /// Gets or sets the additional shaping features for this run, or
    /// <see langword="null"/> to use those supplied by the owning text options.
    /// A non-null empty collection applies no additional features to the run.
    /// </summary>
    public IReadOnlyList<Tag>? FeatureTags { get; set; }

    /// <summary>
    /// Gets or sets the color font support options for this run, or <see langword="null"/>
    /// to use those supplied by the owning text options.
    /// </summary>
    public ColorFontSupport? ColorFontSupport { get; set; }

    /// <summary>
    /// Gets or sets the color palette selection used to resolve COLR glyph colors for this run,
    /// or <see langword="null"/> to use the palette supplied by the owning text options.
    /// </summary>
    public FontPalette? FontPalette { get; set; }

    /// <summary>
    /// Gets or sets the text attributes applied to this run.
    /// </summary>
    public TextAttributes TextAttributes { get; set; }

    /// <summary>
    /// Gets or sets the text decorations applied to this run.
    /// </summary>
    public TextDecorations TextDecorations { get; set; }

    /// <summary>
    /// Gets or sets the inline placeholder represented by this run.
    /// </summary>
    /// <remarks>
    /// Placeholder runs are inserted at <see cref="Start"/> and must have <see cref="End"/> equal to <see cref="Start"/>.
    /// </remarks>
    public TextPlaceholder? Placeholder { get; set; }

    /// <summary>
    /// Gets the font used to shape and render this run.
    /// </summary>
    internal Font ResolvedFont => this.resolvedFont ?? this.Font!;

    /// <summary>
    /// Gets the effective requested weight for this run.
    /// </summary>
    internal FontWeight? ResolvedFontWeight { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the requested weight was applied through a variable axis.
    /// </summary>
    internal bool UsesVariableWeight { get; private set; }

    /// <summary>
    /// Gets the geometry overrides to apply to the specified decoration, or <see langword="null"/>
    /// to use the values derived from the font's metrics.
    /// </summary>
    /// <remarks>
    /// The base implementation returns <see langword="null"/> for every decoration. Derived runs can
    /// override this to supply values sourced from styling that the font metrics do not describe, such
    /// as an explicit stroke width.
    /// </remarks>
    /// <param name="decoration">The decoration to retrieve overrides for.</param>
    /// <returns>The <see cref="TextDecorationOptions"/> for the decoration, or <see langword="null"/>.</returns>
    public virtual TextDecorationOptions? GetDecorationOptions(TextDecorations decoration) => null;

    /// <summary>
    /// Returns the slice of the given text representing this <see cref="TextRun"/>.
    /// </summary>
    /// <param name="text">The text to slice.</param>
    /// <returns>The <see cref="ReadOnlySpan{Char}"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<char> Slice(ReadOnlySpan<char> text)
    {
        this.ValidateRange();

        // Convert grapheme indices into char indices so we can slice
        int chars = 0;
        int count = 0;
        int start = 0;
        int length = 0;
        SpanGraphemeEnumerator graphemeEnumerator = new(text);
        while (graphemeEnumerator.MoveNext())
        {
            if (count == this.Start)
            {
                start = chars;
            }

            SpanCodePointEnumerator codePointEnumerator = new(graphemeEnumerator.Current.Span);
            while (codePointEnumerator.MoveNext())
            {
                chars += codePointEnumerator.Current.Utf16SequenceLength;
                length = chars - start;
            }

            if (++count == this.End)
            {
                break;
            }
        }

        return text.Slice(start, length);
    }

    /// <inheritdoc/>
    public override string ToString()
        => $"[TextRun: Start={this.Start}, End={this.End}, TextAttributes={this.TextAttributes}]";

    /// <summary>
    /// Resolves the weight used by this run without changing its declared font or weight.
    /// </summary>
    /// <param name="defaultWeight">The weight supplied by the owning text options.</param>
    internal void ResolveFontWeight(FontWeight? defaultWeight)
    {
        Font font = this.Font!;
        this.ResolvedFontWeight = this.FontWeight ?? defaultWeight;
        if (!this.ResolvedFontWeight.HasValue && (font.RequestedStyle & FontStyle.Bold) == FontStyle.Bold)
        {
            this.ResolvedFontWeight = Fonts.FontWeight.Bold;
        }

        bool applied = false;
        this.resolvedFont = this.ResolvedFontWeight.HasValue
            ? font.WithWeight(this.ResolvedFontWeight.Value, out applied)
            : font;

        this.UsesVariableWeight = this.ResolvedFontWeight.HasValue && applied;
    }

    /// <summary>
    /// Checks the grapheme range of a run that consumes source text.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void ValidateRange()
    {
        int start = this.Start;
        int end = this.End;
        if (start < 0 || end < 0)
        {
            throw new ArgumentOutOfRangeException($"Start '{start}' and End '{end}' must be greater or equal to zero.");
        }

        if (end <= start)
        {
            throw new ArgumentOutOfRangeException($"End '{end}' must be greater than Start '{start}'.");
        }
    }
}
