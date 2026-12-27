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
using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Benchmarks.Benchmarks;

/// <summary>
///     Measures the first lookup of a type in a <see cref="DescriptorMap" /> of 120 sample types.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class DescriptorFirstLookupBenchmark
{
    private const int MapCount = 2_000;

    private readonly DescriptorMap[] _maps = new DescriptorMap[MapCount];
    private Type? _type;
    private object _value = null!;

    [ParamsAllValues] public DescriptorLookup Lookup { get; set; }

    [IterationSetup(Target = nameof(FirstLookup))]
    public void Setup()
    {
        _type = Lookup == DescriptorLookup.HierarchyLevel ? typeof(SampleBase) : null;
        _value = DescriptorLookups.CreateValue(Lookup, types: 120);

        // Each lookup needs a set with an empty cache.
        var map = DescriptorLookupSamples.CreateLargeMap();
        for (var i = 0; i < _maps.Length; i++)
        {
            _maps[i] = DescriptorMap.Combine(map);
        }
    }

    [Benchmark(OperationsPerInvoke = MapCount)]
    public Descriptor? FirstLookup()
    {
        Descriptor? descriptor = null;
        foreach (var map in _maps)
        {
            descriptor = map.GetDescriptor(_value, _type);
        }

        return descriptor;
    }
}
