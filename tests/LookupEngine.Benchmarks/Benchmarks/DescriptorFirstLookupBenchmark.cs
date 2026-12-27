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

// ```
//
// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 5.16GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   Job-CNUJVU : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// InvocationCount=1  UnrollFactor=1
//
// ```
//
// | Method      | Lookup         | Mean      | Error     | StdDev   | Allocated |
// |------------ |--------------- |----------:|----------:|---------:|----------:|
// | **FirstLookup** | **FirstType**      |  **93.29 ns** |  **5.946 ns** | **16.48 ns** |     **128 B** |
// | **FirstLookup** | **LastType**       |  **99.61 ns** |  **6.350 ns** | **17.81 ns** |     **128 B** |
// | **FirstLookup** | **DerivedType**    | **232.87 ns** | **12.146 ns** | **34.85 ns** |     **192 B** |
// | **FirstLookup** | **Collection**     | **186.51 ns** | **11.705 ns** | **32.82 ns** |     **256 B** |
// | **FirstLookup** | **Miss**           | **182.81 ns** |  **6.745 ns** | **18.58 ns** |     **192 B** |
// | **FirstLookup** | **HierarchyLevel** | **104.70 ns** |  **5.814 ns** | **16.21 ns** |     **192 B** |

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
