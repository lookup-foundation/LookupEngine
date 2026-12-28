using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Options;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for a descriptor handler that returns <see cref="IVariantsCollection{T}" />.
/// </summary>
public sealed class VariantsHandlerTests
{
    private static readonly DecomposeOptions<int> Options = new()
    {
        Context = 1,
        EnableExtensions = true,
        Descriptors = new DescriptorMapBuilder()
            .Add<Line>(static line => new LineDescriptor(line))
            .Build()
    };

    [Test]
    [Arguments("Lambda")]
    [Arguments("Local")]
    [Arguments("MethodGroup")]
    [Arguments("CollectionMethodGroup")]
    [Arguments("Context")]
    [Arguments("ContextMethodGroup")]
    [Arguments("Deferred")]
    [Arguments("DeferredContext")]
    [Arguments(nameof(Line.GetEndPoint))]
    public async Task DecomposeMembers_HandlerReturnsTwoVariants_ReturnsVariantsWithDescriptions(string name)
    {
        // Arrange
        var line = new Line(1, 5);

        // Act
        var member = ReadMember(line, name);

        // Assert
        var variants = (IEnumerable<IVariant>)member.Value.RawValue!;
        await Assert.That(variants.Select(static variant => $"{variant.Description}: {variant.Value}")).IsEquivalentTo(["Start: 1", "End: 5"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task DecomposeMembers_HandlerReturnsOneVariant_ReturnsVariant()
    {
        // Arrange
        var line = new Line(1, 5);

        // Act
        var member = ReadMember(line, "Single");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Value.RawValue).IsEqualTo(1);
            await Assert.That(member.Value.Description).IsEqualTo("Start");
        }
    }

    [Test]
    public async Task DecomposeMembers_HandlerReturnsEmptyCollection_ReturnsResultOfEmptyVariant()
    {
        // Arrange
        var line = new Line(1, 5);

        // Act
        var member = ReadMember(line, "EmptyCollection");
        var expectedMember = ReadMember(line, "EmptyVariant");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((IEnumerable<IVariant>)member.Value.RawValue!).IsEmpty();
            await Assert.That((IEnumerable<IVariant>)expectedMember.Value.RawValue!).IsEmpty();
            await Assert.That(member.State).IsEqualTo(expectedMember.State);
            await Assert.That(member.Value.Name).IsEqualTo(expectedMember.Value.Name);
            await Assert.That(member.Value.TypeFullName).IsEqualTo(expectedMember.Value.TypeFullName);
            await Assert.That(member.Value.Description).IsEqualTo(expectedMember.Value.Description);
        }
    }

    private static DecomposedMember ReadMember(Line line, string name)
    {
        var member = LookupComposer.DecomposeMembers(line, Options).Single(member => member.Name.StartsWith(name) && (member.Name == name || member.MemberInfo is not null));
        if (member.State == MemberState.Deferred)
        {
            member.Evaluate();
        }

        return member;
    }

    private sealed class Line(int start, int end)
    {
        public int GetEndPoint(int index)
        {
            return index == 0 ? start : end;
        }
    }

    private sealed class LineDescriptor(Line line) : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<int>
    {
        public void Configure(IMemberConfigurator configuration)
        {
            configuration.Member(nameof(Line.GetEndPoint)).Evaluate(ResolveEndPoints);
            configuration.Extension("Lambda").Register(() => CreateVariants().Add(line.GetEndPoint(0), "Start").Add(line.GetEndPoint(1), "End"));
            configuration.Extension("MethodGroup").Register(ResolveEndPoints);
            configuration.Extension("CollectionMethodGroup").Register(ResolveEndPointCollection);
            configuration.Extension("Deferred").Defer(ResolveEndPointCollection);
            configuration.Extension("Single").Register(() => CreateVariants().Add(line.GetEndPoint(0), "Start"));
            configuration.Extension("EmptyCollection").Register(static () => CreateVariants());
            configuration.Extension("EmptyVariant").Register(Variants.Empty<int>);
            configuration.Extension("Local").Register(() =>
            {
                var variants = CreateVariants();
                variants.Add(line.GetEndPoint(0), "Start");
                variants.Add(line.GetEndPoint(1), "End");
                return variants;
            });
        }

        public void Configure(IMemberConfigurator<int> configuration)
        {
            configuration.Extension("Context").Register(context => CreateVariants().Add(line.GetEndPoint(0), "Start").Add(line.GetEndPoint(context), "End"));
            configuration.Extension("ContextMethodGroup").Register(ResolveContextEndPoints);
            configuration.Extension("DeferredContext").Defer(ResolveContextEndPoints);
        }

        private IVariant ResolveEndPoints()
        {
            return ResolveEndPointCollection();
        }

        private IVariantsCollection<int> ResolveEndPointCollection()
        {
            return ResolveContextEndPoints(1);
        }

        private IVariantsCollection<int> ResolveContextEndPoints(int endIndex)
        {
            return CreateVariants().Add(line.GetEndPoint(0), "Start").Add(line.GetEndPoint(endIndex), "End");
        }

        private static IVariantsCollection<int> CreateVariants()
        {
            return Variants.Values<int>(2);
        }
    }
}
