using System.Collections;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Descriptors;
using TUnit.Assertions.Enums;

namespace LookupEngine.Tests;

/// <summary>
///     Tests for objects whose descriptor throws an exception in its constructor.
/// </summary>
public sealed class FailedDescriptorTests
{
    private const string FailureMessage = "The host deleted the object";

    private static readonly DescriptorMap Descriptors = DescriptorMap.Combine(SystemDescriptors.Default, new DescriptorMapBuilder()
        .Add<DeletedObject>(static value => new DeletedObjectDescriptor(value))
        .Add<Wall>(static value => new WallDescriptor(value))
        .Add<ItemWithDeletedAlias>(static _ => new DeletedAliasDescriptor())
        .Build());

    [Test]
    public async Task Decompose_DescriptorFails_DescribesObjectWithFailure()
    {
        // Arrange
        var value = new DeletedObject();

        // Act
        var result = LookupComposer.Decompose(value, new DecomposeOptions { Descriptors = Descriptors });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.RawValue).IsSameReferenceAs(value);
            await Assert.That(result.Name).IsEqualTo("Deleted");
            await Assert.That(result.Description).IsEqualTo(FailureMessage);
            await Assert.That(result.Descriptor).IsTypeOf<ObjectDescriptor>();
        }
    }

    [Test]
    public async Task Decompose_DescriptorOfPropertyFails_ReturnsAllMembers()
    {
        // Arrange
        var holder = new Holder();

        // Act
        var result = LookupComposer.Decompose(holder, new DecomposeOptions { Descriptors = Descriptors });

        // Assert
        var value = GetMember(result.Members, nameof(Holder.Deleted)).Value;
        using (Assert.Multiple())
        {
            await Assert.That(value.RawValue).IsSameReferenceAs(holder.Deleted);
            await Assert.That(value.Name).IsEqualTo("Deleted");
            await Assert.That(value.Description).IsEqualTo(FailureMessage);
            await Assert.That(GetMember(result.Members, nameof(Holder.Size)).Value.RawValue).IsEqualTo(2);
        }
    }

    [Test]
    public async Task Decompose_DescriptorOfItemFails_ReturnsAllItems()
    {
        // Arrange
        var item = new DeletedObject();

        // Act
        var result = LookupComposer.Decompose(new List<object> { "First", item, "Last" }, new DecomposeOptions { Descriptors = Descriptors });

        // Assert
        var items = result.Members.Where(static member => member.DeclaringTypeName == nameof(IEnumerable)).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(items.Select(static member => member.Value.RawValue!)).IsEquivalentTo(new object[] { "First", item, "Last" }, CollectionOrdering.Matching);
            await Assert.That(items[1].Value.Description).IsEqualTo(FailureMessage);
        }
    }

    [Test]
    public async Task Evaluate_DescriptorOfResultFails_ReturnsObject()
    {
        // Arrange
        var member = GetMember(LookupComposer.DecomposeMembers(new Holder(), new DecomposeOptions { Descriptors = Descriptors }), nameof(Holder.GetDeleted));

        // Act
        member.Evaluate();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(member.Value.RawValue).IsTypeOf<DeletedObject>();
            await Assert.That(member.Value.Description).IsEqualTo(FailureMessage);
        }
    }

    [Test]
    public async Task DecomposeMembers_DescriptorInMiddleOfPathFails_ReturnsOtherPaths()
    {
        // Arrange
        var holder = new Holder();

        // Act
        var members = Decompose(holder, ["Deleted.Number", "Deleted", "Size"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Name).IsEqualTo(nameof(DeletedObject.Number));
            await Assert.That(members[0].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[1].Value.RawValue).IsSameReferenceAs(holder.Deleted);
            await Assert.That(members[2].Value.RawValue).IsEqualTo(2);
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Decompose_DescriptorOfBaseTypeFails_DisablesMembersOfBaseType(bool deferEvaluation)
    {
        // Arrange
        var wall = new Wall();
        var options = new DecomposeOptions
        {
            IncludeFields = true,
            DeferEvaluation = deferEvaluation,
            EvaluationPolicy = MethodEvaluationPolicy.All,
            Descriptors = Descriptors
        };

        // Act
        var result = LookupComposer.Decompose(wall, options);

        // Assert
        var baseMembers = result.Members.Where(static member => member.DeclaringTypeName == nameof(DeletedObject)).ToList();
        using (Assert.Multiple())
        {
            await Assert.That(result.Description).IsNull();
            await Assert.That(baseMembers.Select(static member => member.Name)).IsEquivalentTo(["Id", "Number", "Delete", "ToString"]);
            await Assert.That(baseMembers.All(static member => member is { EvaluationPolicy: MemberEvaluationPolicy.Disabled, Evaluator: null, Value.RawValue: TimeoutException })).IsTrue();
            await Assert.That(wall.DeleteCalls).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Decompose_DescriptorOfBaseTypeFails_ReturnsMembersOfDerivedType()
    {
        // Arrange
        var wall = new Wall();

        // Act
        var result = LookupComposer.Decompose(wall, new DecomposeOptions { Descriptors = Descriptors });

        // Assert
        await Assert.That(GetMember(result.Members, nameof(Wall.Height)).Value.RawValue).IsEqualTo(3);
    }

    [Test]
    [Arguments("Delete")]
    [Arguments("Delete.Length")]
    [Arguments("Extension")]
    public async Task DecomposeMembers_DescriptorOfBaseTypeFails_ReturnsFailure(string path)
    {
        // Arrange
        var wall = new Wall();

        // Act
        var members = Decompose(wall, [path, "Height"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[1].Value.RawValue).IsEqualTo(3);
            await Assert.That(wall.DeleteCalls).IsEqualTo(0);
        }
    }

    [Test]
    public async Task DecomposeMembers_DescriptorOfItemBeforeKeyFails_ReturnsItem()
    {
        // Arrange
        var items = new List<object> { new DeletedObject(), new ItemWithDeletedAlias(), "Glass" };

        // Act
        var members = Decompose(items, ["['Glass']"]);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsEqualTo("Glass");
    }

    [Test]
    public async Task DecomposeMembers_DescriptorOfItemFailsAndKeyIsMissing_ReturnsFirstFailure()
    {
        // Arrange
        var items = new List<object> { "Brick", new DeletedObject(), new ItemWithDeletedAlias() };

        // Act
        var members = Decompose(items, ["['Glass']", "['Glass'].Length", "['Brick']", "[3]"]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members[0].Value.RawValue).IsTypeOf<TimeoutException>();
            await Assert.That(members[0].Value.Name).IsEqualTo(FailureMessage);
            await Assert.That(members[1]).IsSameReferenceAs(members[0]);
            await Assert.That(members[2].Value.RawValue).IsEqualTo("Brick");
            await Assert.That(members[3].Value.RawValue).IsTypeOf<MissingMemberException>();
        }
    }

    [Test]
    public async Task DecomposeMembers_AliasesOfItemFailAndKeyIsMissing_ReturnsFailure()
    {
        // Arrange
        var items = new List<object> { new ItemWithDeletedAlias(), "Brick" };

        // Act
        var members = Decompose(items, ["['Glass']"]);

        // Assert
        await Assert.That(members[0].Value.RawValue).IsTypeOf<InvalidOperationException>();
    }

    [Test]
    [Arguments(1, typeof(MissingMemberException))]
    [Arguments(2, typeof(TimeoutException))]
    public async Task DecomposeMembers_DescriptorOfItemFailsAtLimit_ReturnsFailureOfReadItem(int maxItems, Type expectedException)
    {
        // Arrange
        var items = new List<object> { "Brick", new DeletedObject(), "Glass" };
        var options = new DecomposeOptions { MaxItems = maxItems, Descriptors = Descriptors };

        // Act
        var members = LookupComposer.DecomposeMembers(items, [MemberPath.Parse("['Glass']")], options);

        // Assert
        await Assert.That(members[0].Value.RawValue!.GetType()).IsEqualTo(expectedException);
    }

    private static DecomposedMember GetMember(List<DecomposedMember> members, string name)
    {
        return members.Single(member => member.Name == name);
    }

    private static List<DecomposedMember> Decompose(object value, string[] paths)
    {
        return LookupComposer.DecomposeMembers(value, Array.ConvertAll(paths, MemberPath.Parse), new DecomposeOptions { EnableExtensions = true, Descriptors = Descriptors });
    }

    private sealed class DeletedObjectDescriptor : Descriptor, IDescriptorConfigurator
    {
        public DeletedObjectDescriptor(DeletedObject value)
        {
            Name = value.GetHostName();
        }

        public void Configure(IMemberConfigurator configuration)
        {
            configuration.Member(nameof(DeletedObject.Delete)).Disable();
            configuration.Extension("Extension").Register(static () => 1);
        }
    }

    private sealed class WallDescriptor : Descriptor
    {
        public WallDescriptor(Wall wall)
        {
            Name = $"Wall {wall.Height}";
        }
    }

    private sealed class DeletedAliasDescriptor : Descriptor
    {
        public override IReadOnlyList<string> Aliases => throw new InvalidOperationException();
    }

    private sealed class ItemWithDeletedAlias;

    [PublicAPI]
    private class DeletedObject
    {
        public readonly int Id = 5;

        internal int DeleteCalls { get; private set; }

        public int Number => 1;

        public string Delete()
        {
            DeleteCalls++;
            return "Done";
        }

        public override string ToString()
        {
            return "Deleted";
        }

        internal string GetHostName()
        {
            throw new TimeoutException(FailureMessage);
        }
    }

    [PublicAPI]
    private sealed class Wall : DeletedObject
    {
        public int Height => 3;
    }

    [PublicAPI]
    private sealed class Holder
    {
        public DeletedObject Deleted { get; } = new();
        public int Size => 2;

        public DeletedObject GetDeleted()
        {
            return Deleted;
        }
    }
}
