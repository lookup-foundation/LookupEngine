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
// AMD Ryzen 9 9950X3D 5.33GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// ```
//
// | Method                | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
// |---------------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
// | Default               | 2.068 μs | 0.0310 μs | 0.0290 μs | 2.055 μs |  1.00 |    0.02 | 0.1564 | 0.0038 |   7.84 KB |        1.00 |
// | IncludeRoot           | 2.366 μs | 0.0098 μs | 0.0092 μs | 2.367 μs |  1.14 |    0.02 | 0.1869 | 0.0038 |   9.27 KB |        1.18 |
// | IncludeFields         | 2.365 μs | 0.0472 μs | 0.1226 μs | 2.337 μs |  1.14 |    0.06 | 0.1678 | 0.0038 |   8.34 KB |        1.06 |
// | IncludeEvents         | 2.316 μs | 0.0462 μs | 0.0984 μs | 2.315 μs |  1.12 |    0.05 | 0.1640 | 0.0038 |   8.22 KB |        1.05 |
// | IncludeUnsupported    | 2.203 μs | 0.0409 μs | 0.1070 μs | 2.150 μs |  1.07 |    0.05 | 0.1564 | 0.0038 |   7.84 KB |        1.00 |
// | IncludePrivateMembers | 2.246 μs | 0.0281 μs | 0.0262 μs | 2.237 μs |  1.09 |    0.02 | 0.1678 | 0.0038 |   8.34 KB |        1.06 |
// | IncludeStaticMembers  | 2.305 μs | 0.0398 μs | 0.0489 μs | 2.291 μs |  1.11 |    0.03 | 0.1678 | 0.0038 |   8.34 KB |        1.06 |
// | EvaluateMethods       | 2.234 μs | 0.0237 μs | 0.0210 μs | 2.231 μs |  1.08 |    0.02 | 0.1602 | 0.0038 |   7.91 KB |        1.01 |
// | EnableExtensions      | 2.162 μs | 0.0433 μs | 0.0620 μs | 2.150 μs |  1.05 |    0.03 | 0.1564 | 0.0038 |   7.84 KB |        1.00 |
// | EnableRedirection     | 2.289 μs | 0.0691 μs | 0.2037 μs | 2.301 μs |  1.11 |    0.10 | 0.1564 | 0.0038 |   7.84 KB |        1.00 |
// | AllEnabled            | 5.719 μs | 0.1137 μs | 0.2079 μs | 5.638 μs |  2.77 |    0.11 | 0.3738 | 0.0153 |  18.39 KB |        2.35 |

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
