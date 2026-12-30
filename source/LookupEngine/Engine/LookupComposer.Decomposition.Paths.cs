using System.Collections;
using System.Reflection;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using LookupEngine.Paths;
using LookupEngine.Reflection;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

public partial class LookupComposer
{
    /// <summary>
    ///     Decompose one member for each path
    /// </summary>
    [Pure]
    private List<DecomposedMember> DecomposePaths(object? value, IReadOnlyList<MemberPath> paths)
    {
        var root = new MemberPathNode();
        var lastSteps = new MemberPathNode[paths.Count];
        for (var i = 0; i < lastSteps.Length; i++)
        {
            ArgumentNullException.ThrowIfNull(paths[i], nameof(paths));
            lastSteps[i] = root.Add(paths[i]);
        }

        if (value is null)
        {
            foreach (var step in root.Children)
            {
                step.Fail(CreateMissingMember(step.Step.ToString(), typeof(object), new InvalidOperationException("The object is null")));
            }
        }
        else
        {
            DecomposeSteps(root);
        }

        var members = new List<DecomposedMember>(lastSteps.Length);
        foreach (var step in lastSteps)
        {
            members.Add(step.Result!);
        }

        return members;
    }

    /// <summary>
    ///     Decompose the members and items of the input object that the next steps select
    /// </summary>
    private void DecomposeSteps(MemberPathNode parent)
    {
        List<(MemberPathNode Step, string Name)>? memberSteps = null;
        List<MemberPathNode>? itemSteps = null;
        foreach (var step in parent.Children)
        {
            switch (step.Step)
            {
                case MemberPathStep.Member member:
                    (memberSteps ??= []).Add((step, member.Name));
                    break;
                case MemberPathStep.Key key when key.Text == parent.Variant?.Description:
                    CompleteStep(step, parent.Result!);
                    break;
                case MemberPathStep.Key or MemberPathStep.Item:
                    (itemSteps ??= []).Add(step);
                    break;
            }
        }

        var objectType = Input as Type ?? Input.GetType();
        var objectTypeHierarchy = GetTypeHierarchy(objectType);
        if (memberSteps is not null)
        {
            DecomposeMemberSteps(memberSteps, objectType, objectTypeHierarchy);
        }

        if (itemSteps is not null)
        {
            MemberDeclaringType = TypeMetadata.Get(objectType);
            _depth = -objectTypeHierarchy.Count;
            DecomposeItemSteps(itemSteps);
        }
    }

    /// <summary>
    ///     Decompose the selected members, starting from the most derived type
    /// </summary>
    private void DecomposeMemberSteps(List<(MemberPathNode Step, string Name)> steps, Type objectType, List<Type> objectTypeHierarchy)
    {
        Exception? failure = null;
        var isStatic = Input is Type;
        var flags = isStatic ? GetStaticFlags() : GetInstanceFlags();
        for (var i = 0; i < objectTypeHierarchy.Count && steps.Count > 0; i++)
        {
            SetHierarchyLevel(objectTypeHierarchy, i);
            ConfigureDeclaringType(isStatic ? null : Input);
            failure ??= _declaringDescriptorFailure;

            for (var j = 0; j < steps.Count;)
            {
                var (step, name) = steps[j];
                if (TryDecomposeMember(step, name, flags) || TryDecomposeExtension(step, name, objectTypeHierarchy, i))
                {
                    steps.RemoveAt(j);
                }
                else
                {
                    j++;
                }
            }
        }

        foreach (var (step, _) in steps)
        {
            if (failure is null)
            {
                FailMissingStep(step, objectType);
            }
            else
            {
                // The failed descriptor can add an extension with the name of the step.
                step.Fail(CreateMissingMember(step.Step.ToString(), objectType, failure));
            }
        }
    }

    private void SetHierarchyLevel(List<Type> objectTypeHierarchy, int level)
    {
        MemberDeclaringType = TypeMetadata.Get(objectTypeHierarchy[level]);
        _depth = level + 1 - objectTypeHierarchy.Count;
    }

    /// <summary>
    ///     Decompose the selected member if the current hierarchy level declares it
    /// </summary>
    private bool TryDecomposeMember(MemberPathNode step, string name, BindingFlags flags)
    {
        if (FindMember(name, flags) is not var (member, handler, isDisabled, conditionFailure))
        {
            return false;
        }

        if ((conditionFailure ?? _declaringDescriptorFailure) is { } failure)
        {
            CompleteStep(step, CreateUnconfiguredMember(member, failure));
            return true;
        }

        if (isDisabled)
        {
            CompleteStep(step, CreateDisabledMember(member));
            return true;
        }

        var state = Evaluate(member, handler, out var value);
        step.Variant = value as IVariant;
        CompleteStep(step, CreateEvaluatedMember(value, state, member, handler));
        return true;
    }

    /// <summary>
    ///     Find the member that has no parameters or that the descriptor configures
    /// </summary>
    private MemberSelection? FindMember(string name, BindingFlags flags)
    {
        var declaredMembers = MemberDeclaringType.GetDeclaredMembers(flags);
        if (_options.IncludeFields && Array.Find(declaredMembers.Fields, member => member.MemberInfo.Name == name) is { } field)
        {
            return new MemberSelection(field, Handler: null, IsDisabled: false, ConditionFailure: null);
        }

        return SelectOverload(declaredMembers.Properties, name) ?? SelectOverload(declaredMembers.Methods, name);
    }

    /// <summary>
    ///     Select the overload without parameters or the first overload that the descriptor configures
    /// </summary>
    private MemberSelection? SelectOverload(MemberMetadata[] members, string name)
    {
        MemberSelection? configuredOverload = null;
        foreach (var member in members)
        {
            if (member.MemberInfo.Name != name)
            {
                continue;
            }

            FindConfiguration(member, out var handler, out var configuredState, out var conditionFailure);
            var isDisabled = configuredState == MemberState.Disabled;
            if (!member.IsReadable && handler is null && !isDisabled && conditionFailure is null)
            {
                continue;
            }

            var selection = new MemberSelection(member, handler, isDisabled, conditionFailure);
            if (member.Parameters.Length == 0)
            {
                return selection;
            }

            if (configuredOverload is null || (configuredOverload.Value.ConditionFailure is not null && conditionFailure is null))
            {
                configuredOverload = selection;
            }
        }

        return configuredOverload;
    }

    /// <summary>
    ///     Decompose the selected extension if the descriptor of the current hierarchy level registers it
    /// </summary>
    private bool TryDecomposeExtension(MemberPathNode step, string name, List<Type> objectTypeHierarchy, int level)
    {
        if (!_options.EnableExtensions)
        {
            return false;
        }

        foreach (var registration in _extensionRegistrations)
        {
            var (extensionName, attributes, handler, configuredState) = registration;
            if (extensionName != name || !IsIncluded(registration))
            {
                continue;
            }

            SetHierarchyLevel(objectTypeHierarchy, GetExtensionLevel(objectTypeHierarchy, level));
            if (handler is null)
            {
                CompleteStep(step, CreateExtensionResultMember(name, attributes, configuredState));
            }
            else
            {
                var state = Evaluate(handler, out var value);
                step.Variant = value as IVariant;
                CompleteStep(step, CreateExtensionMember(value, state, name, attributes, handler));
            }

            SetHierarchyLevel(objectTypeHierarchy, level);
            return true;
        }

        return false;
    }

    /// <summary>
    ///     Get the hierarchy level at which <see cref="DecomposeExtensions" /> adds the extension of the current descriptor
    /// </summary>
    private int GetExtensionLevel(List<Type> objectTypeHierarchy, int level)
    {
        var descriptorType = MemberDeclaringDescriptor.GetType();
        for (var i = objectTypeHierarchy.Count - 1; i > level; i--)
        {
            if (DescribeMembers(Input is Type ? null : Input, objectTypeHierarchy[i], out _).GetType() == descriptorType)
            {
                return i;
            }
        }

        return level;
    }

    /// <summary>
    ///     Decompose the selected items of the collection
    /// </summary>
    private void DecomposeItemSteps(List<MemberPathNode> steps)
    {
        Exception? failure = null;
        Exception? itemFailure = null;
        var isLimitReached = false;
        var selectedItems = new List<(MemberPathNode Step, DecomposedMember Item)>(steps.Count);
        if (Input is IEnumerable enumerable)
        {
            try
            {
                (var readItems, itemFailure) = SelectItems(enumerable, steps, selectedItems);
                isLimitReached = readItems >= _options.MaxItems;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }

        // The members of an item can change the collection, so its enumeration ends before them.
        foreach (var (step, item) in selectedItems)
        {
            CompleteStep(step, item);
        }

        foreach (var step in steps)
        {
            if (failure is not null)
            {
                step.Fail(CreateMissingMember(step.Step.ToString(), MemberDeclaringType.Type, failure));
            }
            else if (itemFailure is not null && step.Step is MemberPathStep.Key)
            {
                step.Fail(CreateMissingMember(step.Step.ToString(), MemberDeclaringType.Type, itemFailure));
            }
            else if (isLimitReached && step.Step is MemberPathStep.Key)
            {
                var exception = new MissingMemberException($"The first {_options.MaxItems} items don't contain the key of the step '{step}'");
                step.Fail(CreateMissingMember(step.Step.ToString(), MemberDeclaringType.Type, exception));
            }
            else
            {
                FailMissingStep(step, MemberDeclaringType.Type);
            }
        }
    }

    /// <summary>
    ///     Move the steps that select an item from the remaining steps to the selected items
    /// </summary>
    /// <returns>The number of the read items and the exception of the first descriptor that failed to return the names of its item.</returns>
    private (int ReadItems, Exception? ItemFailure) SelectItems(IEnumerable enumerable, List<MemberPathNode> remainingSteps, List<(MemberPathNode Step, DecomposedMember Item)> selectedItems)
    {
        var index = 0;
        Exception? itemFailure = null;
        if (IsSearchCompleted())
        {
            return (index, itemFailure);
        }

        foreach (var item in enumerable)
        {
            DecomposedValue? value = null;
            DecomposedMember? member = null;
            IReadOnlyList<string>? aliases = null;
            _valueDescriptorFailure = null;
            for (var i = 0; i < remainingSteps.Count;)
            {
                var step = remainingSteps[i];
                if (!IsSelected(step.Step))
                {
                    i++;
                    continue;
                }

                value ??= CreateRuntimeValue(nameof(IEnumerable), item);
                member ??= CreateEnumerableMember(value, index, MemberState.Evaluated);
                step.Variant = item as IVariant;
                selectedItems.Add((step, member));
                remainingSteps.RemoveAt(i);
            }

            index++;
            if (IsSearchCompleted())
            {
                break;
            }

            bool IsSelected(MemberPathStep step)
            {
                return step switch
                {
                    MemberPathStep.Item selectedItem => selectedItem.Index == index,
                    MemberPathStep.Key key => index < _options.MaxItems && HasKey(key.Text),
                    MemberPathStep.Member => false
                };
            }

            bool HasKey(string key)
            {
                if (item is IVariant { Description: { } description })
                {
                    return key == description;
                }

                value ??= CreateRuntimeValue(nameof(IEnumerable), item);
                if (key == value.Name)
                {
                    return true;
                }

                aliases ??= GetAliases(value.Descriptor);
                if (aliases.Contains(key))
                {
                    return true;
                }

                itemFailure ??= _valueDescriptorFailure;
                return false;
            }
        }

        return (index, itemFailure);

        bool IsSearchCompleted()
        {
            return remainingSteps.Count == 0 || (index >= _options.MaxItems && remainingSteps.TrueForAll(static step => step.Step is MemberPathStep.Key));
        }
    }

    private IReadOnlyList<string> GetAliases(Descriptor? descriptor)
    {
        try
        {
            return descriptor?.Aliases ?? [];
        }
        catch (Exception exception)
        {
            _valueDescriptorFailure ??= exception;
            return [];
        }
    }

    /// <summary>
    ///     Set the selected member as the result of the step and decompose the next steps from its value
    /// </summary>
    private void CompleteStep(MemberPathNode step, DecomposedMember member)
    {
        step.Result = member;
        if (step.Children.Count == 0)
        {
            return;
        }

        if (member is { State: MemberState.Evaluated, Value.RawValue: { } value })
        {
            CreateComposer(value).DecomposeSteps(step);
            return;
        }

        // The value of a failed member and of a member with a failed configuration is the exception.
        if (member.Value.RawValue is not null)
        {
            step.FailChildren(CreateFailedMember(member, member.Value));
            return;
        }

        var reason = member.State == MemberState.Evaluated ? "returned null" : $"has the state {member.State}";
        var exception = new InvalidOperationException($"The step '{step}' {reason}");
        step.FailChildren(CreateFailedMember(member, CreateRuntimeValue(member.Name, exception)));
    }

    private void FailMissingStep(MemberPathNode step, Type objectType)
    {
        var exception = new MissingMemberException($"The step '{step}' doesn't exist in the type '{TypeMetadata.Get(objectType).Name}'");
        step.Fail(CreateMissingMember(step.Step.ToString(), objectType, exception));
    }

    /// <summary>
    ///     A member that a step selects
    /// </summary>
    private readonly record struct MemberSelection(MemberMetadata Member, Func<object?>? Handler, bool IsDisabled, Exception? ConditionFailure);
}
