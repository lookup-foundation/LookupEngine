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
///     Compares a repeated lookup in a <see cref="DescriptorMap" /> with an equivalent <c>switch</c> expression.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class DescriptorLookupBenchmark
{
    private Func<object?, Type?, Descriptor> _switch = null!;
    private DescriptorMap _map = null!;
    private Type? _type;
    private object _value = null!;

    [Params(10, 120)] public int Types { get; set; }

    [ParamsAllValues] public DescriptorLookup Lookup { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _map = Types == 10 ? DescriptorLookupSamples.CreateSmallMap() : DescriptorLookupSamples.CreateLargeMap();
        _switch = Types == 10 ? DescriptorLookupSamples.SwitchSmall : DescriptorLookupSamples.SwitchLarge;
        _type = Lookup == DescriptorLookup.HierarchyLevel ? typeof(SampleBase) : null;
        _value = DescriptorLookups.CreateValue(Lookup, Types);

        // The other types fill the cache of the set.
        foreach (var lookup in Enum.GetValues<DescriptorLookup>())
        {
            _ = _map.GetDescriptor(DescriptorLookups.CreateValue(lookup, Types));
        }
    }

    [Benchmark(Baseline = true)]
    public Descriptor? Map()
    {
        return _map.GetDescriptor(_value, _type);
    }

    [Benchmark]
    public Descriptor Switch()
    {
        return _switch.Invoke(_value, _type);
    }
}
