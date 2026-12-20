// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using BenchmarkDotNet.Attributes;

namespace SixLabors.Fonts.Benchmarks;

/// <summary>
/// Measures text layout with one default run or a separate style for each word.
/// </summary>
[MemoryDiagnoser]
public class TextRunBenchmark
{
    private string text = string.Empty;
    private TextOptions options = null!;

    /// <summary>
    /// Gets or sets the font file for Arabic or variable-weight Latin text.
    /// </summary>
    [Params("Dubai-Regular.ttf", "RobotoFlex.ttf")]
    public string FontFile { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of runs in the same 32-word paragraph.
    /// </summary>
    [Params(1, 32)]
    public int RunCount { get; set; }

    /// <summary>
    /// Creates the fonts and the style ranges before measurement.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "SixLabors.Fonts.sln")))
        {
            root = root.Parent;
        }

        if (root is null)
        {
            throw new IOException("Unable to locate the repository root.");
        }

        FontFamily family = new FontCollection().Add(Path.Combine(root.FullName, "tests", "Fonts", this.FontFile));
        bool variable = this.FontFile == "RobotoFlex.ttf";
        FontVariation[] axes = variable ? [new FontVariation(KnownVariationAxes.Weight, (int)FontWeight.Bold)] : [];
        this.options = new TextOptions(family.CreateFont(32, axes));

        // Split at spaces so the word shapes stay the same on both sides of the comparison.
        // Each letter in these phrases occupies one UTF-16 code unit and one grapheme.
        string phrase = variable ? "The quick brown fox" : "مرحبا بكم في دبي";
        this.text = string.Join(" ", Enumerable.Repeat(phrase, 8));
        if (this.RunCount > 1)
        {
            TextRun[] runs = new TextRun[this.RunCount];
            int start = 0;
            for (int i = 0; i < runs.Length; i++)
            {
                int end = i == runs.Length - 1 ? this.text.Length : this.text.IndexOf(' ', start) + 1;
                runs[i] = new TextRun
                {
                    Start = start,
                    End = end,
                    Font = family.CreateFont(32, axes),
                    TextDecorations = i % 2 == 0 ? TextDecorations.None : TextDecorations.Underline
                };

                start = end;
            }

            this.options.TextRuns = runs;
        }
    }

    /// <summary>
    /// Measures the horizontal and vertical advances after shaping and layout.
    /// </summary>
    /// <returns>The advance bounds of the paragraph.</returns>
    [Benchmark]
    public FontRectangle MeasureAdvance() => TextMeasurer.MeasureAdvance(this.text, this.options);
}

/* Results 20.12.2026
BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
AMD RYZEN AI MAX+ 395 w/ Radeon 8060S 3.00GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host] : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  InvocationCount=3072  IterationCount=15
LaunchCount=1  WarmupCount=7

| Method         | FontFile          | RunCount | Mean     | Error    | StdDev   | Gen0   | Gen1   | Allocated |
|--------------- |------------------ |--------- |---------:|---------:|---------:|-------:|-------:|----------:|
| MeasureAdvance | Dubai-Regular.ttf | 1        | 49.41 us | 2.001 us | 1.872 us | 3.9063 | 0.3255 |  68.45 KB |
| MeasureAdvance | Dubai-Regular.ttf | 32       | 48.25 us | 2.380 us | 2.109 us | 3.9063 | 0.3255 |   68.3 KB |
| MeasureAdvance | RobotoFlex.ttf    | 1        | 43.43 us | 1.852 us | 1.732 us | 4.8828 | 0.6510 |  81.41 KB |
| MeasureAdvance | RobotoFlex.ttf    | 32       | 46.18 us | 1.622 us | 1.438 us | 4.8828 | 0.3255 |  81.26 KB |
*/
