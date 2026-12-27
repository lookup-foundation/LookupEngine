using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace LookupEngine.Paths;

/// <summary>
///     Converts a text to the steps of a <see cref="MemberPath" />
/// </summary>
internal sealed class MemberPathParser(string text)
{
    private readonly StringBuilder _fullText = new(text.Length);
    private readonly List<MemberPathStep> _steps = [];

    public IReadOnlyList<MemberPathStep> Steps => _steps;
    public string FullText => _fullText.ToString();

    /// <summary>
    ///     The position of the first unread character. After a failure, the position of the invalid character
    /// </summary>
    public int Position { get; private set; }

    public bool TryParse()
    {
        if (!TryRead('['))
        {
            if (!TryReadMember())
            {
                return false;
            }
        }
        else if (!TryReadItem())
        {
            return false;
        }

        while (Position < text.Length)
        {
            if (TryRead('.'))
            {
                _fullText.Append('.');
                if (!TryReadMember())
                {
                    return false;
                }
            }
            else if (!TryRead('[') || !TryReadItem())
            {
                return false;
            }
        }

        return true;
    }

    private bool TryReadMember()
    {
        var start = Position;
        while (Position < text.Length && text[Position] is not ('.' or '[' or ']' or '(' or ')' or '"' or '\''))
        {
            Position++;
        }

        var name = text.Substring(start, Position - start);
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length != name.Length)
        {
            Position = start;
            return false;
        }

        _steps.Add(new MemberPathStep.Member(name));
        _fullText.Append(name);

        if (!TryRead('('))
        {
            return true;
        }

        _fullText.Append("()");
        return TryRead(')');
    }

    private bool TryReadItem()
    {
        MemberPathStep? step;
        if (TryRead('"'))
        {
            if (!TryReadKey('"', out step))
            {
                return false;
            }
        }
        else if (TryRead('\''))
        {
            if (!TryReadKey('\'', out step))
            {
                return false;
            }
        }
        else if (!TryReadIndex(out step))
        {
            return false;
        }

        _steps.Add(step);
        _fullText.Append(step);
        return TryRead(']');
    }

    private bool TryReadIndex([NotNullWhen(true)] out MemberPathStep? step)
    {
        var start = Position;
        while (Position < text.Length && text[Position] is >= '0' and <= '9')
        {
            Position++;
        }

        if (!int.TryParse(text.Substring(start, Position - start), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            Position = start;
            step = null;
            return false;
        }

        step = new MemberPathStep.Item(index);
        return true;
    }

    private bool TryReadKey(char quote, [NotNullWhen(true)] out MemberPathStep? step)
    {
        var key = new StringBuilder();
        while (Position < text.Length)
        {
            if (TryRead(quote))
            {
                step = new MemberPathStep.Key(key.ToString());
                return true;
            }

            if (TryRead('\\') && (Position == text.Length || text[Position] is not ('\\' or '"' or '\'')))
            {
                break;
            }

            key.Append(text[Position]);
            Position++;
        }

        step = null;
        return false;
    }

    private bool TryRead(char character)
    {
        if (Position == text.Length || text[Position] != character)
        {
            return false;
        }

        Position++;
        return true;
    }
}
