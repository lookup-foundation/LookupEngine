using System.Collections;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Descriptors;
using LookupEngine.Options;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for the decomposition of the members that a <see cref="MemberPath" /> selects.
/// </summary>
public sealed class MemberPathDecompositionTests
{
    private static readonly DecomposeOptions BuildingOptions = new()
    {
        EnableExtensions = true,
        Descriptors = DescriptorMap.Combine(new DescriptorMapBuilder()
            .Add<Building>(static value => new BuildingDescriptor(value))
            .Add<Layer>(static value => new LayerDescriptor(value))
            .Build(), SystemDescriptors.Default)
    };

    [Test]
    public async Task DecomposeMembers_ThreePathsOfHundredProperties_RunsThreeGetters()
    {
        // Arrange
        var value = CountedObject.Create(propertyCount: 100);

        // Act
        var members = Decompose(value, ["Property42", "Property7", "Property99"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Name)).IsEquivalentTo(["Property42", "Property7", "Property99"], CollectionOrdering.Matching);
            await Assert.That(members.All(static member => member.State == MemberState.Evaluated)).IsTrue();
            await Assert.That(value.GetGetterCalls()).IsEqualTo(3);
        }
    }

    [Test]
    public async Task DecomposeMembers_PathsWithSameBeginning_RunSharedMembersOnce()
    {
        // Arrange
        var building = new Building();

        // Act
        var members = Decompose(building, ["GetLayers()[0].Name", "Owner.Name", "GetLayers[1].Name", "GetLayers().Count", "GetLayers()['Glass'].Name", "GetLayers()"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Take(5).Select(static member => member.Value.RawValue!)).IsEquivalentTo(new object[] { "Brick", "Ann", "Glass", 4, "Glass" }, CollectionOrdering.Matching);
            await Assert.That(members[5].Value.RawValue).IsTypeOf<List<Layer>>();
            await Assert.That(building.Calls).IsEquivalentTo(["GetLayers", "Owner"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task DecomposeMembers_SecondStepReturnsNull_ResultNamesStep()
    {
        // Act
        var members = Decompose(new Building(), ["Owner.Address.City", "Owner.Address.GetZone()[0].Name", "Owner.Address", "Owner.Name"]);

        // Assert
        using (Assert.Multiple())
        {
            foreach (var member in members.Take(2))
            {
                await Assert.That(member.Name).IsEqualTo("Address");
                await Assert.That(member.Value.RawValue).IsTypeOf<InvalidOperationException>();
                await Assert.That(member.Value.Name).IsEqualTo("The step 'Owner.Address' returned null");
                await Assert.That(member.Evaluate).ThrowsExactly<InvalidOperationException>();
            }

            await Assert.That(members[2].Name).IsEqualTo("Address");
            await Assert.That(members[2].Value.RawValue).IsNull();
            await Assert.That(members[3].Value.RawValue).IsEqualTo("Ann");
        }
    }

    [Test]
    public async Task DecomposeMembers_ItemsWithSameName_SelectsFirst()
    {
        // Act
        var members = Decompose(new Building(), ["GetLayers()['Brick'].Width"]);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsEqualTo(100);
    }

    [Test]
    public async Task DecomposeMembers_DisabledMember_ReturnsDisabledStateWithoutCall()
    {
        // Arrange
        var building = new Building();

        // Act
        var members = Decompose(building, ["Delete", "Delete().Length", "DisabledExtension", "Owner.Name"], BuildingOptions);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].State).IsEqualTo(MemberState.Disabled);
            await Assert.That(members[0].Value.RawValue).IsNull();
            await Assert.That(members[1].State).IsEqualTo(MemberState.Disabled);
            await Assert.That(members[1].Value.Name).IsEqualTo("The step 'Delete' has the state Disabled");
            await Assert.That(members[2].Value.RawValue).IsTypeOf<MissingMemberException>();
            await Assert.That(members[3].Value.RawValue).IsEqualTo("Ann");
            await Assert.That(building.Calls).IsEquivalentTo(["Owner"]);
        }
    }

    [Test]
    public async Task DecomposeMembers_DisabledExtensionWithIncludeUnsupported_ReturnsDisabledState()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            EnableExtensions = true,
            IncludeUnsupported = true,
            Descriptors = BuildingOptions.Descriptors
        };

        // Act
        var members = Decompose(new Building(), ["DisabledExtension", "DisabledExtension.Length"], options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].State).IsEqualTo(MemberState.Disabled);
            await Assert.That(members[1].Value.Name).IsEqualTo("The step 'DisabledExtension' has the state Disabled");
        }
    }

    [Test]
    public async Task DecomposeMembers_VoidMethod_CallsMethodAndReturnsVoidType()
    {
        // Arrange
        var connection = new Connection();

        // Act
        var members = Decompose(connection, ["Close()"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(connection.Calls).IsEquivalentTo([nameof(Connection.Close)]);
            await Assert.That(members[0].State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(members[0].Value.RawValue).IsNull();
            await Assert.That(members[0].Value.TypeName).IsEqualTo("Void");
        }
    }

    [Test]
    public async Task DecomposeMembers_VoidMethodThatThrows_ReturnsException()
    {
        // Arrange
        var connection = new Connection();

        // Act
        var members = Decompose(connection, ["Abort()", "Close()"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].State).IsEqualTo(MemberState.Failed);
            await Assert.That(members[0].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[1].Value.TypeName).IsEqualTo("Void");
            await Assert.That(connection.Calls).IsEquivalentTo([nameof(Connection.Abort), nameof(Connection.Close)], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task DecomposeMembers_DisabledVoidMethod_ReturnsDisabledStateWithoutCall()
    {
        // Arrange
        var connection = new Connection();
        var options = new DecomposeOptions
        {
            Descriptors = new DescriptorMapBuilder()
                .Add<Connection>(static _ => new ConnectionDescriptor())
                .Build()
        };

        // Act
        var members = Decompose(connection, ["Close()"], options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(connection.Calls).IsEmpty();
            await Assert.That(members[0].State).IsEqualTo(MemberState.Disabled);
            await Assert.That(members[0].Value.RawValue).IsNull();
        }
    }

    [Test]
    [Arguments("Missing", "Missing", "Missing")]
    [Arguments("Owner.Missing.Name", "Missing", "Owner.Missing")]
    [Arguments("owner", "owner", "owner")]
    [Arguments("Own*", "Own*", "Own*")]
    [Arguments("Changed", "Changed", "Changed")]
    [Arguments("get_Owner", "get_Owner", "get_Owner")]
    [Arguments("GetLayer", "GetLayer", "GetLayer")]
    [Arguments("GetLayers()[9].Name", "[9]", "GetLayers[9]")]
    [Arguments("GetLayers()['Wood'].Name", "[\"Wood\"]", "GetLayers[\"Wood\"]")]
    [Arguments("Owner[0]", "[0]", "Owner[0]")]
    public async Task DecomposeMembers_UnknownStep_ReturnsMissingMemberException(string path, string name, string step)
    {
        // Act
        var members = Decompose(new Building(), [path, "Owner.Name"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Name).IsEqualTo(name);
            await Assert.That(members[0].Value.RawValue).IsTypeOf<MissingMemberException>();
            await Assert.That(members[0].Value.Name).StartsWith($"The step '{step}' doesn't exist in the type ");
            await Assert.That(members[1].Value.RawValue).IsEqualTo("Ann");
        }
    }

    [Test]
    public async Task DecomposeMembers_MemberThrows_ReturnsItsException()
    {
        // Act
        var members = Decompose(new Building(), ["Broken", "Broken.Message", "BrokenExtension.Message", "Owner.Name"], BuildingOptions);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsTypeOf<NotSupportedException>();
            await Assert.That(members[1].Name).IsEqualTo("Broken");
            await Assert.That(members[1].Value.RawValue).IsTypeOf<NotSupportedException>();
            await Assert.That(members[2].Name).IsEqualTo("BrokenExtension");
            await Assert.That(members[2].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[3].Value.RawValue).IsEqualTo("Ann");
        }
    }

    [Test]
    public async Task DecomposeMembers_MemberReturnsException_ReadsItsMembers()
    {
        // Arrange
        var exception = new InvalidOperationException("Outer", new TimeoutException("Inner"));

        // Act
        var members = Decompose(exception, ["InnerException.Message"]);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsEqualTo("Inner");
    }

    [Test]
    public async Task DecomposeMembers_KeyIsAlias_SelectsItem()
    {
        // Arrange
        var building = new Building();

        // Act
        var members = Decompose(building, ["GetLayers()['layer-3'].Width", "GetLayers()['LAYER-3'].Width"], BuildingOptions);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsEqualTo(300);
            await Assert.That(members[1].Value.RawValue).IsTypeOf<MissingMemberException>();
        }
    }

    [Test]
    [Arguments("[2]", 0)]
    [Arguments("['Brick']", 0)]
    [Arguments("['layer-1']", 1)]
    [Arguments("['Glass']", 1)]
    [Arguments("['layer-3']", 3)]
    public async Task DecomposeMembers_ItemStep_ReadsAliasesUntilFirstMatch(string path, int expectedReads)
    {
        // Arrange
        var layers = new Building().GetLayers();

        // Act
        _ = Decompose(layers, [path], BuildingOptions);

        // Assert
        await Assert.That(layers.Sum(static layer => layer.AliasReads)).IsEqualTo(expectedReads);
    }

    [Test]
    public async Task DecomposeMembers_KeyIsVariantDescription_SelectsVariant()
    {
        // Act
        var members = Decompose(new Building(), ["GetHeight['Roof']", "GetHeight()[0]", "GetArea['Total']", "GetArea()['Living']", "GetArea()"], BuildingOptions);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsEqualTo(12);
            await Assert.That(members[0].Value.Description).IsEqualTo("Roof");
            await Assert.That(members[1].Value.RawValue).IsEqualTo(10);
            await Assert.That(members[2].Value.RawValue).IsEqualTo(80);
            await Assert.That(members[3].Value.RawValue).IsTypeOf<MissingMemberException>();
            await Assert.That(members[4].Value.RawValue).IsEqualTo(80);
        }
    }

    [Test]
    [Arguments("['Sunday']", "Monday")]
    [Arguments("['Monday']", "Tuesday")]
    public async Task DecomposeMembers_KeyIsNameOfOtherValue_SelectsVariantByItsDescription(string path, string expectedValue)
    {
        // Arrange
        var variants = Variants.Values<string>(2).Add("Monday", "Sunday").Add("Tuesday", "Monday");

        // Act
        var members = Decompose(variants, [path]);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsEqualTo(expectedValue);
    }

    [Test]
    [Arguments("['Glass']")]
    [Arguments("['layer-2']")]
    public async Task DecomposeMembers_KeyIsNameOrAliasOfDescribedVariant_ReturnsMissingMemberException(string path)
    {
        // Arrange
        var layers = new Building().GetLayers();
        var variants = Variants.Values<Layer>(2).Add(layers[0], "Outside").Add(layers[1], "Inside");

        // Act
        var members = Decompose(variants, [path], BuildingOptions);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsTypeOf<MissingMemberException>();
    }

    [Test]
    [Arguments("['Glass']")]
    [Arguments("['layer-2']")]
    public async Task DecomposeMembers_VariantHasNoDescription_SelectsVariantByNameOrAlias(string path)
    {
        // Arrange
        var layers = new Building().GetLayers();
        var variants = Variants.Values<Layer>(2).Add(layers[0]).Add(layers[1]);

        // Act
        var members = Decompose(variants, [path], BuildingOptions);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsSameReferenceAs(layers[1]);
    }

    [Test]
    [Arguments("FrontWall['Front']")]
    [Arguments("FrontExtension['Front']")]
    [Arguments("BrokenWall['Front']")]
    public async Task DecomposeMembers_ValueOfVariantHasDescription_SelectsVariantByItsDescription(string path)
    {
        // Arrange
        var options = new DecomposeOptions
        {
            EnableExtensions = true,
            Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, new DescriptorMapBuilder()
                .Add<Facade>(static _ => new FacadeDescriptor())
                .Add<Wall>(static wall => new WallDescriptor(wall))
                .Build())
        };

        // Act
        var members = Decompose(new Facade(), [path], options);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsTypeOf<Wall>();
    }

    [Test]
    public async Task DecomposeMembers_KeyIsDescriptionOfValue_ReturnsMissingMemberException()
    {
        // Arrange
        var options = new DecomposeOptions { Descriptors = new DescriptorMapBuilder().Add<Wall>(static wall => new WallDescriptor(wall)).Build() };

        // Act
        var members = Decompose(new Facade(), ["FrontWall['Brick wall']"], options);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsTypeOf<MissingMemberException>();
    }

    [Test]
    public async Task DecomposeMembers_DeferredMember_ReturnsValue()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            EnableExtensions = true,
            DeferEvaluation = true,
            Descriptors = BuildingOptions.Descriptors
        };

        // Act
        var members = Decompose(new Building(), ["GetLayers()[0].Name", "DeferredExtension", "GetOwner().Name"], options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Value.RawValue!)).IsEquivalentTo(new object[] { "Brick", "Deferred", "Ann" }, CollectionOrdering.Matching);
            await Assert.That(members.All(static member => member.State == MemberState.Evaluated)).IsTrue();
        }
    }

    [Test]
    public async Task DecomposeMembers_OptionsExcludeMember_ReturnsMissingMemberException()
    {
        // Arrange
        string[] paths = ["Field", "Secret", "Count", "Extension", "StaticExtension"];
        var options = new DecomposeOptions
        {
            IncludeFields = true,
            IncludePrivateMembers = true,
            IncludeStaticMembers = true,
            EnableExtensions = true,
            Descriptors = BuildingOptions.Descriptors
        };

        // Act
        var excludedMembers = Decompose(new Building(), paths, new DecomposeOptions { Descriptors = BuildingOptions.Descriptors });
        var includedMembers = Decompose(new Building(), paths, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(excludedMembers.All(static member => member.Value.RawValue is MissingMemberException)).IsTrue();
            await Assert.That(includedMembers.Select(static member => member.Value.RawValue!)).IsEquivalentTo(new object[] { 1, 2, 3, "Extension", "Static" }, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task DecomposeMembers_EachListedMember_ReturnsSameMember()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            IncludeFields = true,
            IncludeStaticMembers = true,
            EnableExtensions = true,
            EvaluationPolicy = MethodEvaluationPolicy.All,
            Descriptors = DescriptorMap.Combine(new DescriptorMapBuilder()
                .Add<IPlace>(static _ => new PlaceDescriptor())
                .Build(), SystemDescriptors.Default)
        };
        var city = new City();
        var list = LookupComposer.DecomposeMembers(city, options);

        // Act
        var members = Decompose(city, list.Select(static member => member.Name), options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(list.Select(static member => member.Name)).Contains("Extension").And.Contains(nameof(Place.Code)).And.Contains(nameof(City.Mayor));
            await Assert.That(members.Select(DescribeMember)).IsEquivalentTo(list.Select(DescribeMember), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task DecomposeMembers_ItemStep_ReturnsSameMemberAsList()
    {
        // Arrange
        var layers = new Building().GetLayers();
        var list = LookupComposer.DecomposeMembers(layers, BuildingOptions);

        // Act
        var members = Decompose(layers, ["[1]", "['Glass']"], BuildingOptions);

        // Assert
        var item = list.Single(static member => member.Name.EndsWith("[1]"));
        using (Assert.Multiple())
        {
            await Assert.That(DescribeMember(members[0])).IsEqualTo(DescribeMember(item));
            await Assert.That(members[1]).IsSameReferenceAs(members[0]);
        }
    }

    [Test]
    public async Task DecomposeMembers_HiddenMember_SelectsMostDerivedType()
    {
        // Arrange
        var town = new Town();

        // Act
        var members = Decompose(town, ["Size", "Code"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsEqualTo("Small");
            await Assert.That(members[0].DeclaringTypeName).IsEqualTo(typeof(Town).Name);
            await Assert.That(members[1].DeclaringTypeName).IsEqualTo(typeof(Place).Name);
        }
    }

    [Test]
    public async Task DecomposeMembers_Overloads_SelectsMethodWithoutParameters()
    {
        // Act
        var members = Decompose(new Building(), ["Find", "GetNumber"], BuildingOptions);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsEqualTo("Found");
            await Assert.That(members[1].Name).IsEqualTo("GetNumber (Int32)");
            await Assert.That(members[1].Value.RawValue).IsEqualTo(7);
        }
    }

    [Test]
    public async Task DecomposeMembers_Type_ReadsStaticMembers()
    {
        // Act
        var members = Decompose(typeof(Building), ["Count", "Owner"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsEqualTo(3);
            await Assert.That(members[1].Value.RawValue).IsTypeOf<MissingMemberException>();
        }
    }

    [Test]
    public async Task DecomposeMembers_NullObject_ReturnsExceptionForEachPath()
    {
        // Act
        var members = Decompose(null, ["Owner.Name", "[0]"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Name)).IsEquivalentTo(["Owner", "[0]"], CollectionOrdering.Matching);
            await Assert.That(members.All(static member => member.Value.RawValue is InvalidOperationException)).IsTrue();
        }
    }

    [Test]
    public async Task DecomposeMembers_NullPath_ThrowsBeforeAnyMemberRuns()
    {
        // Arrange
        var building = new Building();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(() => LookupComposer.DecomposeMembers(building, [MemberPath.Parse("Owner"), null!])).ThrowsExactly<ArgumentNullException>();
            await Assert.That(() => LookupComposer.DecomposeMembers(building, (IReadOnlyList<MemberPath>)null!)).ThrowsExactly<ArgumentNullException>();
            await Assert.That(building.Calls).IsEmpty();
            await Assert.That(LookupComposer.DecomposeMembers(building, [])).IsEmpty();
        }
    }

    [Test]
    [Timeout(10_000)]
    public async Task DecomposeMembers_EndlessCollection_ReadsItemsUpToSelected(CancellationToken cancellationToken)
    {
        // Arrange
        var collection = new EndlessCollection();

        // Act
        var members = Decompose(collection, ["[2]", "['1']"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Value.RawValue!)).IsEquivalentTo(new object[] { 2, 1 }, CollectionOrdering.Matching);
            await Assert.That(collection.ReadItems).IsEqualTo(3);
        }
    }

    [Test]
    [Timeout(10_000)]
    [Arguments(50)]
    [Arguments(0)]
    public async Task DecomposeMembers_IndexPastMaxItems_SelectsItem(int maxItems, CancellationToken cancellationToken)
    {
        // Arrange
        var collection = new EndlessCollection();

        // Act
        var members = Decompose(collection, ["[60]"], new DecomposeOptions { MaxItems = maxItems });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsEqualTo(60);
            await Assert.That(collection.ReadItems).IsEqualTo(61);
        }
    }

    [Test]
    [Timeout(10_000)]
    [Arguments(50)]
    [Arguments(0)]
    public async Task DecomposeMembers_KeyPastMaxItems_EndsSearchAtLimit(int maxItems, CancellationToken cancellationToken)
    {
        // Arrange
        var collection = new EndlessCollection();

        // Act
        var members = Decompose(collection, ["['60']"], new DecomposeOptions { MaxItems = maxItems });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsTypeOf<MissingMemberException>();
            await Assert.That(members[0].Value.Name).IsEqualTo($"The first {maxItems} items don't contain the key of the step '[\"60\"]'");
            await Assert.That(collection.ReadItems).IsEqualTo(maxItems);
        }
    }

    [Test]
    [Timeout(10_000)]
    public async Task DecomposeMembers_KeyAndIndexPastMaxItems_SelectsOnlyIndex(CancellationToken cancellationToken)
    {
        // Arrange
        var collection = new EndlessCollection();

        // Act
        var members = Decompose(collection, ["['55']", "[60]", "['49']"], new DecomposeOptions { MaxItems = 50 });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsTypeOf<MissingMemberException>();
            await Assert.That(members[1].Value.RawValue).IsEqualTo(60);
            await Assert.That(members[2].Value.RawValue).IsEqualTo(49);
        }
    }

    [Test]
    public async Task DecomposeMembers_KeyInCollectionBelowMaxItems_ReturnsMissingStep()
    {
        // Act
        var members = Decompose(new List<int> { 1, 2, 3 }, ["['4']", "[3]"], new DecomposeOptions { MaxItems = 50 });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.Name).IsEqualTo("The step '[\"4\"]' doesn't exist in the type 'List<Int32>'");
            await Assert.That(members[1].Value.Name).IsEqualTo("The step '[3]' doesn't exist in the type 'List<Int32>'");
        }
    }

    [Test]
    public async Task DecomposeMembers_CollectionThrows_ReturnsExceptionForRemainingItems()
    {
        // Act
        var members = Decompose(new BrokenCollection(), ["[0]", "[1]", nameof(BrokenCollection.Size)]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsEqualTo("First");
            await Assert.That(members[1].Name).IsEqualTo("[1]");
            await Assert.That(members[1].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[2].Value.RawValue).IsEqualTo(5);
        }
    }

    [Test]
    public async Task Evaluate_SelectedMember_RefreshesValue()
    {
        // Arrange
        var building = new Building();
        var member = Decompose(building, ["Owner.Name"])[0];
        building.Person.Name = "Bob";

        // Act
        member.Evaluate();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Value.RawValue).IsEqualTo("Bob");
            await Assert.That(building.Calls).IsEquivalentTo(["Owner"]);
        }
    }

    [Test]
    public async Task DecomposeMembers_RedirectedValue_ReadsMembersOfNewObject()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            EnableRedirection = true,
            Descriptors = DescriptorMap.Combine(new DescriptorMapBuilder()
                .Add<PersonId>(static _ => new PersonIdDescriptor())
                .Build(), SystemDescriptors.Default)
        };

        // Act
        var members = Decompose(new Building(), ["OwnerId.Name"], options);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsEqualTo("Redirected");
    }

    [Test]
    public async Task DecomposeMembers_WithContext_PassesContextToEachObject()
    {
        // Arrange
        var options = new DecomposeOptions<PathTestContext>
        {
            Context = new PathTestContext { Version = 27 },
            EnableExtensions = true,
            Descriptors = DescriptorMap.Combine(new DescriptorMapBuilder()
                .Add<Person>(static _ => new ContextDescriptor())
                .Build(), SystemDescriptors.Default)
        };

        // Act
        var members = LookupComposer.DecomposeMembers(new Building(), [MemberPath.Parse("Owner.Version")], options);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsEqualTo(27);
    }

    private static List<DecomposedMember> Decompose(object? value, IEnumerable<string> paths, DecomposeOptions? options = null)
    {
        return LookupComposer.DecomposeMembers(value, paths.Select(MemberPath.Parse).ToArray(), options);
    }

    private static (string Name, object? Value, string DeclaringTypeName, string DeclaringTypeFullName, int Depth, MemberAttributes Attributes, object? MemberInfo) DescribeMember(DecomposedMember member)
    {
        return (member.Name, member.Value.RawValue, member.DeclaringTypeName, member.DeclaringTypeFullName, member.Depth, member.MemberAttributes, member.MemberInfo);
    }
}

[PublicAPI]
file sealed class Building
{
    public readonly int Field = 1;
    internal readonly List<string> Calls = [];
    internal readonly Person Person = new() { Name = "Ann" };

    public static int Count => 3;

    public Person Owner
    {
        get
        {
            Calls.Add(nameof(Owner));
            return Person;
        }
    }

    public PersonId OwnerId { get; } = new();
    public string Broken => throw new NotSupportedException("Broken");
    private int Secret => 2;

    public event EventHandler? Changed;

    public Person GetOwner()
    {
        return Person;
    }

    public List<Layer> GetLayers()
    {
        Calls.Add(nameof(GetLayers));
        return
        [
            new Layer { Name = "Brick", Width = 100, Id = "layer-1" },
            new Layer { Name = "Glass", Width = 200, Id = "layer-2" },
            new Layer { Name = "Steel", Width = 300, Id = "layer-3" },
            new Layer { Name = "Brick", Width = 400, Id = "layer-4" }
        ];
    }

    public Layer GetLayer(int index)
    {
        return GetLayers()[index];
    }

    public string Find(string name)
    {
        return name;
    }

    public string Find()
    {
        return "Found";
    }

    public int GetNumber(int value)
    {
        return value;
    }

    public int GetHeight(string place)
    {
        return place.Length;
    }

    public int GetArea(string place)
    {
        return place.Length;
    }

    public string Delete()
    {
        Calls.Add(nameof(Delete));
        Changed?.Invoke(this, EventArgs.Empty);
        return "Deleted";
    }
}

[PublicAPI]
file sealed class Person
{
    public string Name { get; set; } = string.Empty;
    public Address? Address { get; set; }
}

file sealed class PersonId;

[PublicAPI]
file sealed class Address
{
    public string City { get; set; } = string.Empty;
}

[PublicAPI]
file sealed class Layer
{
    public required string Name { get; init; }
    public required int Width { get; init; }
    internal required string Id { get; init; }
    internal int AliasReads { get; set; }

    public override string ToString()
    {
        return Name;
    }
}

[PublicAPI]
file sealed class Connection
{
    internal readonly List<string> Calls = [];

    public void Close()
    {
        Calls.Add(nameof(Close));
    }

    public void Abort()
    {
        Calls.Add(nameof(Abort));
        throw new TimeoutException();
    }
}

file sealed class ConnectionDescriptor : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Connection.Close)).Disable();
    }
}

file sealed class BuildingDescriptor(Building value) : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Building.Delete)).Disable();
        configuration.Member(nameof(Building.GetOwner)).Defer();
        configuration.Member(nameof(Building.GetNumber)).Resolve(() => value.GetNumber(7));
        configuration.Member(nameof(Building.Find)).When(static parameters => parameters.Length == 1).Resolve(static () => "Resolved");
        configuration.Member(nameof(Building.GetHeight)).Resolve(static () => Variants.Values<int>(2).Add(10, "Wall").Add(12, "Roof"));
        configuration.Member(nameof(Building.GetArea)).Resolve(static () => Variants.Values<int>(1).Add(80, "Total"));
        configuration.Extension("Extension").Register(static () => "Extension");
        configuration.Extension("StaticExtension").AsStatic().Register(static () => "Static");
        configuration.Extension("DeferredExtension").Defer(static () => "Deferred");
        configuration.Extension("DisabledExtension").Disable();
        configuration.Extension("BrokenExtension").Register(static object? () => throw new TimeoutException());
    }
}

file sealed class LayerDescriptor : Descriptor
{
    private readonly Layer _layer;

    public LayerDescriptor(Layer layer)
    {
        _layer = layer;
        Name = layer.Name;
    }

    public override IReadOnlyList<string> Aliases
    {
        get
        {
            _layer.AliasReads++;
            return [_layer.Id];
        }
    }
}

[PublicAPI]
file sealed class Facade
{
    public Wall FrontWall { get; } = new();
    public Wall? BrokenWall => null;
}

[PublicAPI]
file sealed class Wall
{
    public bool IsBroken { get; init; }
}

file sealed class FacadeDescriptor : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Facade.FrontWall)).Resolve(static () => Variants.Value(new Wall(), "Front"));
        configuration.Member(nameof(Facade.BrokenWall)).Resolve(static () => Variants.Value(new Wall { IsBroken = true }, "Front"));
        configuration.Extension("FrontExtension").Register(static () => Variants.Value(new Wall(), "Front"));
    }
}

file sealed class WallDescriptor : Descriptor
{
    public WallDescriptor(Wall wall)
    {
        Description = wall.IsBroken ? throw new TimeoutException() : "Brick wall";
    }
}

file sealed class PersonIdDescriptor : Descriptor, IDescriptorRedirector
{
    public bool TryRedirect(string target, out object result)
    {
        result = new Person { Name = "Redirected" };
        return true;
    }
}

file interface IPlace;

[PublicAPI]
file class Place : IPlace
{
    public string Code => "Place";
    public int Size => 10;
}

[PublicAPI]
file sealed class City : Place
{
    public readonly int Field = 1;
    public static int Total => 2;
    public string Mayor => "Ann";

    public string GetRegion()
    {
        return "North";
    }
}

[PublicAPI]
file sealed class Town : Place
{
    public new string Size => "Small";
}

file sealed class PlaceDescriptor : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Extension("Extension").Register(static () => "Extension");
    }
}

file sealed class PathTestContext
{
    public required int Version { get; init; }
}

file sealed class ContextDescriptor : Descriptor, IDescriptorConfigurator<PathTestContext>
{
    public void Configure(IMemberConfigurator<PathTestContext> configuration)
    {
        configuration.Extension("Version").Register(static context => context.Version);
    }
}

file sealed class EndlessCollection : IEnumerable
{
    internal int ReadItems { get; private set; }

    public IEnumerator GetEnumerator()
    {
        for (var i = 0; i < int.MaxValue; i++)
        {
            ReadItems++;
            yield return i;
        }
    }
}

[PublicAPI]
file sealed class BrokenCollection : IEnumerable
{
    public int Size => 5;

    public IEnumerator GetEnumerator()
    {
        yield return "First";
        throw new TimeoutException();
    }
}
