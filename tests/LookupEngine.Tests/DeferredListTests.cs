using System.Text.Json;
using System.Text.Json.Serialization;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Options;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for <see cref="DecomposeOptions.DeferEvaluation" />: the list of members that no call has evaluated.
/// </summary>
public sealed class DeferredListTests
{
    [Test]
    public async Task DecomposeMembers_ObjectOfManyProperties_RunsNoGetter()
    {
        // Arrange
        const int propertyCount = 100;

        var value = CountedObject.Create(propertyCount);
        var options = new DecomposeOptions { DeferEvaluation = true };

        // Act
        var members = LookupComposer.DecomposeMembers(value, options);

        // Assert
        var properties = members.Where(static member => member.MemberAttributes.HasFlag(MemberAttributes.Property)).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(value.GetGetterCalls()).IsEqualTo(0);
            await Assert.That(properties).Count().IsEqualTo(propertyCount);
            await Assert.That(properties).All(static member => member is { EvaluationPolicy: MemberEvaluationPolicy.Pending, Value.TypeName: nameof(Int32) });
        }
    }

    [Test]
    public async Task Evaluate_MemberOfDeferredList_RunsOnlyThisMember()
    {
        // Arrange
        var value = CountedObject.Create(propertyCount: 100);
        var options = new DecomposeOptions { DeferEvaluation = true };
        var members = LookupComposer.DecomposeMembers(value, options);
        var evaluatedMember = members.Single(static member => member.Name == "Property42");

        // Act
        evaluatedMember.Evaluate();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value.GetGetterCalls()).IsEqualTo(1);
            await Assert.That(evaluatedMember.Value.RawValue).IsEqualTo(1);
            await Assert.That(members.Where(static member => member.EvaluationPolicy == MemberEvaluationPolicy.Evaluated)).IsEquivalentTo([evaluatedMember]);
        }
    }

    [Test]
    public async Task DecomposeMembers_ObjectWhoseTextReadsProperties_RunsNoGetter()
    {
        // Arrange
        var value = new RecordObject();
        var options = new DecomposeOptions { DeferEvaluation = true };

        // Act
        var members = LookupComposer.DecomposeMembers(value, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members).Contains(static member => member.Name == nameof(RecordObject.Counted));
            await Assert.That(value.Calls.Count).IsEqualTo(0);
        }
    }

    [Test]
    [Arguments(nameof(DescribedObject.Field), MemberEvaluationPolicy.Evaluated, MemberEvaluationPolicy.Pending)]
    [Arguments(nameof(DescribedObject.Property), MemberEvaluationPolicy.Evaluated, MemberEvaluationPolicy.Pending)]
    [Arguments(nameof(DescribedObject.ResolvedProperty), MemberEvaluationPolicy.Evaluated, MemberEvaluationPolicy.Pending)]
    [Arguments(nameof(DescribedObject.DeferredProperty), MemberEvaluationPolicy.Deferred, MemberEvaluationPolicy.Deferred)]
    [Arguments(nameof(DescribedObject.Method), MemberEvaluationPolicy.Evaluated, MemberEvaluationPolicy.Pending)]
    [Arguments(nameof(DescribedObject.EvaluatedMethod), MemberEvaluationPolicy.Evaluated, MemberEvaluationPolicy.Pending)]
    [Arguments(nameof(DescribedObject.MethodOutsidePolicy), MemberEvaluationPolicy.Deferred, MemberEvaluationPolicy.Deferred)]
    [Arguments(nameof(DescribedObject.DeferredMethod), MemberEvaluationPolicy.Deferred, MemberEvaluationPolicy.Deferred)]
    [Arguments(nameof(DescribedObject.DisabledMethod), MemberEvaluationPolicy.Disabled, MemberEvaluationPolicy.Disabled)]
    [Arguments("MethodWithParameter (Int32)", MemberEvaluationPolicy.Unsupported, MemberEvaluationPolicy.Unsupported)]
    [Arguments("Extension", MemberEvaluationPolicy.Evaluated, MemberEvaluationPolicy.Pending)]
    [Arguments("DeferredExtension", MemberEvaluationPolicy.Deferred, MemberEvaluationPolicy.Deferred)]
    [Arguments("DisabledExtension", MemberEvaluationPolicy.Disabled, MemberEvaluationPolicy.Disabled)]
    public async Task DecomposeMembers_EveryMemberKind_ReturnsStateOfPolicyAndDescriptor(string name, MemberEvaluationPolicy stateWithoutOption, MemberEvaluationPolicy stateWithOption)
    {
        // Arrange
        var value = new DescribedObject();
        var options = CreateOptions();
        var eagerOptions = CreateOptions();
        eagerOptions.DeferEvaluation = false;

        // Act
        var member = LookupComposer.DecomposeMembers(value, options).Single(candidate => candidate.Name == name);
        var eagerMember = LookupComposer.DecomposeMembers(new DescribedObject(), eagerOptions).Single(candidate => candidate.Name == name);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value.Calls).IsEmpty();
            await Assert.That(member.EvaluationPolicy).IsEqualTo(stateWithOption);
            await Assert.That(eagerMember.EvaluationPolicy).IsEqualTo(stateWithoutOption);
        }
    }

    [Test]
    public async Task Decompose_PendingMember_SerializationRoundTrip()
    {
        // Arrange
        var options = new DecomposeOptions { DeferEvaluation = true };
        var serializerOptions = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };

        // Act
        var result = LookupComposer.Decompose(new RecordObject(), options);
        var json = JsonSerializer.Serialize(result, serializerOptions);
        var deserialized = JsonSerializer.Deserialize<DecomposedObject>(json, serializerOptions);

        // Assert
        var member = deserialized!.Members.Single(static member => member.Name == nameof(RecordObject.Counted));
        using (Assert.Multiple())
        {
            await Assert.That(json).Contains($"\"{nameof(DecomposedMember.EvaluationPolicy)}\":\"Pending\"");
            await Assert.That(JsonSerializer.Serialize(result)).Contains($"\"{nameof(DecomposedMember.EvaluationPolicy)}\":4");
            await Assert.That(member.EvaluationPolicy).IsEqualTo(MemberEvaluationPolicy.Pending);
            await Assert.That(member.Evaluator).IsNull();
        }
    }

    [Test]
    public async Task Evaluate_EveryListedMember_ReturnsValuesOfEagerList()
    {
        // Arrange
        var options = CreateOptions();
        var eagerOptions = CreateOptions();
        eagerOptions.DeferEvaluation = false;

        // Act
        var members = LookupComposer.DecomposeMembers(new DescribedObject(), options);
        foreach (var member in members.Where(static member => member.Evaluator is not null))
        {
            member.Evaluate();
        }

        // Assert
        var eagerMembers = LookupComposer.DecomposeMembers(new DescribedObject(), eagerOptions);
        foreach (var member in eagerMembers.Where(static member => member.EvaluationPolicy == MemberEvaluationPolicy.Deferred))
        {
            member.Evaluate();
        }

        await Assert.That(members.Select(DescribeMember)).IsEquivalentTo(eagerMembers.Select(DescribeMember), CollectionOrdering.Matching);
    }

    [Test]
    public async Task DecomposeMembers_DisabledAndUnsupportedMembers_HaveNoEvaluator()
    {
        // Arrange
        var options = CreateOptions();

        // Act
        var members = LookupComposer.DecomposeMembers(new DescribedObject(), options);

        // Assert
        var disabledMembers = members.Where(static member => member.EvaluationPolicy == MemberEvaluationPolicy.Disabled).ToArray();
        var unsupportedMembers = members.Where(static member => member.EvaluationPolicy == MemberEvaluationPolicy.Unsupported).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(disabledMembers.Select(static member => member.Name)).IsEquivalentTo([nameof(DescribedObject.DisabledMethod), "DisabledExtension"]);
            await Assert.That(unsupportedMembers.Select(static member => member.Name)).IsEquivalentTo([$"{nameof(DescribedObject.MethodWithParameter)} (Int32)"]);
            await Assert.That(disabledMembers.Concat(unsupportedMembers)).All(static member => member.Evaluator is null);
        }
    }

    [Test]
    public async Task DecomposeMembers_Collection_ReturnsItems()
    {
        // Arrange
        var options = new DecomposeOptions { DeferEvaluation = true };

        // Act
        var members = LookupComposer.DecomposeMembers(new List<int> { 10, 20 }, options);

        // Assert
        var items = members.Where(static member => member.DeclaringTypeName == "IEnumerable").ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(items.Select(static member => member.Value.Name)).IsEquivalentTo(["10", "20"], CollectionOrdering.Matching);
            await Assert.That(items).All(static member => member is { EvaluationPolicy: MemberEvaluationPolicy.Evaluated, Evaluator: null });
        }
    }

    [Test]
    public async Task Decompose_StaticType_ListsStaticMembersAsPending()
    {
        // Arrange
        var options = new DecomposeOptions { DeferEvaluation = true };

        // Act
        var result = LookupComposer.Decompose(typeof(DateTime), options);

        // Assert
        var member = result.Members.Single(static member => member.Name == nameof(DateTime.Now));
        await Assert.That(member.EvaluationPolicy).IsEqualTo(MemberEvaluationPolicy.Pending);
    }

    [Test]
    public async Task Evaluate_ExtensionWithContext_ReceivesContext()
    {
        // Arrange
        var options = new DecomposeOptions<ListTestContext>
        {
            DeferEvaluation = true,
            EnableExtensions = true,
            Context = new ListTestContext { Version = 7 },
            Descriptors = new DescriptorMapBuilder()
                .Add<RecordObject>(static _ => new ContextDescriptor())
                .Build()
        };

        // Act
        var members = LookupComposer.DecomposeMembers(new RecordObject(), options);
        var extension = members.Single(static member => member.Name == "Version");
        var policy = extension.EvaluationPolicy;
        extension.Evaluate();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(policy).IsEqualTo(MemberEvaluationPolicy.Pending);
            await Assert.That(extension.Value.RawValue).IsEqualTo(7);
        }
    }

    private static DecomposeOptions CreateOptions()
    {
        return new DecomposeOptions
        {
            DeferEvaluation = true,
            IncludeFields = true,
            IncludeUnsupported = true,
            EnableExtensions = true,
            EvaluationPolicy = new MethodEvaluationPolicy { EvaluatedFilter = static (method, _) => method.Name == nameof(DescribedObject.Method) },
            Descriptors = new DescriptorMapBuilder()
                .Add<DescribedObject>(static value => new DescribedObjectDescriptor(value))
                .Build()
        };
    }

    private static (string Name, object? Value, MemberEvaluationPolicy Policy, int Depth) DescribeMember(DecomposedMember member)
    {
        return (member.Name, member.Value.RawValue, member.EvaluationPolicy, member.Depth);
    }
}

file sealed record RecordObject
{
    public readonly List<string> Calls = [];

    public int Counted
    {
        get
        {
            Calls.Add(nameof(Counted));
            return 1;
        }
    }
}

[PublicAPI]
file sealed class DescribedObject
{
    public readonly int Field = 1;
    internal readonly List<string> Calls = [];

    public int Property => Count(nameof(Property), 2);
    public int ResolvedProperty => Count(nameof(ResolvedProperty), 3);
    public int DeferredProperty => Count(nameof(DeferredProperty), 9);

    public int EvaluatedMethod()
    {
        return Count(nameof(EvaluatedMethod), 4);
    }

    public int Method()
    {
        return Count(nameof(Method), 5);
    }

    public int MethodOutsidePolicy()
    {
        return Count(nameof(MethodOutsidePolicy), 10);
    }

    public int DeferredMethod()
    {
        return Count(nameof(DeferredMethod), 11);
    }

    public int DisabledMethod()
    {
        return Count(nameof(DisabledMethod), 6);
    }

    public int MethodWithParameter(int value)
    {
        return Count(nameof(MethodWithParameter), value);
    }

    internal int Count(string name, int value)
    {
        Calls.Add(name);
        return value;
    }
}

file sealed class DescribedObjectDescriptor(DescribedObject value) : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(DescribedObject.ResolvedProperty)).Resolve(() => value.Count("Resolved", 30));
        configuration.Member(nameof(DescribedObject.EvaluatedMethod)).Evaluate();
        configuration.Member(nameof(DescribedObject.DeferredProperty)).Defer();
        configuration.Member(nameof(DescribedObject.DeferredMethod)).Defer();
        configuration.Member(nameof(DescribedObject.DisabledMethod)).Disable();
        configuration.Extension("Extension").Register(() => value.Count("Extension", 7));
        configuration.Extension("DeferredExtension").Defer(() => value.Count("DeferredExtension", 8));
        configuration.Extension("DisabledExtension").Disable();
    }
}

file sealed class ListTestContext
{
    public required int Version { get; init; }
}

file sealed class ContextDescriptor : Descriptor, IDescriptorConfigurator<ListTestContext>
{
    public void Configure(IMemberConfigurator<ListTestContext> configuration)
    {
        configuration.Extension("Version").Register(static context => context.Version);
    }
}
