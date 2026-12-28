using System.Reflection;
using System.Reflection.Emit;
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
// | Method               |       Mean |    Error |   StdDev | Ratio |   Gen0 |   Gen1 |   Gen2 | Allocated | Alloc Ratio |
// |----------------------|-----------:|---------:|---------:|------:|-------:|-------:|-------:|----------:|------------:|
// | ObjectsOfOneType     | 1,985.0 ns | 10.56 ns |  8.82 ns |  1.00 | 0.1367 | 0.0039 |      - |   6.84 KB |        1.00 |
// | MemberListsOfOneType |   724.5 ns |  7.18 ns |  6.72 ns |  0.37 | 0.1211 | 0.0020 |      - |   5.98 KB |        0.87 |
// | ObjectsOfManyTypes   | 4,077.8 ns | 13.81 ns | 12.92 ns |  2.05 | 0.1465 | 0.0732 | 0.0098 |   7.22 KB |        1.06 |

/// <summary>
///     Measures the decomposition of many objects of one type and of one object of each of many types.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class TypeReuseBenchmark
{
    private const int ObjectCount = 1000;
    private const int TypeCount = 100;
    private const int PropertyCount = 20;

    private static readonly DecomposeOptions DefaultOptions = new();
    private static readonly DecomposeOptions DeferredOptions = new() { DeferEvaluation = true };

    private object[] _objectsOfOneType = null!;
    private object[] _objectsOfManyTypes = null!;

    [GlobalSetup]
    public void Setup()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("LookupEngine.Samples"), AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("LookupEngine.Samples");
        var types = Enumerable.Range(0, TypeCount).Select(index => CreateType(module, index)).ToArray();

        _objectsOfOneType = Enumerable.Range(0, ObjectCount).Select(_ => Activator.CreateInstance(types[0])!).ToArray();
        _objectsOfManyTypes = types.Select(static type => Activator.CreateInstance(type)!).ToArray();
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = ObjectCount)]
    public DecomposedObject? ObjectsOfOneType()
    {
        return DecomposeAll(_objectsOfOneType, DefaultOptions);
    }

    [Benchmark(OperationsPerInvoke = ObjectCount)]
    public DecomposedObject? MemberListsOfOneType()
    {
        return DecomposeAll(_objectsOfOneType, DeferredOptions);
    }

    [Benchmark(OperationsPerInvoke = TypeCount)]
    public DecomposedObject? ObjectsOfManyTypes()
    {
        return DecomposeAll(_objectsOfManyTypes, DefaultOptions);
    }

    private static DecomposedObject? DecomposeAll(object[] values, DecomposeOptions options)
    {
        DecomposedObject? result = null;
        foreach (var value in values)
        {
            result = LookupComposer.Decompose(value, options);
        }

        return result;
    }

    private static Type CreateType(ModuleBuilder module, int index)
    {
        var type = module.DefineType($"LookupEngine.Samples.Sample{index}", TypeAttributes.Public);
        for (var i = 0; i < PropertyCount; i++)
        {
            var isNumber = i % 2 == 0;
            var propertyType = isNumber ? typeof(int) : typeof(string);
            var getter = type.DefineMethod($"get_Property{i}", MethodAttributes.Public | MethodAttributes.SpecialName, propertyType, parameterTypes: null);
            var generator = getter.GetILGenerator();
            if (isNumber)
            {
                generator.Emit(OpCodes.Ldc_I4, i);
            }
            else
            {
                generator.Emit(OpCodes.Ldstr, "Sample");
            }

            generator.Emit(OpCodes.Ret);
            type.DefineProperty($"Property{i}", PropertyAttributes.None, propertyType, parameterTypes: null).SetGetMethod(getter);
        }

        return type.CreateType();
    }
}
