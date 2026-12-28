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
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// ```
//
// | Method          | Items  |          Mean |       Error |      StdDev | Ratio | RatioSD |      Gen0 |      Gen1 |     Gen2 |   Allocated | Alloc Ratio |
// |-----------------|--------|--------------:|------------:|------------:|------:|--------:|----------:|----------:|---------:|------------:|------------:|
// | WholeCollection | 100    |      6.287 μs |   0.0285 μs |   0.0253 μs |  1.00 |    0.01 |    0.6409 |    0.0687 |        - |    31.74 KB |        1.00 |
// | FirstItems      | 100    |      3.608 μs |   0.0169 μs |   0.0158 μs |  0.57 |    0.00 |    0.3548 |    0.0229 |        - |    17.46 KB |        0.55 |
// |                 |        |               |             |             |       |         |           |           |          |             |             |
// | WholeCollection | 100000 | 14,253.709 μs | 183.7868 μs | 171.9143 μs | 1.000 |    0.02 | 1093.7500 | 1078.1250 | 484.3750 | 32438.48 KB |       1.000 |
// | FirstItems      | 100000 |      3.658 μs |   0.0139 μs |   0.0130 μs | 0.000 |    0.00 |    0.3548 |    0.0229 |        - |    17.53 KB |       0.001 |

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
