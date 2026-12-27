using System.Text.Json;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.Options;

namespace Build.Pipeline.Versioning;

/// <summary>
///     Represents the pipeline step that resolves the version of the build from the Git history.
/// </summary>
/// <remarks>The GitVersion tool of the tool manifest calculates the version by the rules of <c>GitVersion.yml</c>.</remarks>
public sealed class ResolveVersioningModule : Module<ResolveVersioningResult>
{
    /// <inheritdoc />
    protected override async Task<ResolveVersioningResult> ExecuteAsync(IModuleContext context,
        CancellationToken cancellationToken)
    {
        var versioning = await CreateFromGitVersioningAsync(context, cancellationToken);

        context.Summary.KeyValue("Build", "Version", versioning.Version);
        return versioning;
    }

    /// <summary>
    ///     Resolves the versions from the variables that GitVersion calculates.
    /// </summary>
    private static async Task<ResolveVersioningResult> CreateFromGitVersioningAsync(IModuleContext context,
        CancellationToken cancellationToken)
    {
        using var gitVersion = await RunGitVersionAsync(context, cancellationToken);
        var variables = gitVersion.RootElement;

        return new ResolveVersioningResult
        {
            Version = variables.GetProperty("SemVer").GetString()!,
            VersionPrefix = variables.GetProperty("MajorMinorPatch").GetString()!,
            VersionSuffix = variables.GetProperty("PreReleaseTag").GetString()!
        };
    }

    /// <summary>
    ///     Restores the tools of the tool manifest and runs GitVersion in the repository root.
    /// </summary>
    /// <returns>The JSON document of the variables that GitVersion calculates.</returns>
    private static async Task<JsonDocument> RunGitVersionAsync(IModuleContext context,
        CancellationToken cancellationToken)
    {
        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var executionOptions = new CommandExecutionOptions
        {
            WorkingDirectory = repository.Root.Path
        };

        await context.Tools.DotNet.Tool.RestoreAsync(new DotNetToolRestoreOptions(), executionOptions,
            cancellationToken);

        var gitVersionResult = await context.Tools.DotNet.Tool.RunAsync(new DotNetToolRunOptions("dotnet-gitversion")
        {
            ToolArguments = ["/output", "json"]
        }, executionOptions, cancellationToken);

        return JsonDocument.Parse(gitVersionResult.StandardOutput);
    }
}
