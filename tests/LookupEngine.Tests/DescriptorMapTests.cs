using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Descriptors;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for <see cref="DescriptorMap" /> and <see cref="DescriptorMapBuilder" />: the registration, the merge of sets, and the search order.
/// </summary>
public sealed class DescriptorMapTests
{
    [Test]
    public async Task Combine_SetsDescribeSameType_UsesLaterSet()
    {
        // Arrange
        var firstMap = new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("First")).Build();
        var secondMap = new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("Second")).Build();

        // Act
        var firstOrder = DescriptorMap.Combine(firstMap, secondMap).GetDescriptor(new Shape());
        var secondOrder = DescriptorMap.Combine(secondMap, firstMap).GetDescriptor(new Shape());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstOrder!.Name).IsEqualTo("Second");
            await Assert.That(secondOrder!.Name).IsEqualTo("First");
        }
    }

    [Test]
    public async Task Combine_SetsDescribeDifferentTypes_KeepsAllDescriptors()
    {
        // Arrange
        var shapes = new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("Shape")).Build();
        var circles = new DescriptorMapBuilder().Add<Circle>(static _ => new NamedDescriptor("Circle")).Build();

        // Act
        var map = DescriptorMap.Combine(circles, shapes);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(new Circle())!.Name).IsEqualTo("Circle");
            await Assert.That(map.GetDescriptor(new Shape())!.Name).IsEqualTo("Shape");
        }
    }

    [Test]
    public async Task Combine_NoSets_ReturnsEmptySet()
    {
        // Act
        var map = DescriptorMap.Combine();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(new Shape())).IsNull();
            await Assert.That(map.GetDescriptor(null)).IsNull();
        }
    }

    [Test]
    public async Task Combine_NullArguments_Throws()
    {
        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(static () => DescriptorMap.Combine(null!)).ThrowsExactly<ArgumentNullException>();
            await Assert.That(static () => DescriptorMap.Combine(SystemDescriptors.Default, null!)).ThrowsExactly<ArgumentException>();
        }
    }

    [Test]
    public async Task Add_NullFactory_Throws()
    {
        // Arrange
        var builder = new DescriptorMapBuilder();

        // Assert
        await Assert.That(() => builder.Add<Shape>(null!)).ThrowsExactly<ArgumentNullException>();
    }

    [Test]
    public async Task Add_TypeIsRegistered_Throws()
    {
        // Arrange
        var builder = new DescriptorMapBuilder()
            .Add<Shape>(static _ => new NamedDescriptor("Shape"))
            .Add<int>(static _ => new NamedDescriptor("Integer"));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(() => builder.Add<Shape>(static _ => new NamedDescriptor("Other"))).ThrowsExactly<ArgumentException>();
            await Assert.That(() => builder.Add<int?>(static _ => new NamedDescriptor("Other"))).ThrowsExactly<ArgumentException>();
            await Assert.That(builder.Build().GetDescriptor(new Shape())!.Name).IsEqualTo("Shape");
        }
    }

    [Test]
    public async Task Build_LaterRegistration_DoesNotChangeBuiltSet()
    {
        // Arrange
        var builder = new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("Shape"));
        var map = builder.Build();

        // Act
        builder.Add<Circle>(static _ => new NamedDescriptor("Circle"));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(new Circle())!.Name).IsEqualTo("Shape");
            await Assert.That(builder.Build().GetDescriptor(new Circle())!.Name).IsEqualTo("Circle");
        }
    }

    [Test]
    public async Task GetDescriptor_ReversedRegistrations_ReturnsSameDescriptors()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<object?>(static _ => new NamedDescriptor("Object"))
            .Add<Shape>(static _ => new NamedDescriptor("Shape"))
            .Add<Circle>(static _ => new NamedDescriptor("Circle"))
            .Add<IFirstContract>(static _ => new NamedDescriptor("First"))
            .Add<ISecondContract>(static _ => new NamedDescriptor("Second"))
            .Add<IEnumerable>(static _ => new NamedDescriptor("Collection"))
            .Build();

        var reversedMap = new DescriptorMapBuilder()
            .Add<IEnumerable>(static _ => new NamedDescriptor("Collection"))
            .Add<ISecondContract>(static _ => new NamedDescriptor("Second"))
            .Add<IFirstContract>(static _ => new NamedDescriptor("First"))
            .Add<Circle>(static _ => new NamedDescriptor("Circle"))
            .Add<Shape>(static _ => new NamedDescriptor("Shape"))
            .Add<object?>(static _ => new NamedDescriptor("Object"))
            .Build();

        object[] values = [new Shape(), new Circle(), new SmallCircle(), new ShapeCollection(), new TwoContracts(), new List<int>(), 1];

        // Act
        var names = values.Select(value => map.GetDescriptor(value)!.Name!);
        var reversedNames = values.Select(value => reversedMap.GetDescriptor(value)!.Name!);

        // Assert
        using (Assert.Multiple())
        {
            string[] expectedNames = ["Shape", "Circle", "Circle", "Collection", "First", "Collection", "Object"];
            await Assert.That(names).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
            await Assert.That(reversedNames).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task GetDescriptor_DerivedType_UsesNearestBaseType()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<Shape>(static _ => new NamedDescriptor("Shape"))
            .Add<Circle>(static _ => new NamedDescriptor("Circle"))
            .Add<IFirstContract>(static _ => new NamedDescriptor("First"))
            .Build();

        // Act
        var descriptor = map.GetDescriptor(new SmallCircle());

        // Assert
        await Assert.That(descriptor!.Name).IsEqualTo("Circle");
    }

    [Test]
    public async Task GetDescriptor_CollectionOfDescribedBaseType_UsesCollectionDescriptor()
    {
        // Arrange
        var map = DescriptorMap.Combine(
            SystemDescriptors.Default,
            new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("Shape")).Build());

        // Act
        var descriptor = map.GetDescriptor(new ShapeCollection());

        // Assert
        await Assert.That(descriptor).IsTypeOf<EnumerableDescriptor>();
    }

    [Test]
    public async Task GetDescriptor_DescribedCollection_UsesOwnDescriptorForItAndItsDerivedTypes()
    {
        // Arrange
        var map = DescriptorMap.Combine(
            SystemDescriptors.Default,
            new DescriptorMapBuilder()
                .Add<Shape>(static _ => new NamedDescriptor("Shape"))
                .Add<ShapeCollection>(static _ => new NamedDescriptor("Shapes"))
                .Build());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(new ShapeCollection())!.Name).IsEqualTo("Shapes");
            await Assert.That(map.GetDescriptor(new SortedShapeCollection())!.Name).IsEqualTo("Shapes");
        }
    }

    [Test]
    public async Task GetDescriptor_SeveralCollectionInterfaces_UsesMostSpecificInterface()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<IEnumerable>(static _ => new NamedDescriptor("Collection"))
            .Add<IDictionary>(static _ => new NamedDescriptor("Dictionary"))
            .Add<IEnumerable<object>>(static _ => new NamedDescriptor("Objects"))
            .Add<IDisposable>(static _ => new NamedDescriptor("Disposable"))
            .Build();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(new Dictionary<int, int>())!.Name).IsEqualTo("Dictionary");
            await Assert.That(map.GetDescriptor(new List<string>())!.Name).IsEqualTo("Objects").Because("a sequence of strings is a sequence of objects");
            await Assert.That(map.GetDescriptor(new List<int>())!.Name).IsEqualTo("Collection");
            await Assert.That(map.GetDescriptor(new DisposableCollection())!.Name).IsEqualTo("Collection");
        }
    }

    [Test]
    public async Task GetDescriptor_InterfaceExtendsOther_UsesMostSpecificInterface()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<IFirstContract>(static _ => new NamedDescriptor("First"))
            .Add<IZeroContract>(static _ => new NamedDescriptor("Zero"))
            .Build();

        // Act
        var descriptor = map.GetDescriptor(new ZeroContract());

        // Assert
        await Assert.That(descriptor!.Name).IsEqualTo("Zero");
    }

    [Test]
    public async Task GetDescriptor_UnrelatedInterfaces_UsesFirstNameInOrdinalOrder()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<ISecondContract>(static _ => new NamedDescriptor("Second"))
            .Add<IFirstContract>(static _ => new NamedDescriptor("First"))
            .Build();

        // Act
        var descriptor = map.GetDescriptor(new TwoContracts());

        // Assert
        await Assert.That(descriptor!.Name).IsEqualTo("First");
    }

    [Test]
    public async Task GetDescriptor_NullValue_UsesOnlyObjectDescriptor()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<object?>(static value => new NamedDescriptor(value is null ? "Null" : "Object"))
            .Add<Shape>(static _ => new NamedDescriptor("Shape"))
            .Build();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(null)!.Name).IsEqualTo("Null");
            await Assert.That(map.GetDescriptor(null, typeof(Shape))!.Name).IsEqualTo("Null");
            await Assert.That(map.GetDescriptor(null, typeof(Math))!.Name).IsEqualTo("Null");
            await Assert.That(map.GetDescriptor(null, typeof(List<>))!.Name).IsEqualTo("Null");
        }
    }

    [Test]
    public async Task GetDescriptor_ValueTypes_UsesExactTypeOrBaseType()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<int>(static value => new NamedDescriptor($"Integer {value}"))
            .Add<double?>(static value => new NamedDescriptor($"Double {value}"))
            .Add<DayOfWeek>(static value => new NamedDescriptor($"Day {value}"))
            .Add<Enum>(static value => new NamedDescriptor($"Enumeration {value}"))
            .Add<ValueType>(static _ => new NamedDescriptor("Value"))
            .Build();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(1)!.Name).IsEqualTo("Integer 1");
            await Assert.That(map.GetDescriptor(2d)!.Name).IsEqualTo("Double 2");
            await Assert.That(map.GetDescriptor(DayOfWeek.Friday)!.Name).IsEqualTo("Day Friday");
            await Assert.That(map.GetDescriptor(ConsoleColor.Red)!.Name).IsEqualTo("Enumeration Red");
            await Assert.That(map.GetDescriptor(Guid.Empty)!.Name).IsEqualTo("Value");
        }
    }

    [Test]
    public async Task GetDescriptor_DeclaredType_NeverUsesBaseType()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<object?>(static _ => new NamedDescriptor("Object"))
            .Add<Shape>(static _ => new NamedDescriptor("Shape"))
            .Build();

        var value = new SmallCircle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(value, typeof(SmallCircle))!.Name).IsEqualTo("Object");
            await Assert.That(map.GetDescriptor(value, typeof(Circle))!.Name).IsEqualTo("Object");
            await Assert.That(map.GetDescriptor(value, typeof(Shape))!.Name).IsEqualTo("Shape");
            await Assert.That(map.GetDescriptor(value, typeof(object))!.Name).IsEqualTo("Object");
            await Assert.That(map.GetDescriptor(value)!.Name).IsEqualTo("Shape");
        }
    }

    [Test]
    public async Task GetDescriptor_DeclaredType_UsesOnlyInterfacesOfDeclaredType()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<IFirstContract>(static _ => new NamedDescriptor("First"))
            .Add<IEnumerable>(static _ => new NamedDescriptor("Collection"))
            .Build();

        var value = new ContractShapeCollection();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(value, typeof(ContractShapeCollection))!.Name).IsEqualTo("Collection");
            await Assert.That(map.GetDescriptor(value, typeof(ShapeCollection))!.Name).IsEqualTo("Collection");
            await Assert.That(map.GetDescriptor(value, typeof(Shape))).IsNull();
            await Assert.That(map.GetDescriptor(value, typeof(IFirstContract))!.Name).IsEqualTo("First");
        }
    }

    [Test]
    public async Task GetDescriptor_ValueOfOtherType_Throws()
    {
        // Arrange
        var map = new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("Shape")).Build();

        // Assert
        await Assert.That(() => map.GetDescriptor("Text", typeof(Shape))).ThrowsExactly<ArgumentException>();
    }

    [Test]
    public async Task GetDescriptor_RepeatedLookupInSetOf120Types_AllocatesOnlyDescriptor()
    {
        // Arrange
        const int typeCount = 120;
        const int lookupCount = 1_000;

        var values = new List<object>(typeCount);
        var map = AddNestedMarkers<int>(new DescriptorMapBuilder(), values, typeCount).Build();
        object derivedValue = new DerivedMarker();

        // Act
        MeasureLookups();
        var (lookupBytes, descriptorBytes) = MeasureLookups();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(values.Select(static value => value.GetType()).Distinct().Count()).IsEqualTo(typeCount);
            await Assert.That(descriptorBytes).IsGreaterThan(0);
            await Assert.That(lookupBytes).IsEqualTo(descriptorBytes);
        }

        return;

        (long LookupBytes, long DescriptorBytes) MeasureLookups()
        {
            var start = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < lookupCount; i++)
            {
                GC.KeepAlive(map.GetDescriptor(values[i % typeCount]));
                GC.KeepAlive(map.GetDescriptor(derivedValue));
            }

            var lookupEnd = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < lookupCount; i++)
            {
                GC.KeepAlive(new NamedDescriptor("Marker"));
                GC.KeepAlive(new NamedDescriptor("Marker"));
            }

            var descriptorEnd = GC.GetAllocatedBytesForCurrentThread();
            return (lookupEnd - start, descriptorEnd - lookupEnd);
        }
    }

    [Test]
    public async Task GetDescriptor_ConcurrentLookups_ReturnsMatchingDescriptors()
    {
        // Arrange
        const int typeCount = 120;

        var values = new List<object>(typeCount);
        var map = AddNestedMarkers<int>(new DescriptorMapBuilder(), values, typeCount).Build();
        var mismatches = 0;

        // Act
        Parallel.For(0, typeCount * 100, index =>
        {
            var value = values[index % typeCount];
            var descriptor = (NamedDescriptor)map.GetDescriptor(value)!;
            if (!ReferenceEquals(descriptor.Value, value))
            {
                Interlocked.Increment(ref mismatches);
            }
        });

        // Assert
        await Assert.That(mismatches).IsEqualTo(0);
    }

    [Test]
    [NotInParallel(nameof(GetDescriptor_TypeOfCollectibleAssembly_AllowsUnload))]
    public async Task GetDescriptor_TypeOfCollectibleAssembly_AllowsUnload()
    {
        // Arrange
        var map = new DescriptorMapBuilder()
            .Add<object?>(static value => new ObjectDescriptor(value))
            .Build();

        // Act
        var assembly = DescribeCollectibleObject(map);
        for (var i = 0; assembly.IsAlive && i < 20; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        // Assert
        await Assert.That(assembly.IsAlive).IsFalse();
    }

    [Test]
    public async Task Default_SystemTypes_ReturnsSystemDescriptors()
    {
        // Arrange
        var map = SystemDescriptors.Default;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(map.GetDescriptor(true)).IsTypeOf<BooleanDescriptor>();
            await Assert.That(map.GetDescriptor("Text")).IsTypeOf<StringDescriptor>();
            await Assert.That(map.GetDescriptor(new List<int>())).IsTypeOf<EnumerableDescriptor>();
            await Assert.That(map.GetDescriptor(new ArgumentException())).IsTypeOf<ExceptionDescriptor>();
            await Assert.That(map.GetDescriptor(1)).IsNull();
            await Assert.That(map.GetDescriptor(null)).IsNull();
        }
    }

    [Test]
    public async Task Decompose_CombinedSets_DescribesObjectWithLaterSet()
    {
        // Arrange
        var packageDescriptors = new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("Package")).Build();
        var applicationDescriptors = new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("Application")).Build();
        var options = new DecomposeOptions
        {
            Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, packageDescriptors, applicationDescriptors)
        };

        // Act
        var result = LookupComposer.Decompose(new Shape(), options);

        // Assert
        await Assert.That(result.Name).IsEqualTo("Application");
    }

    [Test]
    public async Task Decompose_CollectionOfDescribedBaseType_ReturnsItems()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            Descriptors = DescriptorMap.Combine(
                SystemDescriptors.Default,
                new DescriptorMapBuilder().Add<Shape>(static _ => new NamedDescriptor("Shape")).Build())
        };

        // Act
        var result = LookupComposer.Decompose(new ShapeCollection(), options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Descriptor).IsAssignableTo<IDescriptorEnumerator>();
            await Assert.That(result.Members.Select(static member => member.Value.RawValue).OfType<Shape>().Count()).IsEqualTo(ShapeCollection.ItemCount);
        }
    }

    [Test]
    public async Task Decompose_SetWithoutMatch_UsesObjectDescriptor()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            Descriptors = DescriptorMap.Combine()
        };

        // Act
        var instanceResult = LookupComposer.Decompose(1, options);
        var staticResult = LookupComposer.Decompose(typeof(DateTime), options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(instanceResult.Descriptor).IsTypeOf<ObjectDescriptor>();
            await Assert.That(staticResult.Descriptor).IsTypeOf<ObjectDescriptor>();
            await Assert.That(staticResult.Members).IsNotEmpty();
        }
    }

    [Test]
    public async Task Decompose_InterfaceDescriptor_ConfiguresEveryLevelAndAddsExtensionOnce()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            EnableExtensions = true,
            IncludeUnsupported = true,
            Descriptors = new DescriptorMapBuilder()
                .Add<IDisposable>(static _ => new DisposableDescriptor())
                .Build()
        };

        // Act
        var result = LookupComposer.Decompose(new DerivedResource(), options);

        // Assert
        using (Assert.Multiple())
        {
            var disposeMembers = result.Members.Where(static member => member.Name == nameof(IDisposable.Dispose)).ToList();
            await Assert.That(disposeMembers).Count().IsEqualTo(2);
            await Assert.That(disposeMembers).All(static member => member.EvaluationPolicy == MemberEvaluationPolicy.Disabled);

            var extension = result.Members.Single(static member => member.Name == "Released");
            await Assert.That(extension.DeclaringTypeName).IsEqualTo(disposeMembers[0].DeclaringTypeName).Because("the base type is the first level that implements the interface");
        }
    }

    [Test]
    public async Task Decompose_ObjectDescriptor_AddsEveryExtensionOnce()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            EnableExtensions = true,
            Descriptors = new DescriptorMapBuilder()
                .Add<object?>(static _ => new RepeatedExtensionDescriptor())
                .Build()
        };

        // Act
        var result = LookupComposer.Decompose(new SmallCircle(), options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Count(static member => member.Name == "Single")).IsEqualTo(1);
            await Assert.That(result.Members.Count(static member => member.Name == "Repeated")).IsEqualTo(2).Because("the descriptor registers both extensions at one level");
        }
    }

    [Test]
    public async Task Descriptors_Null_Throws()
    {
        // Assert
        await Assert.That(static () => new DecomposeOptions { Descriptors = null! }).ThrowsExactly<ArgumentNullException>();
    }

    private static DescriptorMapBuilder AddNestedMarkers<T>(DescriptorMapBuilder builder, List<object> values, int count)
    {
        if (count == 0)
        {
            return builder;
        }

        values.Add(new Marker<T>());
        builder.Add<Marker<T>>(static value => new NamedDescriptor("Marker") { Value = value });

        return AddNestedMarkers<Marker<T>>(builder, values, count - 1);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference DescribeCollectibleObject(DescriptorMap map)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("CollectibleAssembly"), AssemblyBuilderAccess.RunAndCollect);
        var type = assembly.DefineDynamicModule("CollectibleModule").DefineType("CollectibleType", TypeAttributes.Public).CreateType();
        var value = Activator.CreateInstance(type)!;

        if (map.GetDescriptor(value) is not ObjectDescriptor || map.GetDescriptor(value, type) is not ObjectDescriptor)
        {
            throw new InvalidOperationException("The set must describe the collectible object.");
        }

        return new WeakReference(type.Assembly);
    }
}

file class Shape;

file class Circle : Shape;

file sealed class SmallCircle : Circle, IFirstContract;

file class ShapeCollection : Shape, IEnumerable
{
    public const int ItemCount = 3;

    public IEnumerator GetEnumerator()
    {
        for (var i = 0; i < ItemCount; i++)
        {
            yield return new Shape();
        }
    }
}

file sealed class SortedShapeCollection : ShapeCollection;

file sealed class ContractShapeCollection : ShapeCollection, IFirstContract;

file sealed class DisposableCollection : IEnumerable, IDisposable
{
    public IEnumerator GetEnumerator()
    {
        return Array.Empty<object>().GetEnumerator();
    }

    public void Dispose()
    {
    }
}

file interface IFirstContract;

file interface ISecondContract;

file interface IZeroContract : IFirstContract;

file sealed class ZeroContract : IZeroContract;

file sealed class TwoContracts : IFirstContract, ISecondContract;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
file class Marker<T>;

file sealed class DerivedMarker : Marker<int>;

[PublicAPI]
file class Resource : IDisposable
{
    public virtual void Dispose()
    {
    }
}

[PublicAPI]
file sealed class DerivedResource : Resource
{
    public override void Dispose()
    {
    }
}

file sealed class NamedDescriptor : Descriptor
{
    public NamedDescriptor(string name)
    {
        Name = name;
    }

    public object? Value { get; init; }
}

file sealed class DisposableDescriptor : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(IDisposable.Dispose)).Disable();
        configuration.Extension("Released").Register(static () => false);
    }
}

file sealed class RepeatedExtensionDescriptor : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Extension("Single").Register(static () => 1);
        configuration.Extension("Repeated").Register(static () => 1);
        configuration.Extension("Repeated").Register(static () => 2);
    }
}
