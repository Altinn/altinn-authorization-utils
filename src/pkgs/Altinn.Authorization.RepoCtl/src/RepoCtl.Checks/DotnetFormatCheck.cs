using Altinn.Authorization.CommandLine.Shell;
using Altinn.Authorization.RepoCtl.Model;

namespace Altinn.Authorization.RepoCtl.Checks;

internal sealed class DotnetFormatCheck
    : ExternalToolCheck
{
    public override string CheckId
        => "dotnet-format";

    public override string CheckDisplayName
        => "Dotnet Code Formatting";

    protected override Command CreateCommand(AltinnRepository repository)
        => Command.Create("dotnet", "format", "--verify-no-changes")
            .WithEnvironmentVariable("FormatTimeBuild", "true")
            .WithWorkingDirectory(repository.RootDirectory.FullName);
}
