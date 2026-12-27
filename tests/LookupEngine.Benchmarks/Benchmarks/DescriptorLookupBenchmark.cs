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
// AMD Ryzen 9 9950X3D 5.24GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 10.0.115
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// ```
//
// | Method  | Types   | Lookup             |         Mean |         Error |        StdDev |    Ratio |  RatioSD |       Gen0 | Allocated | Alloc Ratio |
// |---------|---------|--------------------|-------------:|--------------:|--------------:|---------:|---------:|-----------:|----------:|------------:|
// | **Map** | **10**  | **FirstType**      | **7.038 ns** | **0.0438 ns** | **0.0365 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 10      | FirstType          |     5.700 ns |     0.0989 ns |     0.0877 ns |     0.81 |     0.01 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **10**  | **LastType**       | **7.076 ns** | **0.1091 ns** | **0.1299 ns** | **1.00** | **0.02** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 10      | LastType           |     6.882 ns |     0.1703 ns |     0.2600 ns |     0.97 |     0.04 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **10**  | **DerivedType**    | **7.079 ns** | **0.1350 ns** | **0.1555 ns** | **1.00** | **0.03** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 10      | DerivedType        |     6.754 ns |     0.1686 ns |     0.2071 ns |     0.95 |     0.03 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **10**  | **Collection**     | **7.349 ns** | **0.1712 ns** | **0.3298 ns** | **1.00** | **0.06** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 10      | Collection         |     5.398 ns |     0.0346 ns |     0.0324 ns |     0.74 |     0.03 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **10**  | **Miss**           | **6.338 ns** | **0.1276 ns** | **0.1365 ns** | **1.00** | **0.03** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 10      | Miss               |     6.507 ns |     0.1408 ns |     0.2352 ns |     1.03 |     0.04 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **10**  | **HierarchyLevel** | **5.316 ns** | **0.0842 ns** | **0.0746 ns** | **1.00** | **0.02** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 10      | HierarchyLevel     |     6.744 ns |     0.1493 ns |     0.1833 ns |     1.27 |     0.04 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **120** | **FirstType**      | **7.066 ns** | **0.1387 ns** | **0.1158 ns** | **1.00** | **0.02** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 120     | FirstType          |     5.567 ns |     0.1200 ns |     0.1122 ns |     0.79 |     0.02 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **120** | **LastType**       | **7.014 ns** | **0.0816 ns** | **0.0723 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 120     | LastType           |    39.682 ns |     0.1726 ns |     0.1441 ns |     5.66 |     0.06 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **120** | **DerivedType**    | **7.036 ns** | **0.0310 ns** | **0.0259 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 120     | DerivedType        |     6.482 ns |     0.0635 ns |     0.0594 ns |     0.92 |     0.01 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **120** | **Collection**     | **6.963 ns** | **0.0525 ns** | **0.0491 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 120     | Collection         |     5.293 ns |     0.0811 ns |     0.0759 ns |     0.76 |     0.01 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **120** | **Miss**           | **6.237 ns** | **0.0593 ns** | **0.0554 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 120     | Miss               |    39.273 ns |     0.1352 ns |     0.1199 ns |     6.30 |     0.06 |     0.0008 |      40 B |        1.00 |
// |         |         |                    |              |               |               |          |          |            |           |             |
// | **Map** | **120** | **HierarchyLevel** | **5.326 ns** | **0.0395 ns** | **0.0369 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
// | Switch  | 120     | HierarchyLevel     |    39.490 ns |     0.2113 ns |     0.1976 ns |     7.41 |     0.06 |     0.0008 |      40 B |        1.00 |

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
