using System.Text.Json;
using System.Text.Json.Serialization;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for <see cref="DecomposedMember.State" /> and <see cref="DecomposedMember.CanEvaluate" /> of a member that fails or returns an exception.
/// </summary>
public sealed class MemberStateTests
{
    private static readonly DecomposeOptions ExtensionOptions = new()
    {
        EnableExtensions = true,
        Descriptors = new DescriptorMapBuilder()
            .Add<Sensor>(static _ => new SensorDescriptor())
            .Build()
    };

    [Test]
    public async Task DecomposeMembers_PropertyThrows_ReturnsFailedMember()
    {
        // Arrange
        var sensor = new Sensor { Failure = new TimeoutException() };

        // Act
        var member = LookupComposer.DecomposeMembers(sensor).Single(static member => member.Name == nameof(Sensor.Temperature));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Failed);
            await Assert.That(member.Value.RawValue).IsSameReferenceAs(sensor.Failure);
            await Assert.That(member.CanEvaluate).IsTrue();
        }
    }

    [Test]
    public async Task DecomposeMembers_PropertyReturnsException_ReturnsEvaluatedMember()
    {
        // Arrange
        var sensor = new Sensor { Failure = new TimeoutException() };

        // Act
        var member = LookupComposer.DecomposeMembers(sensor).Single(static member => member.Name == nameof(Sensor.Failure));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(member.Value.RawValue).IsSameReferenceAs(sensor.Failure);
        }
    }

    [Test]
    public async Task Evaluate_DeferredMethodThrows_ChangesStateToFailed()
    {
        // Arrange
        var sensor = new Sensor { Failure = new TimeoutException() };
        var member = LookupComposer.DecomposeMembers(sensor).Single(static member => member.Name == nameof(Sensor.Read));
        var listedState = member.State;

        // Act
        member.Evaluate();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(listedState).IsEqualTo(MemberState.Deferred);
            await Assert.That(member.State).IsEqualTo(MemberState.Failed);
            await Assert.That(member.Value.RawValue).IsSameReferenceAs(sensor.Failure);
        }
    }

    [Test]
    public async Task Evaluate_CauseOfFailureChanges_ChangesState()
    {
        // Arrange
        var sensor = new Sensor { Failure = new TimeoutException() };
        var member = LookupComposer.DecomposeMembers(sensor).Single(static member => member.Name == nameof(Sensor.Temperature));

        // Act
        sensor.Failure = null;
        member.Evaluate();
        var repairedState = member.State;
        var repairedValue = member.Value.RawValue;
        sensor.Failure = new TimeoutException();
        member.Evaluate();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(repairedState).IsEqualTo(MemberState.Evaluated);
            await Assert.That(repairedValue).IsEqualTo(20);
            await Assert.That(member.State).IsEqualTo(MemberState.Failed);
        }
    }

    [Test]
    [Arguments("Average")]
    [Arguments("Maximum")]
    public async Task DecomposeMembers_ExtensionThrows_ReturnsFailedMember(string extension)
    {
        // Arrange
        var sensor = new Sensor();

        // Act
        var member = LookupComposer.DecomposeMembers(sensor, ExtensionOptions).Single(member => member.Name == extension);
        if (member.State == MemberState.Deferred)
        {
            member.Evaluate();
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Failed);
            await Assert.That(member.Value.RawValue).IsTypeOf<InvalidOperationException>();
            await Assert.That(member.CanEvaluate).IsTrue();
        }
    }

    [Test]
    public async Task Evaluate_DisabledMember_ThrowsInvalidOperationException()
    {
        // Arrange
        var member = LookupComposer.DecomposeMembers(new Sensor(), ExtensionOptions).Single(static member => member.Name == nameof(Sensor.Reset));

        // Act
        var evaluate = member.Evaluate;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.State).IsEqualTo(MemberState.Disabled);
            await Assert.That(member.CanEvaluate).IsFalse();
            await Assert.That(evaluate).Throws<InvalidOperationException>();
        }
    }

    [Test]
    public async Task DecomposeMembers_EnumerationThrows_ReturnsFailedLastItem()
    {
        // Act
        var members = LookupComposer.DecomposeMembers(ReadFailures());

        // Assert
        var items = members.Where(static member => member.DeclaringTypeName == "IEnumerable").ToArray();
        using (Assert.Multiple())
        {
            await Assert.That(items.Select(static item => item.State)).IsEquivalentTo([MemberState.Evaluated, MemberState.Failed]);
            await Assert.That(items[0].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(items[1].Value.RawValue).IsTypeOf<InvalidOperationException>();
        }

        static IEnumerable<Exception> ReadFailures()
        {
            yield return new TimeoutException();
            throw new InvalidOperationException();
        }
    }

    [Test]
    [Arguments("Temperature", MemberState.Failed)]
    [Arguments("Temperature.Value", MemberState.Failed)]
    [Arguments("Location.Length", MemberState.Failed)]
    [Arguments("Pressure", MemberState.Failed)]
    [Arguments("Pressure.Value", MemberState.Failed)]
    [Arguments("Average.Value", MemberState.Failed)]
    [Arguments("Reset().Value", MemberState.Disabled)]
    [Arguments("Location", MemberState.Evaluated)]
    [Arguments("Failure", MemberState.Evaluated)]
    [Arguments("Failure.Message", MemberState.Evaluated)]
    public async Task DecomposeMembers_Path_ReturnsStateOfLastStep(string path, MemberState expectedState)
    {
        // Arrange
        var sensor = new Sensor { Failure = new TimeoutException() };

        // Act
        var member = LookupComposer.DecomposeMembers(sensor, [MemberPath.Parse(path)], ExtensionOptions)[0];

        // Assert
        await Assert.That(member.State).IsEqualTo(expectedState);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Decompose_SerializeAndDeserialize_ReturnsStateWithoutEvaluation(bool isSourceGenerated)
    {
        // Arrange
        var sensor = new Sensor { Failure = new TimeoutException() };
        var result = LookupComposer.Decompose(sensor, ExtensionOptions);

        // Act
        var json = isSourceGenerated ? JsonSerializer.Serialize(result, MemberStateJsonContext.Default.DecomposedObject) : JsonSerializer.Serialize(result);
        var restoredResult = isSourceGenerated ? JsonSerializer.Deserialize(json, MemberStateJsonContext.Default.DecomposedObject) : JsonSerializer.Deserialize<DecomposedObject>(json);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(json).DoesNotContain(nameof(DecomposedMember.CanEvaluate));
            await Assert.That(result.Members.Select(static member => member.State).Distinct()).IsEquivalentTo([MemberState.Evaluated, MemberState.Failed, MemberState.Deferred, MemberState.Disabled]);
            await Assert.That(restoredResult!.Members.Select(static member => member.State)).IsEquivalentTo(result.Members.Select(static member => member.State));
            await Assert.That(restoredResult.Members).All(static member => !member.CanEvaluate);
        }
    }

    [PublicAPI]
    private sealed class Sensor
    {
        public Exception? Failure { get; set; }
        public string? Location => null;
        public int Temperature => Failure is null ? 20 : throw Failure;

        public int Read()
        {
            return Temperature;
        }

        public void Reset()
        {
            Failure = null;
        }
    }

    private sealed class SensorDescriptor : Descriptor, IDescriptorConfigurator
    {
        public void Configure(IMemberConfigurator configuration)
        {
            configuration.Member(nameof(Sensor.Reset)).Disable();
            configuration.Extension("Average").Register(static IVariant () => throw new InvalidOperationException());
            configuration.Extension("Maximum").Defer(static IVariant () => throw new InvalidOperationException());
        }
    }
}

/// <summary>
///     The source-generated serialization of a decomposed object.
/// </summary>
[JsonSerializable(typeof(DecomposedObject))]
internal sealed partial class MemberStateJsonContext : JsonSerializerContext;
