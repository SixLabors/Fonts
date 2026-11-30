// Copyright (c) Six Labors.
// Licensed under the Six Labors Split License.

using System.Diagnostics;
using SixLabors.Fonts.Unicode;
using Xunit.Abstractions;

namespace SixLabors.Fonts.Tests.Unicode;

/// <summary>
/// Checks the cost of resolving bidi classes as the paragraph length grows.
/// </summary>
[Collection(nameof(BidiAlgorithmComplexityTests))]
public class BidiAlgorithmComplexityTests
{
    private const int ShortRecordCount = 128;
    private const int LongRecordCount = 2048;
        private const int Iterations = 24;
    private readonly ITestOutputHelper output;

    /// <summary>
    /// Initializes a new instance of the <see cref="BidiAlgorithmComplexityTests"/> class.
    /// </summary>
    /// <param name="output">The output used to record observed growth.</param>
    public BidiAlgorithmComplexityTests(ITestOutputHelper output) => this.output = output;

    /// <summary>
    /// Checks that resolving European number classes does not rescan the prefix for each number.
    /// </summary>
    [Fact]
    public void ResolveNumberClasses_ScalesWithParagraphLength()
    {
        // Use bidi classes directly to measure level resolution independently of classification and shaping.
        BidiCharacterType[] classes = new BidiCharacterType[1 + (LongRecordCount * 2)];
        classes[0] = BidiCharacterType.ArabicLetter;
        for (int i = 1; i < classes.Length; i += 2)
        {
            classes[i] = BidiCharacterType.EuropeanNumber;
            classes[i + 1] = BidiCharacterType.CommonSeparator;
        }

        AssertLinearGrowth(classes, 1 + (ShortRecordCount * 2), false);
    }

    /// <summary>
    /// Checks that joining level runs stays proportional to the number of runs.
    /// </summary>
    [Fact]
    public void ResolveIsolatedRuns_ScalesWithParagraphLength()
    {
        // Each record ends a complete isolate, so both sample sizes have the same run structure.
        const int isolateLength = 3;
        const int isolateCount = 2048;
        BidiCharacterType[] classes = new BidiCharacterType[isolateCount * isolateLength];
        for (int i = 0; i < classes.Length; i += isolateLength)
        {
            classes[i] = BidiCharacterType.LeftToRightIsolate;
            classes[i + 1] = BidiCharacterType.RightToLeft;
            classes[i + 2] = BidiCharacterType.PopDirectionalIsolate;
        }

        AssertLinearGrowth(classes, ShortRecordCount * isolateLength, true);
    }

    /// <summary>
    /// Compares warmed batches of the same input at two lengths.
    /// </summary>
    /// <param name="classes">The bidi classes in the longer sample.</param>
    /// <param name="shortLength">The prefix length of the shorter sample.</param>
    /// <param name="hasIsolates">Whether the sample contains isolates.</param>
    private void AssertLinearGrowth(BidiCharacterType[] classes, int shortLength, bool hasIsolates)
    {
        ReadOnlyArraySlice<BidiCharacterType> shorter = new(classes, 0, shortLength);
        ReadOnlyArraySlice<BidiCharacterType> longer = classes;
        BidiAlgorithm algorithm = new();

        double inputRatio = (double)longer.Length / shorter.Length;

        // Linear work should take similar time in both batches when the total number of
        // classes is comparable. Time per resolution is computed after the batches finish.
        int shortIterations = Iterations * (int)Math.Ceiling(inputRatio);
        int longIterations = Iterations;

        // Warm both sizes and grow the shared scratch buffers before measuring either size.
        _ = MeasureBatch(algorithm, longer, hasIsolates, longIterations);
        _ = MeasureBatch(algorithm, shorter, hasIsolates, shortIterations);
        _ = MeasureBatch(algorithm, longer, hasIsolates, longIterations);

        long shortTicks = long.MaxValue;
        long longTicks = long.MaxValue;
        for (int i = 0; i < 5; i++)
        {
            // Alternate sizes and take the fastest batches to reduce scheduling noise.
            shortTicks = Math.Min(shortTicks, MeasureBatch(algorithm, shorter, hasIsolates, shortIterations));
            longTicks = Math.Min(longTicks, MeasureBatch(algorithm, longer, hasIsolates, longIterations));
        }

        // Linear work follows the input ratio. A factor of 1.5 leaves room for cache and JIT effects
        // while staying well below the square of this input ratio.
        double maximumRatio = inputRatio * 1.5;
        double timeRatio = ((double)longTicks / longIterations) / ((double)shortTicks / shortIterations);
        string result = $"Bidi cost grew {timeRatio:F2}x for {inputRatio:F2}x input. Expected less than {maximumRatio:F2}x.";
        this.output.WriteLine(result);
        Assert.True(timeRatio < maximumRatio, result);
    }

    /// <summary>
    /// Measures one batch of level resolution in stopwatch ticks.
    /// </summary>
    /// <param name="algorithm">The bidi algorithm with reusable working buffers.</param>
    /// <param name="classes">The paragraph's bidi classes.</param>
    /// <param name="hasIsolates">Whether the sample contains isolates.</param>
    /// <param name="iterations">The number of resolutions in the batch.</param>
    /// <returns>The elapsed stopwatch ticks.</returns>
    private static long MeasureBatch(BidiAlgorithm algorithm, ReadOnlyArraySlice<BidiCharacterType> classes, bool hasIsolates, int iterations)
    {
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < iterations; i++)
        {
            algorithm.Process(classes, ArraySlice<BidiPairedBracketType>.Empty, ArraySlice<int>.Empty, paragraphEmbeddingLevel: 0, hasBrackets: false, hasEmbeddings: false, hasIsolates, outLevels: null);
        }

        return Stopwatch.GetTimestamp() - start;
    }

    /// <summary>
    /// Runs timing tests apart from the other test collections.
    /// </summary>
    [CollectionDefinition(nameof(BidiAlgorithmComplexityTests), DisableParallelization = true)]
    public class NonParallelCollection
    {
    }
}
