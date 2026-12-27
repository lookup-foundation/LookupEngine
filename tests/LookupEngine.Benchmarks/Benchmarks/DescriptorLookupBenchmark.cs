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
// AMD Ryzen 9 9950X3D 4.30GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// ```
//
// | Method | Types | Lookup         |      Mean |     Error |    StdDev | Ratio | RatioSD |   Gen0 | Allocated | Alloc Ratio |
// |--------|-------|----------------|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
// | Map    | 10    | FirstType      |  7.807 ns | 0.0424 ns | 0.0397 ns |  1.00 |    0.01 | 0.0008 |      40 B |        1.00 |
// | Switch | 10    | FirstType      |  5.726 ns | 0.0815 ns | 0.0763 ns |  0.73 |    0.01 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 10    | LastType       |  8.136 ns | 0.0429 ns | 0.0381 ns |  1.00 |    0.01 | 0.0008 |      40 B |        1.00 |
// | Switch | 10    | LastType       |  6.728 ns | 0.1308 ns | 0.1223 ns |  0.83 |    0.02 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 10    | DerivedType    |  7.937 ns | 0.1089 ns | 0.0850 ns |  1.00 |    0.01 | 0.0008 |      40 B |        1.00 |
// | Switch | 10    | DerivedType    |  6.594 ns | 0.1663 ns | 0.1708 ns |  0.83 |    0.02 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 10    | Collection     |  7.912 ns | 0.0350 ns | 0.0310 ns |  1.00 |    0.01 | 0.0008 |      40 B |        1.00 |
// | Switch | 10    | Collection     |  5.271 ns | 0.0433 ns | 0.0338 ns |  0.67 |    0.00 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 10    | Miss           |  6.939 ns | 0.0409 ns | 0.0341 ns |  1.00 |    0.01 | 0.0008 |      40 B |        1.00 |
// | Switch | 10    | Miss           |  6.440 ns | 0.1579 ns | 0.1400 ns |  0.93 |    0.02 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 10    | HierarchyLevel |  6.597 ns | 0.1174 ns | 0.1721 ns |  1.00 |    0.04 | 0.0008 |      40 B |        1.00 |
// | Switch | 10    | HierarchyLevel |  6.569 ns | 0.0649 ns | 0.0575 ns |  1.00 |    0.03 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 120   | FirstType      |  7.987 ns | 0.1931 ns | 0.2643 ns |  1.00 |    0.04 | 0.0008 |      40 B |        1.00 |
// | Switch | 120   | FirstType      |  6.595 ns | 0.1675 ns | 0.4412 ns |  0.83 |    0.06 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 120   | LastType       |  7.995 ns | 0.1631 ns | 0.1526 ns |  1.00 |    0.03 | 0.0008 |      40 B |        1.00 |
// | Switch | 120   | LastType       | 39.254 ns | 0.6857 ns | 0.6414 ns |  4.91 |    0.12 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 120   | DerivedType    |  7.946 ns | 0.1611 ns | 0.1345 ns |  1.00 |    0.02 | 0.0008 |      40 B |        1.00 |
// | Switch | 120   | DerivedType    |  6.612 ns | 0.1569 ns | 0.1225 ns |  0.83 |    0.02 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 120   | Collection     |  7.959 ns | 0.0554 ns | 0.0519 ns |  1.00 |    0.01 | 0.0008 |      40 B |        1.00 |
// | Switch | 120   | Collection     |  5.314 ns | 0.0977 ns | 0.0914 ns |  0.67 |    0.01 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 120   | Miss           |  6.914 ns | 0.0353 ns | 0.0330 ns |  1.00 |    0.01 | 0.0008 |      40 B |        1.00 |
// | Switch | 120   | Miss           | 38.227 ns | 0.0643 ns | 0.0570 ns |  5.53 |    0.03 | 0.0008 |      40 B |        1.00 |
// |        |       |                |           |           |           |       |         |        |           |             |
// | Map    | 120   | HierarchyLevel |  6.390 ns | 0.1173 ns | 0.1040 ns |  1.00 |    0.02 | 0.0008 |      40 B |        1.00 |
// | Switch | 120   | HierarchyLevel | 38.868 ns | 0.2091 ns | 0.1853 ns |  6.08 |    0.10 | 0.0008 |      40 B |        1.00 |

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
