// Copyright (c) Lookup Foundation and Contributors
//
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
//
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using BenchmarkDotNet.Attributes;
using LookupEngine.Abstractions;

namespace LookupEngine.Benchmarks.Benchmarks;

// ```
//
// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 5.16GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   Job-UAZPYW : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// IterationCount=8  LaunchCount=2  WarmupCount=6
//
// ```
//
// | Method          | Items  |         Mean |        Error |       StdDev | Ratio | RatioSD |      Gen0 |      Gen1 |     Gen2 |   Allocated | Alloc Ratio |
// |-----------------|--------|-------------:|-------------:|-------------:|------:|--------:|----------:|----------:|---------:|------------:|------------:|
// | WholeCollection | 100    |     18.17 μs |     1.164 μs |     1.089 μs |  1.00 |    0.08 |    1.2817 |    0.1526 |        - |    63.99 KB |        1.00 |
// | FirstItems      | 100    |     10.10 μs |     0.100 μs |     0.093 μs |  0.56 |    0.03 |    0.7629 |    0.0458 |        - |    37.96 KB |        0.59 |
// |                 |        |              |              |              |       |         |           |           |          |             |             |
// | WholeCollection | 100000 | 50,396.52 μs | 1,206.972 μs | 1,185.408 μs | 1.001 |    0.03 | 1600.0000 | 1500.0000 | 500.0000 | 55884.59 KB |       1.000 |
// | FirstItems      | 100000 |     10.45 μs |     0.112 μs |     0.100 μs | 0.000 |    0.00 |    0.7629 |    0.0458 |        - |    38.04 KB |       0.001 |

/// <summary>
///     Compares the decomposition of a whole collection with the decomposition of its first items.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class ItemLimitBenchmark
{
    private static readonly DecomposeOptions DefaultOptions = new();
    private static readonly DecomposeOptions LimitedOptions = new() { MaxItems = 50 };
    private List<int> _numbers = null!;

    [Params(100, 100_000)] public int Items { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _numbers = Enumerable.Range(0, Items).ToList();
    }

    [Benchmark(Baseline = true)]
    public DecomposedObject WholeCollection()
    {
        return LookupComposer.Decompose(_numbers, DefaultOptions);
    }

    [Benchmark]
    public DecomposedObject FirstItems()
    {
        return LookupComposer.Decompose(_numbers, LimitedOptions);
    }
}
