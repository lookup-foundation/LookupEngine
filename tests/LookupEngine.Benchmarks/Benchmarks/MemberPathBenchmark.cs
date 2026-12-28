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

using System.Reflection;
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
// | Method              |        Mean |    Error |   StdDev | Ratio |   Gen0 |   Gen1 | Allocated | Alloc Ratio |
// |---------------------|------------:|---------:|---------:|------:|-------:|-------:|----------:|------------:|
// | MembersOfEachObject | 19,204.3 ns | 57.67 ns | 53.95 ns | 1.000 | 0.8545 | 0.0610 |   45406 B |        1.00 |
// | MembersByPaths      |    926.8 ns | 18.34 ns | 21.83 ns | 0.048 | 0.0715 |      - |    3624 B |        0.08 |
// | ItemFromList        |  7,882.8 ns | 12.55 ns | 11.13 ns | 0.410 | 0.7172 | 0.0763 |   36729 B |        0.81 |
// | ItemByIndex         |    557.5 ns |  8.85 ns |  8.28 ns | 0.029 | 0.0439 |      - |    2224 B |        0.05 |
// | ItemByKey           |  2,552.4 ns |  5.20 ns |  4.61 ns | 0.133 | 0.1717 |      - |    8704 B |        0.19 |
// | EntryByKey          |  3,363.2 ns |  2.95 ns |  2.76 ns | 0.175 | 0.2785 |      - |   13984 B |        0.31 |
// | Parse               |    107.8 ns |  0.65 ns |  0.60 ns | 0.006 | 0.0138 |      - |     696 B |        0.02 |

/// <summary>
///     Compares the values that paths select with the same values from the complete list of members of each object.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class MemberPathBenchmark
{
    private static readonly DecomposeOptions Options = new();
    private readonly Assembly _assembly = typeof(LookupComposer).Assembly;
    private readonly List<Version> _versions = Enumerable.Range(0, 100).Select(static index => new Version(index, 0)).ToList();

    private readonly MemberPath[] _paths =
    [
        MemberPath.Parse("ManifestModule.Name"),
        MemberPath.Parse("ManifestModule.ScopeName"),
        MemberPath.Parse("EntryPoint")
    ];

    private readonly MemberPath[] _indexPaths = [MemberPath.Parse("[50].Major")];
    private readonly MemberPath[] _keyPaths = [MemberPath.Parse("['50.0'].Major")];

    private readonly Dictionary<int, Version> _entries = Enumerable.Range(0, 100).ToDictionary(static index => index, static index => new Version(index, 0));
    private readonly MemberPath[] _entryPaths = [MemberPath.Parse("['50'].Value")];

    [Benchmark(Baseline = true)]
    public object MembersOfEachObject()
    {
        var members = LookupComposer.DecomposeMembers(_assembly, Options);
        var module = FindMember(members, "ManifestModule").Value.RawValue;
        var moduleMembers = LookupComposer.DecomposeMembers(module, Options);
        return (FindMember(moduleMembers, "Name"), FindMember(moduleMembers, "ScopeName"), FindMember(members, "EntryPoint"));
    }

    [Benchmark]
    public List<DecomposedMember> MembersByPaths()
    {
        return LookupComposer.DecomposeMembers(_assembly, _paths, Options);
    }

    [Benchmark]
    public DecomposedMember ItemFromList()
    {
        var members = LookupComposer.DecomposeMembers(_versions, Options);
        var version = FindMember(members, "List<Version>[50]").Value.RawValue;
        return FindMember(LookupComposer.DecomposeMembers(version, Options), "Major");
    }

    [Benchmark]
    public List<DecomposedMember> ItemByIndex()
    {
        return LookupComposer.DecomposeMembers(_versions, _indexPaths, Options);
    }

    [Benchmark]
    public List<DecomposedMember> ItemByKey()
    {
        return LookupComposer.DecomposeMembers(_versions, _keyPaths, Options);
    }

    [Benchmark]
    public List<DecomposedMember> EntryByKey()
    {
        return LookupComposer.DecomposeMembers(_entries, _entryPaths, Options);
    }

    [Benchmark]
    public MemberPath Parse()
    {
        return MemberPath.Parse("GetLayers()['Glass'].Width");
    }

    private static DecomposedMember FindMember(List<DecomposedMember> members, string name)
    {
        return members.First(member => member.Name == name);
    }
}
