using System.Diagnostics.CodeAnalysis;
using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Paths;

// ReSharper disable once CheckNamespace
namespace LookupEngine;

/// <summary>
///     Represents a path that leads from an object to one of its values through members and items.
/// </summary>
/// <remarks>
///     <para>A path consists of steps. A dot separates the name of a member from the previous step.</para>
///     <list type="table">
///         <listheader>
///             <term>Step</term>
///             <description>Selected value</description>
///         </listheader>
///         <item>
///             <term><c>Name</c> or <c>Name()</c></term>
///             <description>A property, a field, an extension, a method without parameters, or a member with parameters that a descriptor resolves.</description>
///         </item>
///         <item>
///             <term><c>[0]</c></term>
///             <description>An item of a collection by its zero-based index.</description>
///         </item>
///         <item>
///             <term><c>["Glass"]</c> or <c>['Glass']</c></term>
///             <description>The first item of a collection with this <see cref="Descriptor.Name" /> or with this name in <see cref="Descriptor.Aliases" />, or the variant with this description.</description>
///         </item>
///     </list>
///     <para>Names and keys are case-sensitive. In a key, a backslash precedes each backslash and each quotation mark that encloses the key.</para>
/// </remarks>
/// <example>
///     <code>
///     var path = MemberPath.Parse("GetLayers()[0].Width");
///     var members = LookupComposer.DecomposeMembers(value, [path]);
///     </code>
/// </example>
[PublicAPI]
public sealed class MemberPath
{
    private readonly string _text;

    private MemberPath(string text, IReadOnlyList<MemberPathStep> steps)
    {
        _text = text;
        Steps = steps;
    }

    internal IReadOnlyList<MemberPathStep> Steps { get; }

    /// <summary>
    ///     Converts a text to a path.
    /// </summary>
    /// <param name="text">The text of the path.</param>
    /// <returns>The path that the text describes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text" /> is <see langword="null" />.</exception>
    /// <exception cref="FormatException"><paramref name="text" /> isn't a path.</exception>
    public static MemberPath Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var parser = new MemberPathParser(text);
        if (!parser.TryParse())
        {
            throw new FormatException($"The text '{text}' isn't a path. The error is at position {parser.Position}");
        }

        return new MemberPath(parser.FullText, parser.Steps);
    }

    /// <summary>
    ///     Converts a text to a path and returns a value that indicates whether the conversion succeeded.
    /// </summary>
    /// <param name="text">The text of the path.</param>
    /// <param name="path">The path that the text describes, or <see langword="null" /> if the conversion failed.</param>
    /// <returns><see langword="true" /> if <paramref name="text" /> is a path; otherwise, <see langword="false" />.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, [NotNullWhen(true)] out MemberPath? path)
    {
        path = null;
        if (text is null)
        {
            return false;
        }

        var parser = new MemberPathParser(text);
        if (!parser.TryParse())
        {
            return false;
        }

        path = new MemberPath(parser.FullText, parser.Steps);
        return true;
    }

    /// <summary>
    ///     Returns the full text of the path.
    /// </summary>
    /// <returns>The text with the parentheses of the parsed text and with the keys in double quotation marks. <see cref="Parse" /> converts it to a path with the same steps.</returns>
    public override string ToString()
    {
        return _text;
    }
}
