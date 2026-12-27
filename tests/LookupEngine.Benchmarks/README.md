## DecomposeBenchmark

Engine version - 2.0.0

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 10.0.301
  [Host]     : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4


```

| Method                |     Mean |     Error |    StdDev | Ratio | RatioSD |   Gen0 |   Gen1 | Allocated | Alloc Ratio |
|-----------------------|---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Default               | 1.620 μs | 0.0099 μs | 0.0093 μs |  1.00 |    0.01 | 0.1278 | 0.0019 |   6.35 KB |        1.00 |
| IncludeRoot           | 1.880 μs | 0.0068 μs | 0.0060 μs |  1.16 |    0.01 | 0.1526 |      - |   7.61 KB |        1.20 |
| IncludeFields         | 1.812 μs | 0.0053 μs | 0.0041 μs |  1.12 |    0.01 | 0.1373 |      - |   6.77 KB |        1.07 |
| IncludeEvents         | 1.766 μs | 0.0047 μs | 0.0036 μs |  1.09 |    0.01 | 0.1373 | 0.0019 |   6.74 KB |        1.06 |
| IncludeUnsupported    | 1.640 μs | 0.0125 μs | 0.0117 μs |  1.01 |    0.01 | 0.1259 |      - |   6.35 KB |        1.00 |
| IncludePrivateMembers | 1.763 μs | 0.0074 μs | 0.0069 μs |  1.09 |    0.01 | 0.1335 |      - |   6.73 KB |        1.06 |
| IncludeStaticMembers  | 1.756 μs | 0.0061 μs | 0.0057 μs |  1.08 |    0.01 | 0.1354 | 0.0019 |   6.73 KB |        1.06 |
| EvaluateMethods       | 1.781 μs | 0.0068 μs | 0.0063 μs |  1.10 |    0.01 | 0.1278 | 0.0019 |    6.3 KB |        0.99 |
| EnableExtensions      | 1.637 μs | 0.0064 μs | 0.0060 μs |  1.01 |    0.01 | 0.1278 | 0.0019 |   6.35 KB |        1.00 |
| EnableRedirection     | 1.651 μs | 0.0110 μs | 0.0103 μs |  1.02 |    0.01 | 0.1278 | 0.0019 |   6.35 KB |        1.00 |
| AllEnabled            | 4.570 μs | 0.0126 μs | 0.0105 μs |  2.82 |    0.02 | 0.3052 |      - |  14.99 KB |        2.36 |

## DescriptorFirstLookupBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 5.30GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 10.0.115
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-CNUJVU : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```

| Method          | Lookup             |          Mean |         Error |       StdDev |        Median | Allocated |
|-----------------|--------------------|--------------:|--------------:|-------------:|--------------:|----------:|
| **FirstLookup** | **FirstType**      |  **89.34 ns** |  **3.628 ns** | **10.11 ns** |  **88.16 ns** | **128 B** |
| **FirstLookup** | **LastType**       | **114.46 ns** |  **8.311 ns** | **24.11 ns** | **108.55 ns** | **128 B** |
| **FirstLookup** | **DerivedType**    | **212.04 ns** |  **6.410 ns** | **18.08 ns** | **213.13 ns** | **192 B** |
| **FirstLookup** | **Collection**     | **186.60 ns** | **15.976 ns** | **45.32 ns** | **170.58 ns** | **256 B** |
| **FirstLookup** | **Miss**           | **189.28 ns** |  **8.111 ns** | **23.40 ns** | **187.13 ns** | **192 B** |
| **FirstLookup** | **HierarchyLevel** | **100.56 ns** |  **5.396 ns** | **14.59 ns** |  **95.70 ns** | **192 B** |

## DescriptorLookupBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 5.24GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 10.0.115
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

```

| Method  | Types   | Lookup             |         Mean |         Error |        StdDev |    Ratio |  RatioSD |       Gen0 | Allocated | Alloc Ratio |
|---------|---------|--------------------|-------------:|--------------:|--------------:|---------:|---------:|-----------:|----------:|------------:|
| **Map** | **10**  | **FirstType**      | **7.038 ns** | **0.0438 ns** | **0.0365 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 10      | FirstType          |     5.700 ns |     0.0989 ns |     0.0877 ns |     0.81 |     0.01 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **10**  | **LastType**       | **7.076 ns** | **0.1091 ns** | **0.1299 ns** | **1.00** | **0.02** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 10      | LastType           |     6.882 ns |     0.1703 ns |     0.2600 ns |     0.97 |     0.04 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **10**  | **DerivedType**    | **7.079 ns** | **0.1350 ns** | **0.1555 ns** | **1.00** | **0.03** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 10      | DerivedType        |     6.754 ns |     0.1686 ns |     0.2071 ns |     0.95 |     0.03 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **10**  | **Collection**     | **7.349 ns** | **0.1712 ns** | **0.3298 ns** | **1.00** | **0.06** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 10      | Collection         |     5.398 ns |     0.0346 ns |     0.0324 ns |     0.74 |     0.03 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **10**  | **Miss**           | **6.338 ns** | **0.1276 ns** | **0.1365 ns** | **1.00** | **0.03** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 10      | Miss               |     6.507 ns |     0.1408 ns |     0.2352 ns |     1.03 |     0.04 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **10**  | **HierarchyLevel** | **5.316 ns** | **0.0842 ns** | **0.0746 ns** | **1.00** | **0.02** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 10      | HierarchyLevel     |     6.744 ns |     0.1493 ns |     0.1833 ns |     1.27 |     0.04 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **120** | **FirstType**      | **7.066 ns** | **0.1387 ns** | **0.1158 ns** | **1.00** | **0.02** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 120     | FirstType          |     5.567 ns |     0.1200 ns |     0.1122 ns |     0.79 |     0.02 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **120** | **LastType**       | **7.014 ns** | **0.0816 ns** | **0.0723 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 120     | LastType           |    39.682 ns |     0.1726 ns |     0.1441 ns |     5.66 |     0.06 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **120** | **DerivedType**    | **7.036 ns** | **0.0310 ns** | **0.0259 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 120     | DerivedType        |     6.482 ns |     0.0635 ns |     0.0594 ns |     0.92 |     0.01 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **120** | **Collection**     | **6.963 ns** | **0.0525 ns** | **0.0491 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 120     | Collection         |     5.293 ns |     0.0811 ns |     0.0759 ns |     0.76 |     0.01 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **120** | **Miss**           | **6.237 ns** | **0.0593 ns** | **0.0554 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 120     | Miss               |    39.273 ns |     0.1352 ns |     0.1199 ns |     6.30 |     0.06 |     0.0008 |      40 B |        1.00 |
|         |         |                    |              |               |               |          |          |            |           |             |
| **Map** | **120** | **HierarchyLevel** | **5.326 ns** | **0.0395 ns** | **0.0369 ns** | **1.00** | **0.01** | **0.0008** |  **40 B** |    **1.00** |
| Switch  | 120     | HierarchyLevel     |    39.490 ns |     0.2113 ns |     0.1976 ns |     7.41 |     0.06 |     0.0008 |      40 B |        1.00 |

## ExtensionRegistrationBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 10.0.301
  [Host]     : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4


```

| Method                              | Count   |            Mean |          Error |         StdDev |    Ratio |  RatioSD |       Gen0 |       Gen1 |   Allocated | Alloc Ratio |
|-------------------------------------|---------|----------------:|---------------:|---------------:|---------:|---------:|-----------:|-----------:|------------:|------------:|
| **Composer_DirectRegister**         | **1**   |    **20.82 ns** |   **0.186 ns** |   **0.174 ns** | **1.00** | **0.01** | **0.0030** |      **-** |   **152 B** |    **1.00** |
| Struct_DefineRegister               | 1       |        20.29 ns |       0.195 ns |       0.182 ns |     0.98 |     0.01 |     0.0030 |          - |       152 B |        1.00 |
| Class_DefineRegister                | 1       |        23.20 ns |       0.198 ns |       0.175 ns |     1.12 |     0.01 |     0.0038 |          - |       192 B |        1.26 |
| StructCachedDelegate_DefineRegister | 1       |        20.78 ns |       0.281 ns |       0.235 ns |     1.00 |     0.02 |     0.0030 |          - |       152 B |        1.00 |
| StructInterface_DefineRegister      | 1       |        23.63 ns |       0.182 ns |       0.170 ns |     1.14 |     0.01 |     0.0038 |          - |       192 B |        1.26 |
| Composer_NotSupported               | 1       |        16.40 ns |       0.207 ns |       0.194 ns |     0.79 |     0.01 |     0.0024 |          - |       120 B |        0.79 |
| Struct_NotSupported                 | 1       |        16.21 ns |       0.257 ns |       0.241 ns |     0.78 |     0.01 |     0.0024 |          - |       120 B |        0.79 |
| Composer_MixedScenario              | 1       |        33.67 ns |       0.448 ns |       0.419 ns |     1.62 |     0.03 |     0.0054 |          - |       272 B |        1.79 |
| Struct_MixedScenario                | 1       |        33.91 ns |       0.393 ns |       0.368 ns |     1.63 |     0.02 |     0.0054 |          - |       272 B |        1.79 |
| Struct_WithMap                      | 1       |        20.76 ns |       0.255 ns |       0.238 ns |     1.00 |     0.02 |     0.0030 |          - |       152 B |        1.00 |
| Struct_AsStatic                     | 1       |        20.89 ns |       0.216 ns |       0.202 ns |     1.01 |     0.01 |     0.0030 |          - |       152 B |        1.00 |
|                                     |         |                 |                |                |          |          |            |            |             |             |
| **Composer_DirectRegister**         | **100** | **1,858.32 ns** |  **13.796 ns** |  **12.230 ns** | **1.00** | **0.01** | **0.3014** | **0.0076** | **15200 B** |    **1.00** |
| Struct_DefineRegister               | 100     |     1,880.26 ns |      24.786 ns |      20.697 ns |     1.01 |     0.02 |     0.3014 |     0.0076 |     15200 B |        1.00 |
| Class_DefineRegister                | 100     |     2,227.83 ns |      32.952 ns |      30.824 ns |     1.20 |     0.02 |     0.3815 |     0.0076 |     19200 B |        1.26 |
| StructCachedDelegate_DefineRegister | 100     |     1,855.84 ns |      22.776 ns |      21.304 ns |     1.00 |     0.02 |     0.3014 |     0.0076 |     15200 B |        1.00 |
| StructInterface_DefineRegister      | 100     |     2,232.41 ns |      35.664 ns |      29.781 ns |     1.20 |     0.02 |     0.3815 |     0.0076 |     19200 B |        1.26 |
| Composer_NotSupported               | 100     |     1,380.29 ns |      18.673 ns |      17.466 ns |     0.74 |     0.01 |     0.2384 |     0.0038 |     12000 B |        0.79 |
| Struct_NotSupported                 | 100     |     1,379.77 ns |      19.666 ns |      18.396 ns |     0.74 |     0.01 |     0.2384 |     0.0038 |     12000 B |        0.79 |
| Composer_MixedScenario              | 100     |     3,396.97 ns |      41.481 ns |      38.801 ns |     1.83 |     0.03 |     0.5417 |     0.0267 |     27200 B |        1.79 |
| Struct_MixedScenario                | 100     |     3,307.76 ns |      36.224 ns |      32.112 ns |     1.78 |     0.03 |     0.5417 |     0.0267 |     27200 B |        1.79 |
| Struct_WithMap                      | 100     |     1,894.26 ns |      37.273 ns |      53.455 ns |     1.02 |     0.03 |     0.3014 |     0.0076 |     15200 B |        1.00 |
| Struct_AsStatic                     | 100     |     1,859.26 ns |      22.824 ns |      19.059 ns |     1.00 |     0.01 |     0.3014 |     0.0076 |     15200 B |        1.00 |
|                                     |         |                 |                |                |          |          |            |            |             |             |
| **Composer_DirectRegister**         | **500** | **9,361.22 ns** | **127.017 ns** | **112.597 ns** | **1.00** | **0.02** | **1.5106** | **0.1831** | **76000 B** |    **1.00** |
| Struct_DefineRegister               | 500     |     9,460.31 ns |     188.680 ns |     209.718 ns |     1.01 |     0.02 |     1.5106 |     0.1831 |     76000 B |        1.00 |
| Class_DefineRegister                | 500     |    10,997.28 ns |     123.419 ns |     109.408 ns |     1.17 |     0.02 |     1.9073 |     0.2289 |     96000 B |        1.26 |
| StructCachedDelegate_DefineRegister | 500     |     9,377.50 ns |     119.938 ns |     106.322 ns |     1.00 |     0.02 |     1.5106 |     0.1831 |     76000 B |        1.00 |
| StructInterface_DefineRegister      | 500     |    11,043.23 ns |     133.813 ns |     125.168 ns |     1.18 |     0.02 |     1.9073 |     0.2289 |     96000 B |        1.26 |
| Composer_NotSupported               | 500     |     6,705.41 ns |     108.464 ns |     101.457 ns |     0.72 |     0.01 |     1.1902 |     0.1221 |     60000 B |        0.79 |
| Struct_NotSupported                 | 500     |     6,861.38 ns |      43.415 ns |      36.254 ns |     0.73 |     0.01 |     1.1902 |     0.1221 |     60000 B |        0.79 |
| Composer_MixedScenario              | 500     |    16,106.77 ns |     212.258 ns |     198.547 ns |     1.72 |     0.03 |     2.6855 |     0.3662 |    136000 B |        1.79 |
| Struct_MixedScenario                | 500     |    16,195.22 ns |     208.447 ns |     194.981 ns |     1.73 |     0.03 |     2.6855 |     0.3662 |    136000 B |        1.79 |
| Struct_WithMap                      | 500     |     9,474.01 ns |      69.208 ns |      64.737 ns |     1.01 |     0.01 |     1.5106 |     0.1984 |     76000 B |        1.00 |
| Struct_AsStatic                     | 500     |     9,457.25 ns |      96.908 ns |      90.648 ns |     1.01 |     0.01 |     1.5106 |     0.1831 |     76000 B |        1.00 |

## FormatMemberNameBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 10.0.301
  [Host]     : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4


```

| Method                |     Mean |   Error |  StdDev | Ratio |   Gen0 | Allocated | Alloc Ratio |
|-----------------------|---------:|--------:|--------:|------:|-------:|----------:|------------:|
| LinqSelectJoin        | 140.0 ns | 1.05 ns | 0.93 ns |  1.00 | 0.0110 |     552 B |        1.00 |
| StringBuilderAppend   | 148.3 ns | 1.96 ns | 1.84 ns |  1.06 | 0.0138 |     696 B |        1.26 |
| StringBuilderSpanTrim | 130.4 ns | 0.97 ns | 0.91 ns |  0.93 | 0.0129 |     656 B |        1.19 |

## FormatTypeNameBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 10.0.301
  [Host]     : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4


```

| Method                  | Type                                            |            Mean |         Error |        StdDev |    Ratio |  RatioSD |       Gen0 | Allocated | Alloc Ratio |
|-------------------------|-------------------------------------------------|----------------:|--------------:|--------------:|---------:|---------:|-----------:|----------:|------------:|
| **StringConcatenation** | **Dictionary&lt;String, List&lt;Int32&gt;&gt;** | **151.2045 ns** | **1.7855 ns** | **1.6702 ns** | **1.00** | **0.02** | **0.0124** | **624 B** |    **1.00** |
| StringBuilderRecursive  | Dictionary&lt;String, List&lt;Int32&gt;&gt;     |     131.4423 ns |     0.8563 ns |     0.7591 ns |     0.87 |     0.01 |     0.0072 |     368 B |        0.59 |
| SpanWithStringBuilder   | Dictionary&lt;String, List&lt;Int32&gt;&gt;     |     147.8973 ns |     1.2178 ns |     1.1391 ns |     0.98 |     0.01 |     0.0103 |     520 B |        0.83 |
|                         |                                                 |                 |               |               |          |          |            |           |             |
| **StringConcatenation** | **List&lt;Int32&gt;**                           |  **63.3988 ns** | **0.6336 ns** | **0.5927 ns** | **1.00** | **0.01** | **0.0038** | **192 B** |    **1.00** |
| StringBuilderRecursive  | List&lt;Int32&gt;                               |      61.5743 ns |     0.4973 ns |     0.4652 ns |     0.97 |     0.01 |     0.0036 |     184 B |        0.96 |
| SpanWithStringBuilder   | List&lt;Int32&gt;                               |      61.9677 ns |     0.4687 ns |     0.4384 ns |     0.98 |     0.01 |     0.0036 |     184 B |        0.96 |
|                         |                                                 |                 |               |               |          |          |            |           |             |
| **StringConcatenation** | **String**                                      |   **0.7939 ns** | **0.0392 ns** | **0.0347 ns** | **1.00** | **0.06** |      **-** |     **-** |      **NA** |
| StringBuilderRecursive  | String                                          |      13.8071 ns |     0.2443 ns |     0.2285 ns |    17.42 |     0.78 |     0.0029 |     144 B |          NA |
| SpanWithStringBuilder   | String                                          |       0.8875 ns |     0.0190 ns |     0.0168 ns |     1.12 |     0.05 |          - |         - |          NA |

## ItemLimitBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 5.16GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-UAZPYW : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

IterationCount=8  LaunchCount=2  WarmupCount=6

```

| Method          | Items  |         Mean |        Error |       StdDev | Ratio | RatioSD |      Gen0 |      Gen1 |     Gen2 |   Allocated | Alloc Ratio |
|-----------------|--------|-------------:|-------------:|-------------:|------:|--------:|----------:|----------:|---------:|------------:|------------:|
| WholeCollection | 100    |     18.17 μs |     1.164 μs |     1.089 μs |  1.00 |    0.08 |    1.2817 |    0.1526 |        - |    63.99 KB |        1.00 |
| FirstItems      | 100    |     10.10 μs |     0.100 μs |     0.093 μs |  0.56 |    0.03 |    0.7629 |    0.0458 |        - |    37.96 KB |        0.59 |
|                 |        |              |              |              |       |         |           |           |          |             |             |
| WholeCollection | 100000 | 50,396.52 μs | 1,206.972 μs | 1,185.408 μs | 1.001 |    0.03 | 1600.0000 | 1500.0000 | 500.0000 | 55884.59 KB |       1.000 |
| FirstItems      | 100000 |     10.45 μs |     0.112 μs |     0.100 μs | 0.000 |    0.00 |    0.7629 |    0.0458 |        - |    38.04 KB |       0.001 |

## MemberEnumerationBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 10.0.301
  [Host]     : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4


```

| Method                      |       Mean |     Error |    StdDev | Ratio | RatioSD |   Gen0 | Allocated | Alloc Ratio |
|-----------------------------|-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| PropertiesPublicOnly        |  47.833 ns | 0.5224 ns | 0.4631 ns |  1.00 |    0.01 | 0.0052 |     264 B |        1.00 |
| PropertiesPublicAndPrivate  |  49.022 ns | 0.4913 ns | 0.4596 ns |  1.02 |    0.01 | 0.0052 |     264 B |        1.00 |
| FieldsPublicOnly            |   7.245 ns | 0.0348 ns | 0.0325 ns |  0.15 |    0.00 |      - |         - |        0.00 |
| FieldsPublicAndPrivate      |  42.401 ns | 0.3032 ns | 0.2836 ns |  0.89 |    0.01 | 0.0048 |     240 B |        0.91 |
| MethodsPublicOnly           | 215.720 ns | 2.2602 ns | 2.0036 ns |  4.51 |    0.06 | 0.0288 |    1456 B |        5.52 |
| MethodsPublicAndPrivate     | 269.789 ns | 3.2646 ns | 3.0537 ns |  5.64 |    0.08 | 0.0315 |    1600 B |        6.06 |
| PropertiesFilterSpecialName |  47.868 ns | 0.3627 ns | 0.3393 ns |  1.00 |    0.01 | 0.0052 |     264 B |        1.00 |
| MethodsFilterSpecialName    | 177.102 ns | 2.7837 ns | 2.6039 ns |  3.70 |    0.06 | 0.0288 |    1456 B |        5.52 |
| ListWithCapacity32          |  76.724 ns | 0.7237 ns | 0.6415 ns |  1.60 |    0.02 | 0.0114 |     576 B |        2.18 |
| ListWithDefaultCapacity     | 100.465 ns | 1.8516 ns | 1.6414 ns |  2.10 |    0.04 | 0.0117 |     592 B |        2.24 |

## MemberPathBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 4.29GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-UAZPYW : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

IterationCount=8  LaunchCount=2  WarmupCount=6

```

| Method              |        Mean |     Error |    StdDev | Ratio |   Gen0 |   Gen1 | Allocated | Alloc Ratio |
|---------------------|------------:|----------:|----------:|------:|-------:|-------:|----------:|------------:|
| MembersOfEachObject | 24,715.1 ns | 173.24 ns | 162.05 ns | 1.000 | 1.2207 | 0.2441 |   64552 B |        1.00 |
| MembersByPaths      |  1,148.8 ns |  29.10 ns |  27.22 ns | 0.046 | 0.0820 |      - |    4160 B |        0.06 |
| ItemFromList        | 19,155.1 ns | 171.58 ns | 168.51 ns | 0.775 | 1.3733 | 0.1831 |   70166 B |        1.09 |
| ItemByIndex         |    765.1 ns |   7.41 ns |   7.28 ns | 0.031 | 0.0505 |      - |    2560 B |        0.04 |
| ItemByKey           |  3,125.3 ns |  32.14 ns |  31.57 ns | 0.126 | 0.2327 |      - |   11760 B |        0.18 |
| Parse               |    109.0 ns |   0.46 ns |   0.45 ns | 0.004 | 0.0144 |      - |     728 B |        0.01 |

## TypeHierarchyBenchmark

```

BenchmarkDotNet v0.15.8, Linux CachyOS
AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
.NET SDK 10.0.301
  [Host]     : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.9 (10.0.9, 10.0.926.27113), X64 RyuJIT x86-64-v4


```

| Method                       | Type                  |         Mean |        Error |       StdDev |    Ratio |  RatioSD |       Gen0 | Allocated | Alloc Ratio |
|------------------------------|-----------------------|-------------:|-------------:|-------------:|---------:|---------:|-----------:|----------:|------------:|
| **ListWithDynamicGrowth**    | **ArgumentException** | **36.67 ns** | **0.373 ns** | **0.349 ns** | **1.00** | **0.01** | **0.0017** |  **88 B** |    **1.00** |
| StackBasedReversal           | ArgumentException     |     58.55 ns |     0.484 ns |     0.453 ns |     1.60 |     0.02 |     0.0035 |     176 B |        2.00 |
| ListWithPreallocatedCapacity | ArgumentException     |     55.08 ns |     0.227 ns |     0.212 ns |     1.50 |     0.01 |     0.0017 |      88 B |        1.00 |
|                              |                       |              |              |              |          |          |            |           |             |
| **ListWithDynamicGrowth**    | **List&lt;Int32&gt;** | **21.49 ns** | **0.252 ns** | **0.235 ns** | **1.00** | **0.02** | **0.0017** |  **88 B** |    **1.00** |
| StackBasedReversal           | List&lt;Int32&gt;     |     37.67 ns |     0.621 ns |     0.581 ns |     1.75 |     0.03 |     0.0035 |     176 B |        2.00 |
| ListWithPreallocatedCapacity | List&lt;Int32&gt;     |     27.61 ns |     0.102 ns |     0.090 ns |     1.28 |     0.01 |     0.0014 |      72 B |        0.82 |
|                              |                       |              |              |              |          |          |            |           |             |
| **ListWithDynamicGrowth**    | **String**            | **22.21 ns** | **0.396 ns** | **0.371 ns** | **1.00** | **0.02** | **0.0017** |  **88 B** |    **1.00** |
| StackBasedReversal           | String                |     43.28 ns |     0.167 ns |     0.140 ns |     1.95 |     0.03 |     0.0035 |     176 B |        2.00 |
| ListWithPreallocatedCapacity | String                |     27.01 ns |     0.291 ns |     0.272 ns |     1.22 |     0.02 |     0.0014 |      72 B |        0.82 |