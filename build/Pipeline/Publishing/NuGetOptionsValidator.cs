using Microsoft.Extensions.Options;

namespace Build.Pipeline.Publishing;

/// <summary>
///     Represents the validator of the options of the NuGet feed of the organization.
/// </summary>
[OptionsValidator]
internal sealed partial class NuGetOptionsValidator : IValidateOptions<NuGetOptions>;
