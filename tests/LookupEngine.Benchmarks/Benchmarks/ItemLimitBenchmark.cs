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
