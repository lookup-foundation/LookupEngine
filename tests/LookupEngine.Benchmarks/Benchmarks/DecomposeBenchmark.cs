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
// AMD Ryzen 9 9950X3D 5.35GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// ```
//
// | Method                | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
// |---------------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
// | Default               | 1.924 μs | 0.0278 μs | 0.0232 μs | 1.916 μs |  1.00 |    0.02 | 0.1373 |      - |   6.91 KB |        1.00 |
// | IncludeRoot           | 2.427 μs | 0.0480 μs | 0.1092 μs | 2.435 μs |  1.26 |    0.06 | 0.1640 | 0.0038 |   8.14 KB |        1.18 |
// | IncludeFields         | 2.111 μs | 0.0320 μs | 0.0267 μs | 2.108 μs |  1.10 |    0.02 | 0.1488 | 0.0038 |   7.41 KB |        1.07 |
// | IncludeEvents         | 2.050 μs | 0.0311 μs | 0.0260 μs | 2.043 μs |  1.07 |    0.02 | 0.1450 |      - |   7.29 KB |        1.05 |
// | IncludeUnsupported    | 1.951 μs | 0.0379 μs | 0.0758 μs | 1.914 μs |  1.01 |    0.04 | 0.1373 |      - |   6.91 KB |        1.00 |
// | IncludePrivateMembers | 2.033 μs | 0.0098 μs | 0.0082 μs | 2.033 μs |  1.06 |    0.01 | 0.1488 | 0.0038 |   7.38 KB |        1.07 |
// | IncludeStaticMembers  | 2.043 μs | 0.0060 μs | 0.0056 μs | 2.043 μs |  1.06 |    0.01 | 0.1488 | 0.0038 |   7.38 KB |        1.07 |
// | EvaluateMethods       | 2.112 μs | 0.0062 μs | 0.0058 μs | 2.111 μs |  1.10 |    0.01 | 0.1411 | 0.0038 |   7.06 KB |        1.02 |
// | DeferEvaluation       | 1.060 μs | 0.0068 μs | 0.0060 μs | 1.061 μs |  0.55 |    0.01 | 0.1297 | 0.0019 |   6.41 KB |        0.93 |
// | EnableExtensions      | 1.891 μs | 0.0077 μs | 0.0068 μs | 1.891 μs |  0.98 |    0.01 | 0.1392 | 0.0019 |   6.91 KB |        1.00 |
// | EnableRedirection     | 1.933 μs | 0.0178 μs | 0.0158 μs | 1.928 μs |  1.00 |    0.01 | 0.1373 |      - |   6.92 KB |        1.00 |
// | AllEnabled            | 5.341 μs | 0.0305 μs | 0.0255 μs | 5.342 μs |  2.78 |    0.03 | 0.3510 | 0.0153 |   17.2 KB |        2.49 |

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
