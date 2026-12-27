using Build.Pipeline.Versioning;
using Microsoft.Extensions.Logging;
using ModularPipelines.Context;
using ModularPipelines.Git.Options;
using ModularPipelines.Options;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the pipeline step that reads the section of the version from <c>CHANGELOG.md</c>.
/// </summary>
/// <remarks>
///     The step returns the section with a link to the comparison with the previous tag.
///     If the changelog has no section for the version, the step returns an empty text.
/// </remarks>
[DependsOn<ResolveVersioningModule>]
public sealed partial class ReadChangelogModule : Module<string>
{
    /// <summary>
    ///     The start of the heading of a version.
    /// </summary>
    private const string VersionHeadingPrefix = "# ";

    /// <inheritdoc />
    protected override async Task<string> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var versioning = versioningResult.Value;

        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var changelogFile = repository.Root.GetFile("CHANGELOG.md");
        var changelog = await changelogFile.ReadAsync(cancellationToken);

        var section = ReadSection(changelog, versioning.Version);
        if (section.Length == 0)
        {
            LogSectionMissing(context.Logger, versioning.Version);
            return string.Empty;
        }

        var previousTag = await GetPreviousTagAsync(context, cancellationToken);
        if (previousTag.Length == 0)
        {
            return section;
        }

        return
            $"{section}\n\n**Full changelog**: https://github.com/{context.Tools.GitHub.RepositoryInfo.Identifier}/compare/{previousTag}...{versioning.Version}";
    }

    /// <summary>
    ///     Reads the lines between the heading of the version and the heading of the previous version.
    /// </summary>
    /// <returns>The text without the empty lines around it, or an empty text if the changelog has no heading of the version.</returns>
    private static string ReadSection(string changelog, string version)
    {
        var lines = changelog
            .ReplaceLineEndings("\n")
            .Split('\n')
            .SkipWhile(line => line != $"{VersionHeadingPrefix}{version}")
            .Skip(1)
            .TakeWhile(line => !line.StartsWith(VersionHeadingPrefix, StringComparison.Ordinal));

        return string.Join('\n', lines).Trim('\n');
    }

    /// <summary>
    ///     Finds the nearest tag before the released commit.
    /// </summary>
    /// <returns>The name of the tag, or an empty text if no earlier commit has a tag.</returns>
    private static async Task<string> GetPreviousTagAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var describeResult = await context.Tools.Git.Commands.History.DescribeAsync(
            new GitDescribeOptions
            {
                Tags = true,
                Abbrev = "0",
                Arguments = ["HEAD^"]
            },
            new CommandExecutionOptions
            {
                ThrowOnNonZeroExitCode = false,
                Logging = CommandLoggingOptions.Silent
            }, cancellationToken);

        return describeResult.StandardOutput.Trim();
    }

    [LoggerMessage(LogLevel.Warning,
        "The changelog has no section for version {Version}; GitHub generates the release notes")]
    private static partial void LogSectionMissing(ILogger logger, string version);
}
