// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace SixLabors.Fonts;

/// <summary>
/// Defines a group of type faces having a similar basic design and certain
/// variations in styles.
/// </summary>
public struct FontFamily : IEquatable<FontFamily>
{
    private readonly IReadOnlyFontMetricsCollection collection;

    /// <summary>
    /// Initializes a new instance of the <see cref="FontFamily"/> struct.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="collection">The collection.</param>
    /// <param name="culture">The culture the family was extracted against</param>
    internal FontFamily(string name, IReadOnlyFontMetricsCollection collection, CultureInfo culture)
    {
        Guard.NotNull(collection, nameof(collection));

        this.collection = collection;
        this.Name = name;
        this.Culture = culture;
    }

    /// <summary>
    /// Gets the name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the culture this instance was extracted against.
    /// </summary>
    public CultureInfo Culture { get; }

    /// <summary>
    /// Compares two <see cref="FontFamily"/> objects for equality.
    /// </summary>
    /// <param name="left">The <see cref="FontFamily"/> on the left side of the operand.</param>
    /// <param name="right">The <see cref="FontFamily"/> on the right side of the operand.</param>
    /// <returns>
    /// <see langword="true"/> if the current left is equal to the <paramref name="right"/>
    /// parameter; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator ==(FontFamily left, FontFamily right)
        => left.Equals(right);

    /// <summary>
    /// Compares two <see cref="FontFamily"/> objects for inequality.
    /// </summary>
    /// <param name="left">The <see cref="FontFamily"/> on the left side of the operand.</param>
    /// <param name="right">The <see cref="FontFamily"/> on the right side of the operand.</param>
    /// <returns>
    /// <see langword="true"/> if the current left is unequal to the <paramref name="right"/>
    /// parameter; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator !=(FontFamily left, FontFamily right)
        => !(left == right);

    /// <summary>
    /// Create a new instance of the <see cref="Font" /> for the named font family with regular styling.
    /// </summary>
    /// <param name="size">The size of the font in PT units.</param>
    /// <returns>The new <see cref="Font" />.</returns>
    public readonly Font CreateFont(float size)
    {
        if (this == default)
        {
            FontsThrowHelper.ThrowDefaultInstance();
        }

        return new Font(this, size);
    }

    /// <summary>
    /// Create a new instance of the <see cref="Font" /> for the named font family.
    /// </summary>
    /// <param name="size">The size of the font in PT units.</param>
    /// <param name="style">The font style.</param>
    /// <returns>The new <see cref="Font" />.</returns>
    public readonly Font CreateFont(float size, FontStyle style)
    {
        if (this == default)
        {
            FontsThrowHelper.ThrowDefaultInstance();
        }

        return new Font(this, size, style);
    }

    /// <summary>
    /// Create a new instance of the <see cref="Font" /> for the named font family with regular styling
    /// and the specified variation axis settings.
    /// </summary>
    /// <param name="size">The size of the font in PT units.</param>
    /// <param name="variations">The variation axis settings to apply.</param>
    /// <returns>The new <see cref="Font" />.</returns>
    public readonly Font CreateFont(float size, params FontVariation[] variations)
    {
        if (this == default)
        {
            FontsThrowHelper.ThrowDefaultInstance();
        }

        Font baseFont = new(this, size);
        return variations.Length > 0 ? new Font(baseFont, variations) : baseFont;
    }

    /// <summary>
    /// Create a new instance of the <see cref="Font" /> for the named font family with the specified
    /// style and variation axis settings.
    /// </summary>
    /// <param name="size">The size of the font in PT units.</param>
    /// <param name="style">The font style.</param>
    /// <param name="variations">The variation axis settings to apply.</param>
    /// <returns>The new <see cref="Font" />.</returns>
    public readonly Font CreateFont(float size, FontStyle style, params FontVariation[] variations)
    {
        if (this == default)
        {
            FontsThrowHelper.ThrowDefaultInstance();
        }

        Font baseFont = new(this, size, style);
        return variations.Length > 0 ? new Font(baseFont, variations) : baseFont;
    }

    /// <summary>
    /// Gets the collection of <see cref="FontStyle" /> that are currently available.
    /// </summary>
    /// <returns>A read-only memory region containing the available font styles.</returns>
    public readonly ReadOnlyMemory<FontStyle> GetAvailableStyles()
    {
        if (this == default)
        {
            FontsThrowHelper.ThrowDefaultInstance();
        }

        return this.collection.GetAllStyles(this.Name, this.Culture);
    }

    /// <summary>
    /// Gets the collection of filesystem paths to the font family sources.
    /// </summary>
    /// <param name="paths">
    /// When this method returns, contains the filesystem paths to the font family sources,
    /// if the path exists; otherwise, an empty memory region.
    /// This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// <see langword="true" /> if the <see cref="FontFamily" /> was created via filesystem paths; otherwise, <see langword="false" />.
    /// </returns>
    public bool TryGetPaths(out ReadOnlyMemory<string> paths)
    {
        if (this == default)
        {
            FontsThrowHelper.ThrowDefaultInstance();
        }

        ReadOnlySpan<FontStyle> styles = this.GetAvailableStyles().Span;
        string[]? filePaths = null;
        int pathCount = 0;

        foreach (FontStyle style in styles)
        {
            if (this.collection.TryGetMetrics(this.Name, this.Culture, style, out FontMetrics? metrics)
                && metrics is FileFontMetrics fileMetrics)
            {
                filePaths ??= new string[styles.Length];
                filePaths[pathCount++] = fileMetrics.Path;
            }
        }

        paths = pathCount > 0
            ? new ReadOnlyMemory<string>(filePaths!, 0, pathCount)
            : ReadOnlyMemory<string>.Empty;

        return !paths.IsEmpty;
    }

    /// <summary>
    /// Gets the specified font metrics matching the given font style.
    /// </summary>
    /// <param name="style">The font style to use when searching for a match.</param>
    /// <param name="metrics">
    /// When this method returns, contains the metrics associated with the specified name,
    /// if the name is found; otherwise, the default value for the type of the metrics parameter.
    /// This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the <see cref="FontFamily"/> contains font metrics
    /// with the specified name; otherwise, <see langword="false"/>.
    /// </returns>
    public readonly bool TryGetMetrics(FontStyle style, [NotNullWhen(true)] out FontMetrics? metrics)
    {
        if (this == default)
        {
            FontsThrowHelper.ThrowDefaultInstance();
        }

        return this.collection.TryGetMetrics(this.Name, this.Culture, style, out metrics);
    }

    /// <summary>
    /// Attempts to get font metrics matching the specified style and numeric weight.
    /// </summary>
    /// <param name="style">The requested font style.</param>
    /// <param name="weight">The requested font weight.</param>
    /// <param name="metrics">The matching font metrics, if found.</param>
    /// <returns><see langword="true"/> when the family contains a matching face; otherwise, <see langword="false"/>.</returns>
    public readonly bool TryGetMetrics(
        FontStyle style,
        FontWeight weight,
        [NotNullWhen(true)] out FontMetrics? metrics)
    {
        if (this == default)
        {
            FontsThrowHelper.ThrowDefaultInstance();
        }

        return this.collection.TryGetMetrics(this.Name, this.Culture, style, weight, out metrics);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
        => obj is FontFamily family && this.Equals(family);

    /// <inheritdoc/>
    public readonly bool Equals(FontFamily other)
    {
        if (!EqualityComparer<CultureInfo>.Default.Equals(this.Culture, other.Culture)
            || !EqualityComparer<IReadOnlyFontMetricsCollection>.Default.Equals(this.collection, other.collection))
        {
            return false;
        }

        // Use the same comparison as GetHashCode. Reuse the culture's comparison
        // rules so a change of text run does not allocate a string comparer.
        return this.Culture is not null
            ? this.Culture.CompareInfo.Compare(this.Name, other.Name, CompareOptions.IgnoreCase) == 0
            : StringComparer.OrdinalIgnoreCase.Equals(this.Name, other.Name);
    }

    /// <inheritdoc/>
    public override readonly int GetHashCode()
    {
        // Family equality ignores case. Use the same comparison for the hash.
        int nameHash = 0;
        if (this.Name is not null)
        {
            nameHash = this.Culture is not null
                ? this.Culture.CompareInfo.GetHashCode(this.Name, CompareOptions.IgnoreCase)
                : StringComparer.OrdinalIgnoreCase.GetHashCode(this.Name);
        }

        return HashCode.Combine(this.collection, this.Culture, nameHash);
    }

    /// <inheritdoc/>
    public override readonly string ToString() => this.Name;
}
