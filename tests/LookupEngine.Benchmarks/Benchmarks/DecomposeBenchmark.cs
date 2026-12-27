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
// AMD Ryzen 9 9950X3D 5.30GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// ```
//
// | Method                | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
// |---------------------- |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
// | Default               | 1.963 μs | 0.0345 μs | 0.0505 μs |  1.00 |    0.04 | 0.1411 |      - |   6.93 KB |        1.00 |
// | IncludeRoot           | 2.173 μs | 0.0349 μs | 0.0327 μs |  1.11 |    0.03 | 0.1640 | 0.0038 |   8.16 KB |        1.18 |
// | IncludeFields         | 2.155 μs | 0.0407 μs | 0.0399 μs |  1.10 |    0.03 | 0.1450 |      - |   7.43 KB |        1.07 |
// | IncludeEvents         | 2.059 μs | 0.0378 μs | 0.0354 μs |  1.05 |    0.03 | 0.1488 | 0.0038 |    7.3 KB |        1.05 |
// | IncludeUnsupported    | 1.960 μs | 0.0363 μs | 0.0419 μs |  1.00 |    0.03 | 0.1411 |      - |   6.93 KB |        1.00 |
// | IncludePrivateMembers | 2.094 μs | 0.0195 μs | 0.0182 μs |  1.07 |    0.03 | 0.1488 | 0.0038 |   7.39 KB |        1.07 |
// | IncludeStaticMembers  | 2.068 μs | 0.0348 μs | 0.0309 μs |  1.05 |    0.03 | 0.1488 |      - |   7.39 KB |        1.07 |
// | EvaluateMethods       | 2.275 μs | 0.0448 μs | 0.0760 μs |  1.16 |    0.05 | 0.1373 |      - |   7.08 KB |        1.02 |
// | DeferEvaluation       | 1.167 μs | 0.0226 μs | 0.0520 μs |  0.60 |    0.03 | 0.1297 | 0.0019 |   6.43 KB |        0.93 |
// | EnableExtensions      | 1.980 μs | 0.0299 μs | 0.0484 μs |  1.01 |    0.03 | 0.1411 |      - |   6.93 KB |        1.00 |
// | EnableRedirection     | 2.072 μs | 0.0391 μs | 0.0366 μs |  1.06 |    0.03 | 0.1411 |      - |   6.93 KB |        1.00 |
// | AllEnabled            | 5.499 μs | 0.0752 μs | 0.0667 μs |  2.80 |    0.08 | 0.3510 | 0.0153 |  17.22 KB |        2.48 |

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
