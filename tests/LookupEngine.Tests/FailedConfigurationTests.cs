using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Descriptors;
using LookupEngine.Options;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for descriptors whose <see cref="IDescriptorConfigurator.Configure" /> throws an exception after a part of the configuration.
/// </summary>
public sealed class FailedConfigurationTests
{
    private static readonly DescriptorMap Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, new DescriptorMapBuilder()
        .Add<Door>(static _ => new DoorDescriptor())
        .Build());

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Decompose_ConfigurationFails_DisablesMembers(bool deferEvaluation)
    {
        // Arrange
        var door = new Door();
        var options = new DecomposeOptions
        {
            EnableExtensions = true,
            DeferEvaluation = deferEvaluation,
            EvaluationPolicy = MethodEvaluationPolicy.All,
            Descriptors = Descriptors
        };

        // Act
        var result = LookupComposer.Decompose(door, options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.RawValue).IsSameReferenceAs(door);
            await Assert.That(result.Name).IsEqualTo("Entrance");
            await AssertMembersAreDisabled(result.Members, door);
        }
    }

    [Test]
    public async Task Decompose_ContextConfigurationFails_DropsConfigurationWithoutContext()
    {
        // Arrange
        var door = new Door();
        var options = new DecomposeOptions<string>
        {
            Context = "Context",
            EnableExtensions = true,
            EvaluationPolicy = MethodEvaluationPolicy.All,
            Descriptors = new DescriptorMapBuilder().Add<Door>(static _ => new ContextDoorDescriptor()).Build()
        };

        // Act
        var result = LookupComposer.Decompose(door, options);

        // Assert
        using (Assert.Multiple())
        {
            await AssertMembersAreDisabled(result.Members, door);
        }
    }

    [Test]
    public async Task Decompose_ConfigurationOfPropertyFails_ReturnsAllMembers()
    {
        // Arrange
        var room = new Room();

        // Act
        var result = LookupComposer.Decompose(room, new DecomposeOptions { Descriptors = Descriptors });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Members.Single(static member => member.Name == nameof(Room.Door)).Value.RawValue).IsSameReferenceAs(room.Door);
            await Assert.That(result.Members.Single(static member => member.Name == nameof(Room.Size)).Value.RawValue).IsEqualTo(2);
        }
    }

    [Test]
    [Arguments("Door.Height")]
    [Arguments("Door.Delete")]
    [Arguments("Door.Extension")]
    public async Task DecomposeMembers_ConfigurationFails_ReturnsFailureAndOtherPath(string path)
    {
        // Arrange
        var room = new Room();
        var options = new DecomposeOptions { EnableExtensions = true, Descriptors = Descriptors };

        // Act
        var members = LookupComposer.DecomposeMembers(room, [MemberPath.Parse(path), MemberPath.Parse("Size")], options);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[1].Value.RawValue).IsEqualTo(2);
            await Assert.That(room.Door.DeleteCalls).IsEqualTo(0);
        }
    }

    private static async Task AssertMembersAreDisabled(List<DecomposedMember> members, Door door)
    {
        await Assert.That(members.Select(static member => member.Name)).IsEquivalentTo([nameof(Door.Height), nameof(Door.Delete)]);
        await Assert.That(members.All(static member => member is { EvaluationPolicy: MemberEvaluationPolicy.Disabled, Evaluator: null, Value.RawValue: TimeoutException })).IsTrue();
        await Assert.That(door.DeleteCalls).IsEqualTo(0);
    }

    private sealed class DoorDescriptor : Descriptor, IDescriptorConfigurator
    {
        public DoorDescriptor()
        {
            Name = "Entrance";
        }

        public void Configure(IMemberConfigurator configuration)
        {
            configuration.Extension("Extension").Register(static () => 1);
            configuration.Member(nameof(Door.Height)).Resolve(static () => 99);
            throw new TimeoutException();
        }
    }

    private sealed class ContextDoorDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<string>
    {
        public void Configure(IMemberConfigurator configuration)
        {
            configuration.Extension("Extension").Register(static () => 1);
            configuration.Member(nameof(Door.Height)).Resolve(static () => 99);
        }

        public void Configure(IMemberConfigurator<string> configuration)
        {
            throw new TimeoutException();
        }
    }

    [PublicAPI]
    private sealed class Door
    {
        internal int DeleteCalls { get; private set; }

        public int Height => 3;

        public string Delete()
        {
            DeleteCalls++;
            return "Done";
        }
    }

    [PublicAPI]
    private sealed class Room
    {
        public Door Door { get; } = new();
        public int Size => 2;
    }
}
