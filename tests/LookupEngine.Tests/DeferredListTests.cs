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
            await Assert.That(properties).All(static member => member is { EvaluationPolicy: MemberEvaluationPolicy.Deferred, Value.TypeName: nameof(Int32) });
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
    public async Task DecomposeMembers_EveryMemberKind_DefersMember()
    {
        // Arrange
        var value = new DescribedObject();
        var options = CreateOptions();

        // Act
        var members = LookupComposer.DecomposeMembers(value, options);

        // Assert
        var deferredMembers = members
            .Where(static member => member.EvaluationPolicy == MemberEvaluationPolicy.Deferred)
            .Select(static member => member.Name);

        using (Assert.Multiple())
        {
            await Assert.That(value.Calls).IsEmpty();
            await Assert.That(deferredMembers).IsEquivalentTo([
                nameof(DescribedObject.Field),
                nameof(DescribedObject.Property),
                nameof(DescribedObject.ResolvedProperty),
                nameof(DescribedObject.EvaluatedMethod),
                nameof(DescribedObject.Method),
                "Extension",
                "DeferredExtension"
            ]);
        }
    }

    [Test]
    public async Task Evaluate_EveryDeferredMember_ReturnsValuesOfEagerList()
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
        foreach (var member in eagerMembers.Where(static member => member.Name == "DeferredExtension"))
        {
            member.Evaluate();
        }

        await Assert.That(members.Select(DescribeMember)).IsEquivalentTo(eagerMembers.Select(DescribeMember), CollectionOrdering.Matching);
    }

    [Test]
    public async Task DecomposeMembers_DisabledAndUnsupportedMembers_KeepState()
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
    public async Task Decompose_StaticType_DefersStaticMembers()
    {
        // Arrange
        var options = new DecomposeOptions { DeferEvaluation = true };

        // Act
        var result = LookupComposer.Decompose(typeof(DateTime), options);

        // Assert
        var member = result.Members.Single(static member => member.Name == nameof(DateTime.Now));
        await Assert.That(member.EvaluationPolicy).IsEqualTo(MemberEvaluationPolicy.Deferred);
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
            await Assert.That(policy).IsEqualTo(MemberEvaluationPolicy.Deferred);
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
            EvaluationPolicy = MethodEvaluationPolicy.All,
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

    public int EvaluatedMethod()
    {
        return Count(nameof(EvaluatedMethod), 4);
    }

    public int Method()
    {
        return Count(nameof(Method), 5);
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
