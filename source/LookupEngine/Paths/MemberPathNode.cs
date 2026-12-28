using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Paths;

/// <summary>
///     A step that all paths with the same beginning share
/// </summary>
internal sealed class MemberPathNode
{
    private static readonly MemberPathStep RootStep = new MemberPathStep.Member(string.Empty);

    private readonly MemberPathNode? _parent;
    private readonly List<MemberPathNode> _children = [];

    public MemberPathNode()
    {
        Step = RootStep;
    }

    private MemberPathNode(MemberPathNode parent, MemberPathStep step)
    {
        _parent = parent;
        Step = step;
    }

    public MemberPathStep Step { get; }
    public IReadOnlyList<MemberPathNode> Children => _children;

    /// <summary>
    ///     The member that the step selected, or the failure that ended the path at this step or before it
    /// </summary>
    public DecomposedMember? Result { get; set; }

    /// <summary>
    ///     The variant whose value <see cref="Result" /> contains
    /// </summary>
    public IVariant? Variant { get; set; }

    /// <summary>
    ///     Add the steps of the path and return the last of them
    /// </summary>
    public MemberPathNode Add(MemberPath path)
    {
        var node = this;
        foreach (var step in path.Steps)
        {
            node = node.GetOrAddChild(step);
        }

        return node;
    }

    /// <summary>
    ///     Set the failure as the result of this step and all steps after it
    /// </summary>
    public void Fail(DecomposedMember failure)
    {
        Result = failure;
        FailChildren(failure);
    }

    /// <summary>
    ///     Set the failure as the result of all steps after this one
    /// </summary>
    public void FailChildren(DecomposedMember failure)
    {
        foreach (var child in _children)
        {
            child.Fail(failure);
        }
    }

    public override string ToString()
    {
        if (_parent?._parent is null)
        {
            return Step.ToString();
        }

        return Step switch
        {
            MemberPathStep.Member => $"{_parent}.{Step}",
            MemberPathStep.Key or MemberPathStep.Item => $"{_parent}{Step}"
        };
    }

    private MemberPathNode GetOrAddChild(MemberPathStep step)
    {
        foreach (var child in _children)
        {
            if (child.Step == step)
            {
                return child;
            }
        }

        var node = new MemberPathNode(this, step);
        _children.Add(node);
        return node;
    }
}
