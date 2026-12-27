using System.Reflection;
using System.Text.Json;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for <see cref="DecomposedMember.MemberInfo" />: the reflection data of each kind of member.
/// </summary>
public sealed class MemberInfoTests
{
    [Test]
    public async Task Decompose_PropertyWithNullValue_ReturnsDeclaredType()
    {
        // Act
        var result = LookupComposer.Decompose(new DescribedMembers());

        // Assert
        var member = result.Members.Single(member => member.Name == nameof(DescribedMembers.Text));
        using (Assert.Multiple())
        {
            await Assert.That(member.Value.RawValue).IsNull();
            await Assert.That(member.MemberInfo).IsEqualTo(typeof(DescribedMembers).GetProperty(nameof(DescribedMembers.Text)));
            await Assert.That((member.MemberInfo as PropertyInfo)?.PropertyType).IsEqualTo(typeof(string));
        }
    }

    [Test]
    public async Task Decompose_PropertiesWithAndWithoutSetter_ReturnsSetter()
    {
        // Act
        var result = LookupComposer.Decompose(new DescribedMembers());

        // Assert
        var writableMember = result.Members.Single(member => member.Name == nameof(DescribedMembers.Text));
        var readOnlyMember = result.Members.Single(member => member.Name == nameof(DescribedMembers.ReadOnlyText));
        using (Assert.Multiple())
        {
            await Assert.That((writableMember.MemberInfo as PropertyInfo)?.CanWrite).IsTrue();
            await Assert.That((readOnlyMember.MemberInfo as PropertyInfo)?.CanWrite).IsFalse();
        }
    }

    [Test]
    [Arguments(nameof(DescribedMembers.Field), MemberTypes.Field, MemberEvaluationPolicy.Evaluated)]
    [Arguments(nameof(DescribedMembers.Changed), MemberTypes.Event, MemberEvaluationPolicy.Evaluated)]
    [Arguments(nameof(DescribedMembers.Create), MemberTypes.Method, MemberEvaluationPolicy.Evaluated)]
    [Arguments(nameof(DescribedMembers.DeferredMethod), MemberTypes.Method, MemberEvaluationPolicy.Deferred)]
    [Arguments(nameof(DescribedMembers.DisabledMethod), MemberTypes.Method, MemberEvaluationPolicy.Disabled)]
    public async Task Decompose_MemberKind_ReturnsMemberOfType(string name, MemberTypes memberType, MemberEvaluationPolicy policy)
    {
        // Arrange
        var options = new DecomposeOptions
        {
            IncludeFields = true,
            IncludeEvents = true,
            EvaluationPolicy = MethodEvaluationPolicy.All,
            Descriptors = CreateDescriptors()
        };

        // Act
        var result = LookupComposer.Decompose(new DescribedMembers(), options);

        // Assert
        var member = result.Members.Single(member => member.Name.StartsWith(name, StringComparison.Ordinal));
        using (Assert.Multiple())
        {
            await Assert.That(member.EvaluationPolicy).IsEqualTo(policy);
            await Assert.That(member.MemberInfo).IsEqualTo(typeof(DescribedMembers).GetMember(name, memberType, BindingFlags.Public | BindingFlags.Instance).Single());
        }
    }

    [Test]
    public async Task Decompose_UnsupportedMethod_ReturnsParameters()
    {
        // Arrange
        var options = new DecomposeOptions { IncludeUnsupported = true };

        // Act
        var result = LookupComposer.Decompose(new DescribedMembers(), options);

        // Assert
        var member = result.Members.Single(member => member.EvaluationPolicy == MemberEvaluationPolicy.Unsupported);
        var parameters = (member.MemberInfo as MethodInfo)?.GetParameters();
        await Assert.That(parameters?.Select(parameter => parameter.ParameterType)).IsEquivalentTo([typeof(int)]);
    }

    [Test]
    public async Task Decompose_StaticMember_ReturnsMemberOfType()
    {
        // Act
        var result = LookupComposer.Decompose(typeof(DescribedMembers));

        // Assert
        var member = result.Members.Single(member => member.Name == nameof(DescribedMembers.StaticText));
        await Assert.That(member.MemberInfo).IsEqualTo(typeof(DescribedMembers).GetProperty(nameof(DescribedMembers.StaticText)));
    }

    [Test]
    public async Task Decompose_Extension_ReturnsNull()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            EnableExtensions = true,
            IncludeUnsupported = true,
            Descriptors = CreateDescriptors()
        };

        // Act
        var result = LookupComposer.Decompose(new DescribedMembers(), options);

        // Assert
        var extensions = result.Members.Where(member => member.MemberAttributes.HasFlag(MemberAttributes.Extension)).ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(extensions).Count().IsEqualTo(3);
            await Assert.That(extensions.Select(member => member.MemberInfo)).All(static memberInfo => memberInfo is null);
        }
    }

    [Test]
    public async Task Decompose_CollectionItem_ReturnsNull()
    {
        // Act
        var result = LookupComposer.Decompose(new List<int> { 1 });

        // Assert
        var item = result.Members.Single(member => member.Name == "List<Int32>[0]");
        await Assert.That(item.MemberInfo).IsNull();
    }

    [Test]
    public async Task Evaluate_DeferredMember_DoesNotReplaceMemberInfo()
    {
        // Arrange
        var options = new DecomposeOptions { Descriptors = CreateDescriptors() };
        var result = LookupComposer.Decompose(new DescribedMembers(), options);
        var member = result.Members.Single(member => member.Name == nameof(DescribedMembers.DeferredMethod));
        var memberInfo = member.MemberInfo;

        // Act
        member.Evaluate();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(memberInfo).IsNotNull();
            await Assert.That(member.MemberInfo).IsSameReferenceAs(memberInfo);
        }
    }

    [Test]
    public async Task Serialize_DecomposedObject_WritesNoReflectionData()
    {
        // Arrange
        var options = new DecomposeOptions
        {
            IncludeFields = true,
            IncludeEvents = true,
            IncludeUnsupported = true
        };

        var result = LookupComposer.Decompose(new DescribedMembers(), options);

        // Act
        var json = JsonSerializer.Serialize(result);

        // Assert
        using var document = JsonDocument.Parse(json);
        var members = document.RootElement.GetProperty(nameof(DecomposedObject.Members)).EnumerateArray().ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(members).Count().IsEqualTo(result.Members.Count);
            await Assert.That(members).All(static member => !member.TryGetProperty(nameof(DecomposedMember.MemberInfo), out _));
        }
    }

    private static DescriptorMap CreateDescriptors()
    {
        return new DescriptorMapBuilder()
            .Add<DescribedMembers>(static _ => new DescribedMembersDescriptor())
            .Build();
    }
}

[PublicAPI]
file sealed class DescribedMembers
{
    public readonly int Field = 1;

    public static string? StaticText => null;
    public string? Text { get; set; }
    public string? ReadOnlyText => null;

    public event EventHandler? Changed;

    public object Create()
    {
        Changed?.Invoke(this, EventArgs.Empty);
        return new object();
    }

    public int DeferredMethod()
    {
        return 1;
    }

    public int DisabledMethod()
    {
        return 1;
    }

    public int MethodWithParameter(int value)
    {
        return value;
    }
}

file sealed class DescribedMembersDescriptor : Descriptor, IDescriptorConfigurator
{
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(DescribedMembers.DeferredMethod)).Defer();
        configuration.Member(nameof(DescribedMembers.DisabledMethod)).Disable();
        configuration.Extension("Evaluated").Register(() => 1);
        configuration.Extension("Deferred").Defer(() => 1);
        configuration.Extension("Disabled").Disable();
    }
}
