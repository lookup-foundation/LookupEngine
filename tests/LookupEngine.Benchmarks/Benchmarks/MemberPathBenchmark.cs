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
// AMD Ryzen 9 9950X3D 5.31GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// ```
//
// | Method              | Mean        | Error     | StdDev    | Ratio | Gen0   | Gen1   | Allocated | Alloc Ratio |
// |-------------------- |------------:|----------:|----------:|------:|-------:|-------:|----------:|------------:|
// | MembersOfEachObject | 24,729.6 ns | 206.65 ns | 193.30 ns | 1.000 | 1.2207 | 0.1221 |   64621 B |        1.00 |
// | MembersByPaths      |  1,170.9 ns |   7.52 ns |   6.67 ns | 0.047 | 0.0820 |      - |    4192 B |        0.06 |
// | ItemFromList        | 19,023.3 ns | 205.65 ns | 182.30 ns | 0.769 | 1.3733 | 0.1526 |   70133 B |        1.09 |
// | ItemByIndex         |    779.5 ns |   4.92 ns |   4.60 ns | 0.032 | 0.0515 |      - |    2592 B |        0.04 |
// | ItemByKey           |  3,251.0 ns |  18.50 ns |  15.45 ns | 0.131 | 0.2327 |      - |   11792 B |        0.18 |
// | EntryByKey          |  9,288.3 ns |  59.35 ns |  49.56 ns | 0.376 | 0.8545 |      - |   43505 B |        0.67 |
// | Parse               |    109.2 ns |   0.49 ns |   0.46 ns | 0.004 | 0.0144 |      - |     728 B |        0.01 |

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
