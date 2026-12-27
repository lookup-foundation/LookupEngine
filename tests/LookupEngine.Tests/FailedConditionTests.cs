using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Descriptors;
using LookupEngine.Options;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for members whose <see cref="MemberResolverBuilder.When" /> condition throws an exception.
/// </summary>
public sealed class FailedConditionTests
{
    private static readonly DescriptorMap Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, new DescriptorMapBuilder()
        .Add<Shop>(static _ => new ShopDescriptor())
        .Build());

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Decompose_ConditionFails_DisablesOnlyItsMember(bool deferEvaluation)
    {
        // Arrange
        var shop = new Shop();
        var options = new DecomposeOptions
        {
            DeferEvaluation = deferEvaluation,
            EvaluationPolicy = MethodEvaluationPolicy.All,
            Descriptors = Descriptors
        };

        // Act
        var result = LookupComposer.Decompose(shop, options);

        // Assert
        var expectedPolicy = deferEvaluation ? MemberEvaluationPolicy.Pending : MemberEvaluationPolicy.Evaluated;
        using (Assert.Multiple())
        {
            foreach (var name in (string[])[nameof(Shop.Close), nameof(Shop.Owner)])
            {
                var member = result.Members.Single(member => member.Name == name);
                await Assert.That(member.EvaluationPolicy).IsEqualTo(MemberEvaluationPolicy.Disabled);
                await Assert.That(member.Value.RawValue).IsTypeOf<TimeoutException>();
                await Assert.That(() => member.Evaluate()).Throws<InvalidOperationException>();
            }

            await Assert.That(result.Members.Single(static member => member.Name == nameof(Shop.City)).EvaluationPolicy).IsEqualTo(expectedPolicy);
            await Assert.That(shop.Calls).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Decompose_ConditionFailsForOneOverload_ResolvesOtherOverload()
    {
        // Arrange
        var options = new DecomposeOptions { EvaluationPolicy = MethodEvaluationPolicy.All, Descriptors = Descriptors };

        // Act
        var members = LookupComposer.DecomposeMembers(new Shop(), options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Single(static member => member.Name == "Find (Int32)").Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members.Single(static member => member.Name == "Find (String)").Value.RawValue).IsEqualTo("Resolved");
        }
    }

    [Test]
    public async Task Decompose_ContextConditionFails_DisablesMember()
    {
        // Arrange
        var options = new DecomposeOptions<string>
        {
            Context = "Context",
            Descriptors = new DescriptorMapBuilder().Add<Shop>(static _ => new ContextShopDescriptor()).Build()
        };

        // Act
        var members = LookupComposer.DecomposeMembers(new Shop(), options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Single(static member => member.Name == nameof(Shop.Owner)).Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members.Single(static member => member.Name == nameof(Shop.City)).Value.RawValue).IsEqualTo("Oslo");
        }
    }

    [Test]
    public async Task DecomposeMembers_PathToMemberWithFailedCondition_ReturnsException()
    {
        // Arrange
        var shop = new Shop();
        MemberPath[] paths = [MemberPath.Parse("Close()"), MemberPath.Parse("Owner.Length"), MemberPath.Parse("City")];

        // Act
        var members = LookupComposer.DecomposeMembers(shop, paths, new DecomposeOptions { Descriptors = Descriptors });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[0].EvaluationPolicy).IsEqualTo(MemberEvaluationPolicy.Disabled);
            await Assert.That(members[1].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[2].Value.RawValue).IsEqualTo("Oslo");
            await Assert.That(shop.Calls).IsEqualTo(0);
        }
    }

    [Test]
    public async Task DecomposeMembers_PathToOverloads_PrefersOverloadWithValidCondition()
    {
        // Act
        var members = LookupComposer.DecomposeMembers(new Shop(), [MemberPath.Parse("Find()")], new DecomposeOptions { Descriptors = Descriptors });

        // Assert
        await Assert.That(members[0].Value.RawValue).IsEqualTo("Resolved");
    }

    private sealed class ShopDescriptor : Descriptor, IDescriptorConfigurator
    {
        public void Configure(IMemberConfigurator configuration)
        {
            configuration.Member(nameof(Shop.Close)).When(static _ => throw new TimeoutException()).Disable();
            configuration.Member(nameof(Shop.Owner)).When(static _ => throw new TimeoutException()).Defer();
            configuration.Member(nameof(Shop.Find)).When(static parameters => parameters[0].ParameterType == typeof(int) ? throw new TimeoutException() : true).Resolve(static () => "Resolved");
        }
    }

    private sealed class ContextShopDescriptor : Descriptor, IDescriptorConfigurator<string>
    {
        public void Configure(IMemberConfigurator<string> configuration)
        {
            configuration.Member(nameof(Shop.Owner)).When(static _ => throw new TimeoutException()).Resolve(static context => context);
        }
    }

    [PublicAPI]
    private sealed class Shop
    {
        internal int Calls { get; private set; }

        public string City => "Oslo";

        public string Owner
        {
            get
            {
                Calls++;
                return "Ann";
            }
        }

        public bool Close()
        {
            Calls++;
            return true;
        }

        public string Find(int number)
        {
            Calls++;
            return number.ToString();
        }

        public string Find(string name)
        {
            Calls++;
            return name;
        }
    }
}
