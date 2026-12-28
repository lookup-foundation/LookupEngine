using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for the names and the members of a type that all decompositions share.
/// </summary>
public sealed class TypeMetadataTests
{
#if NET
    [Test]
    [NotInParallel(nameof(Decompose_ObjectOfCollectibleAssembly_AllowsUnload))]
    public async Task Decompose_ObjectOfCollectibleAssembly_AllowsUnload()
    {
        // Act
        var assembly = DecomposeCollectibleObject();
        for (var i = 0; assembly.IsAlive && i < 20; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        // Assert
        await Assert.That(assembly.IsAlive).IsFalse();
    }
#endif

    [Test]
    public async Task Decompose_SameTypeWithOtherOptions_ReturnsMembersOfOptions()
    {
        // Arrange
        var value = new SharedMembers();
        var publicOptions = new DecomposeOptions();
        var privateOptions = new DecomposeOptions { IncludePrivateMembers = true };
        var staticOptions = new DecomposeOptions { IncludeStaticMembers = true };
        var fieldOptions = new DecomposeOptions { IncludeFields = true };

        // Act
        var publicNames = GetNames(value, publicOptions);
        var privateNames = GetNames(value, privateOptions);
        var staticNames = GetNames(value, staticOptions);
        var fieldNames = GetNames(value, fieldOptions);
        var typeNames = GetNames(typeof(SharedMembers), publicOptions);
        var repeatedPublicNames = GetNames(value, publicOptions);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(publicNames).IsEquivalentTo([nameof(SharedMembers.PublicText)]);
            await Assert.That(privateNames).IsEquivalentTo([nameof(SharedMembers.PublicText), "PrivateText"]);
            await Assert.That(staticNames).IsEquivalentTo([nameof(SharedMembers.PublicText), nameof(SharedMembers.StaticText)]);
            await Assert.That(fieldNames).IsEquivalentTo([nameof(SharedMembers.PublicText), nameof(SharedMembers.Field)]);
            await Assert.That(typeNames).IsEquivalentTo([nameof(SharedMembers.StaticText)]);
            await Assert.That(repeatedPublicNames).IsEquivalentTo(publicNames);
        }
    }

    [Test]
    public async Task Decompose_SameTypeWithOtherOptionsConcurrently_ReturnsMembersOfOptions()
    {
        // Arrange
        var value = new ConcurrentMembers();
        var options = new[]
        {
            new DecomposeOptions(),
            new DecomposeOptions { IncludePrivateMembers = true },
            new DecomposeOptions { IncludeStaticMembers = true },
            new DecomposeOptions { IncludePrivateMembers = true, IncludeStaticMembers = true }
        };

        // Act
        var results = new string[1000][];
        Parallel.For(0, results.Length, index => results[index] = GetNames(value, options[index % options.Length]));

        // Assert
        string[][] expectedNames =
        [
            ["PublicText"],
            ["PublicText", "PrivateText"],
            ["PublicText", "StaticText"],
            ["PublicText", "PrivateText", "StaticText"]
        ];

        for (var i = 0; i < results.Length; i++)
        {
            await Assert.That(results[i]).IsEquivalentTo(expectedNames[i % options.Length]);
        }
    }

    [Test]
    public async Task Decompose_AfterGarbageCollection_ReturnsSameMembers()
    {
        // Arrange
        var value = new SharedMembers();
        var options = new DecomposeOptions { IncludePrivateMembers = true, IncludeStaticMembers = true };
        var names = GetNames(value, options);

        // Act
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var repeatedNames = GetNames(value, options);

        // Assert
        await Assert.That(repeatedNames).IsEquivalentTo(names, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Decompose_ConditionChangesParameters_DoesNotChangeOtherDecompositions()
    {
        // Arrange
        var changingOptions = new DecomposeOptions
        {
            Descriptors = new DescriptorMapBuilder()
                .Add<SharedMethods>(static _ => new ParameterChangingDescriptor())
                .Build()
        };

        // Act
        _ = LookupComposer.Decompose(new SharedMethods(), changingOptions);
        var result = LookupComposer.Decompose(new SharedMethods(), new DecomposeOptions { IncludeUnsupported = true });

        // Assert
        await Assert.That(result.Members.Single().Name).IsEqualTo("Resize (Int32)");
    }

    [Test]
    public async Task Decompose_FieldOfUnavailableType_ReturnsOtherMembers()
    {
        // Arrange
        var value = CreateObjectWithUnavailableFieldType();

        // Act
        var result = LookupComposer.Decompose(value, new DecomposeOptions { IncludeFields = true });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Single(static member => member.Name == "Unavailable").State).IsEqualTo(MemberState.Failed);
            await Assert.That(result.Members.Single(static member => member.Name == "Available").State).IsEqualTo(MemberState.Evaluated);
        }
    }

    private static string[] GetNames(object value, DecomposeOptions options)
    {
        return LookupComposer.DecomposeMembers(value, options)
            .Select(static member => member.Name)
            .ToArray();
    }

    private static object CreateObjectWithUnavailableFieldType()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("UnavailableMembers"), AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("UnavailableMembers");
        var unavailableType = module.DefineType("UnavailableType", TypeAttributes.Public);
        var typeBuilder = module.DefineType("PartialType", TypeAttributes.Public);
        typeBuilder.DefineField("Unavailable", unavailableType, FieldAttributes.Public);
        typeBuilder.DefineField("Available", typeof(int), FieldAttributes.Public);

        return Activator.CreateInstance(typeBuilder.CreateType())!;
    }

#if NET
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference DecomposeCollectibleObject()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("CollectibleMembers"), AssemblyBuilderAccess.RunAndCollect);
        var typeBuilder = assembly.DefineDynamicModule("CollectibleMembers").DefineType("CollectibleType", TypeAttributes.Public);
        typeBuilder.DefineField("Self", typeBuilder, FieldAttributes.Public);
        typeBuilder.DefineField("Others", typeof(List<>).MakeGenericType(typeBuilder), FieldAttributes.Public);
        var type = typeBuilder.CreateType();

        var value = Activator.CreateInstance(type)!;
        type.GetField("Self")!.SetValue(value, value);
        type.GetField("Others")!.SetValue(value, Activator.CreateInstance(typeof(List<>).MakeGenericType(type)));

        var result = LookupComposer.Decompose(value, new DecomposeOptions { IncludeFields = true });
        if (result.Members.Count != 2 || result.Members.Exists(static member => member.State != MemberState.Evaluated))
        {
            throw new InvalidOperationException("The result must contain the fields of the collectible object.");
        }

        return new WeakReference(type.Assembly);
    }
#endif
}

[PublicAPI]
file sealed class SharedMembers
{
    public readonly int Field = 1;
    public static string StaticText => "Static";
    public string PublicText => "Public";
    private string PrivateText => "Private";
}

[PublicAPI]
file sealed class ConcurrentMembers
{
    public static string StaticText => "Static";
    public string PublicText => "Public";
    private string PrivateText => "Private";
}

[PublicAPI]
file sealed class SharedMethods
{
    public void Resize(int size)
    {
    }
}

file sealed class ParameterChangingDescriptor : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(SharedMethods.Resize)).When(static parameters =>
        {
            parameters[0] = null!;
            return true;
        }).Disable();
    }
}
