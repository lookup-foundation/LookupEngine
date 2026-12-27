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
// AMD Ryzen 9 9950X3D 5.30GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 10.0.115
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   Job-CNUJVU : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// InvocationCount=1  UnrollFactor=1
//
// ```
//
// | Method          | Lookup             |          Mean |         Error |       StdDev |        Median | Allocated |
// |-----------------|--------------------|--------------:|--------------:|-------------:|--------------:|----------:|
// | **FirstLookup** | **FirstType**      |  **89.34 ns** |  **3.628 ns** | **10.11 ns** |  **88.16 ns** | **128 B** |
// | **FirstLookup** | **LastType**       | **114.46 ns** |  **8.311 ns** | **24.11 ns** | **108.55 ns** | **128 B** |
// | **FirstLookup** | **DerivedType**    | **212.04 ns** |  **6.410 ns** | **18.08 ns** | **213.13 ns** | **192 B** |
// | **FirstLookup** | **Collection**     | **186.60 ns** | **15.976 ns** | **45.32 ns** | **170.58 ns** | **256 B** |
// | **FirstLookup** | **Miss**           | **189.28 ns** |  **8.111 ns** | **23.40 ns** | **187.13 ns** | **192 B** |
// | **FirstLookup** | **HierarchyLevel** | **100.56 ns** |  **5.396 ns** | **14.59 ns** |  **95.70 ns** | **192 B** |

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
