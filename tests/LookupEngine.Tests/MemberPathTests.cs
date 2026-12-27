namespace LookupEngine.Tests;

/// <summary>
///     Tests for the text of a <see cref="MemberPath" />.
/// </summary>
public sealed class MemberPathTests
{
    [Test]
    [Arguments("Name", "Name")]
    [Arguments("Owner.Name", "Owner.Name")]
    [Arguments("GetLayers()", "GetLayers()")]
    [Arguments("GetLayers()[0].Width", "GetLayers()[0].Width")]
    [Arguments("GetLayers[0]", "GetLayers[0]")]
    [Arguments("[12]", "[12]")]
    [Arguments("[007]", "[7]")]
    [Arguments("[0][1]", "[0][1]")]
    [Arguments("[\"Mark\"]", "[\"Mark\"]")]
    [Arguments("['Mark']", "[\"Mark\"]")]
    [Arguments("Parameters['Type Mark'].Value", "Parameters[\"Type Mark\"].Value")]
    [Arguments("HEX int", "HEX int")]
    [Arguments("['a.b[0]()']", "[\"a.b[0]()\"]")]
    [Arguments("['6\"']", "[\"6\\\"\"]")]
    [Arguments("[\"5'\"]", "[\"5'\"]")]
    [Arguments("""['5\' 6"']""", """["5' 6\""]""")]
    [Arguments("""['C:\\Temp']""", """["C:\\Temp"]""")]
    [Arguments("[\"\"]", "[\"\"]")]
    public async Task Parse_ValidText_ReturnsFullText(string text, string expectedText)
    {
        // Act
        var path = MemberPath.Parse(text);
        var isParsed = MemberPath.TryParse(text, out var parsedPath);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(path.ToString()).IsEqualTo(expectedText);
            await Assert.That(MemberPath.Parse(expectedText).ToString()).IsEqualTo(expectedText);
            await Assert.That(isParsed).IsTrue();
            await Assert.That(parsedPath!.ToString()).IsEqualTo(expectedText);
        }
    }

    [Test]
    [Arguments("", 0)]
    [Arguments(" ", 0)]
    [Arguments(".Name", 0)]
    [Arguments(" Name", 0)]
    [Arguments("Owner.", 6)]
    [Arguments("Owner..Name", 6)]
    [Arguments("Owner. Name", 6)]
    [Arguments("Owner.[0]", 6)]
    [Arguments("()", 0)]
    [Arguments("GetLayers(", 10)]
    [Arguments("GetLayers(1)", 10)]
    [Arguments("GetLayers()()", 11)]
    [Arguments("GetLayers()Name", 11)]
    [Arguments("[", 1)]
    [Arguments("[]", 1)]
    [Arguments("[0", 2)]
    [Arguments("[-1]", 1)]
    [Arguments("[ 1]", 1)]
    [Arguments("[1.5]", 2)]
    [Arguments("[99999999999]", 1)]
    [Arguments("[Mark]", 1)]
    [Arguments("[0]Name", 3)]
    [Arguments("['Mark]", 7)]
    [Arguments("['Mark\"]", 8)]
    [Arguments("['Mark'", 7)]
    [Arguments(@"['C:\Temp']", 5)]
    [Arguments(@"['Mark\", 7)]
    [Arguments("Name]", 4)]
    public async Task Parse_InvalidText_ThrowsWithPosition(string text, int position)
    {
        // Act
        var isParsed = MemberPath.TryParse(text, out var path);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(() => MemberPath.Parse(text)).ThrowsExactly<FormatException>().WithMessage($"The text '{text}' isn't a path. The error is at position {position}");
            await Assert.That(isParsed).IsFalse();
            await Assert.That(path).IsNull();
        }
    }

    [Test]
    public async Task Parse_Null_Throws()
    {
        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(() => MemberPath.Parse(null!)).ThrowsExactly<ArgumentNullException>();
            await Assert.That(MemberPath.TryParse(null, out _)).IsFalse();
        }
    }
}
