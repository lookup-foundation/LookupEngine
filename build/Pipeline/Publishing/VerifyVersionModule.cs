using Build.Pipeline.Versioning;
using ModularPipelines.Context;
using Octokit;
using Shouldly;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the pipeline step that stops the release of a published version.
/// </summary>
/// <remarks>
///     A version is published when GitHub has its release, because <see cref="PublishGitHubModule" /> creates the release after the push of the packages.
///     The step fails before <see cref="PublishNuGetPackageModule" /> pushes the first package.
/// </remarks>
[DependsOn<ResolveVersioningModule>]
public sealed class VerifyVersionModule : Module
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var versioning = versioningResult.Value;

        var hasRelease = await HasReleaseAsync(context, versioning.Version);
        hasRelease.ShouldBeFalse(
            $"Cannot publish version {versioning.Version}. GitHub already has its release. Set the next version as the Releases section of CONTRIBUTING.md describes.");
    }

    private static async Task<bool> HasReleaseAsync(IModuleContext context, string version)
    {
        var repositoryInfo = context.Tools.GitHub.RepositoryInfo;

        try
        {
            await context.Tools.GitHub.Client.Repository.Release.Get(repositoryInfo.Owner,
                repositoryInfo.RepositoryName, version);
            return true;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }
}
