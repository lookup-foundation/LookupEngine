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

using System.Diagnostics.CodeAnalysis;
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
// | Method                |       Mean |    Error |  StdDev | Ratio |   Gen0 |   Gen1 | Allocated | Alloc Ratio |
// |-----------------------|-----------:|---------:|--------:|------:|-------:|-------:|----------:|------------:|
// | Default               | 1,120.2 ns |  4.57 ns | 4.05 ns |  1.00 | 0.0839 |      - |   4.16 KB |        1.00 |
// | IncludeRoot           | 1,252.0 ns |  7.58 ns | 7.09 ns |  1.12 | 0.0992 | 0.0019 |   4.93 KB |        1.19 |
// | IncludeFields         | 1,240.8 ns |  4.47 ns | 4.18 ns |  1.11 | 0.0896 |      - |   4.47 KB |        1.08 |
// | IncludeEvents         | 1,182.5 ns |  2.35 ns | 1.83 ns |  1.06 | 0.0877 |      - |   4.34 KB |        1.05 |
// | IncludeUnsupported    | 1,112.7 ns |  3.45 ns | 3.22 ns |  0.99 | 0.0839 |      - |   4.16 KB |        1.00 |
// | IncludePrivateMembers | 1,220.2 ns |  3.85 ns | 3.22 ns |  1.09 | 0.0896 |      - |   4.45 KB |        1.07 |
// | IncludeStaticMembers  | 1,221.9 ns |  7.85 ns | 7.35 ns |  1.09 | 0.0896 |      - |   4.45 KB |        1.07 |
// | EvaluateMethods       | 1,278.0 ns |  3.55 ns | 3.32 ns |  1.14 | 0.0877 |      - |    4.3 KB |        1.04 |
// | DeferEvaluation       |   457.2 ns |  3.05 ns | 2.85 ns |  0.41 | 0.0744 | 0.0005 |   3.66 KB |        0.88 |
// | EnableExtensions      | 1,121.9 ns |  2.90 ns | 2.71 ns |  1.00 | 0.0839 |      - |   4.16 KB |        1.00 |
// | EnableRedirection     | 1,152.9 ns |  3.92 ns | 3.67 ns |  1.03 | 0.0839 |      - |   4.16 KB |        1.00 |
// | AllEnabled            | 3,341.1 ns | 11.19 ns | 9.35 ns |  2.98 | 0.2060 | 0.0076 |  10.24 KB |        2.46 |

/// <summary>
///     Tracks the end-to-end cost of <see cref="LookupComposer.Decompose(object, DecomposeOptions)" /> across the available option combinations.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class DecomposeBenchmark
{
    private static readonly DecomposeOptions DefaultOptions = new();
    private static readonly DecomposeOptions IncludeRootOptions = new() { IncludeRoot = true };
    private static readonly DecomposeOptions IncludeFieldsOptions = new() { IncludeFields = true };
    private static readonly DecomposeOptions IncludeEventsOptions = new() { IncludeEvents = true };
    private static readonly DecomposeOptions IncludeUnsupportedOptions = new() { IncludeUnsupported = true };
    private static readonly DecomposeOptions IncludePrivateOptions = new() { IncludePrivateMembers = true };
    private static readonly DecomposeOptions IncludeStaticOptions = new() { IncludeStaticMembers = true };
    private static readonly DecomposeOptions EvaluateMethodsOptions = new() { EvaluationPolicy = MethodEvaluationPolicy.All };
    private static readonly DecomposeOptions DeferredOptions = new() { DeferEvaluation = true };
    private static readonly DecomposeOptions ExtensionsOptions = new() { EnableExtensions = true };
    private static readonly DecomposeOptions RedirectionOptions = new() { EnableRedirection = true };

    private static readonly DecomposeOptions AllEnabledOptions = new()
    {
        IncludeRoot = true,
        IncludeFields = true,
        IncludeEvents = true,
        IncludeUnsupported = true,
        IncludePrivateMembers = true,
        IncludeStaticMembers = true,
        EnableExtensions = true,
        EnableRedirection = true,
        EvaluationPolicy = MethodEvaluationPolicy.All
    };

    private SampleData _target = null!;

    [GlobalSetup]
    public void Setup()
    {
        _target = new SampleData
        {
            Child = new SampleData()
        };
    }

    [Benchmark(Baseline = true)]
    public DecomposedObject Default()
    {
        return LookupComposer.Decompose(_target, DefaultOptions);
    }

    [Benchmark]
    public DecomposedObject IncludeRoot()
    {
        return LookupComposer.Decompose(_target, IncludeRootOptions);
    }

    [Benchmark]
    public DecomposedObject IncludeFields()
    {
        return LookupComposer.Decompose(_target, IncludeFieldsOptions);
    }

    [Benchmark]
    public DecomposedObject IncludeEvents()
    {
        return LookupComposer.Decompose(_target, IncludeEventsOptions);
    }

    [Benchmark]
    public DecomposedObject IncludeUnsupported()
    {
        return LookupComposer.Decompose(_target, IncludeUnsupportedOptions);
    }

    [Benchmark]
    public DecomposedObject IncludePrivateMembers()
    {
        return LookupComposer.Decompose(_target, IncludePrivateOptions);
    }

    [Benchmark]
    public DecomposedObject IncludeStaticMembers()
    {
        return LookupComposer.Decompose(_target, IncludeStaticOptions);
    }

    [Benchmark]
    public DecomposedObject EvaluateMethods()
    {
        return LookupComposer.Decompose(_target, EvaluateMethodsOptions);
    }

    [Benchmark]
    public DecomposedObject DeferEvaluation()
    {
        return LookupComposer.Decompose(_target, DeferredOptions);
    }

    [Benchmark]
    public DecomposedObject EnableExtensions()
    {
        return LookupComposer.Decompose(_target, ExtensionsOptions);
    }

    [Benchmark]
    public DecomposedObject EnableRedirection()
    {
        return LookupComposer.Decompose(_target, RedirectionOptions);
    }

    [Benchmark]
    public DecomposedObject AllEnabled()
    {
        return LookupComposer.Decompose(_target, AllEnabledOptions);
    }
}

[PublicAPI]
[SuppressMessage("ReSharper", "ConvertToAutoProperty")]
public sealed class SampleData
{
    public readonly int Field = 100;
    private readonly string _secret = "hidden";
    private int _counter = 7;
    public static string Category => "Default";

    public int Id { get; set; } = 42;
    public string Name { get; set; } = "Benchmark";
    public DateTime Timestamp { get; set; } = DateTime.UnixEpoch;
    public double Ratio { get; set; } = 3.14;
    public bool Enabled { get; set; } = true;
    public List<int> Numbers { get; set; } = [1, 2, 3, 4, 5];
    public SampleData? Child { get; set; }

    public string Formatted => $"{Name}:{Id}";

    private string Secret => _secret;

    public event EventHandler? Changed;

    public int Compute()
    {
        return Id * 2;
    }

    public string Describe()
    {
        return $"Sample {Name} ({_counter})";
    }

    public void Raise()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
