using Altinn.Authorization.CommandLine.Shell;
using Altinn.Authorization.RepoCtl.Checks;
using Altinn.Authorization.RepoCtl.Model;

namespace Altinn.Authorization.RepoCtl.Tests.Checks;

public class DotnetFormatCheckTests
{
    [Fact]
    public async Task Formatting_SetsFormatTimeBuildOnlyForChildProcess()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var directory = Directory.CreateTempSubdirectory("repoctl-format-");
        var original = Environment.GetEnvironmentVariable("FormatTimeBuild");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "Fixture.csproj"), """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <TargetFramework Condition="'$(FormatTimeBuild)' != 'true'">missing-format-marker</TargetFramework>
                  </PropertyGroup>
                </Project>
                """, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "Example.cs"), """
                namespace Fixture;

                public class Example
                {
                }

                """, cancellationToken);

            // Without the marker, the project cannot load. This proves that formatting must see it.
            await Should.ThrowAsync<ProcessFailedException>(() => Command.Create("dotnet", "format", "--verify-no-changes")
                .WithEnvironmentVariable("FormatTimeBuild", null)
                .WithWorkingDirectory(directory.FullName)
                .ExecuteCaptured(cancellationToken));

            var repository = new AltinnRepository(
                directory,
                new AltinnRepositoryConfiguration { Name = "Fixture", RootKind = default },
                AltinnVerticalSet.CreateBuilder().ToImmutable());
            await foreach (var diagnostic in new DotnetFormatCheck().Check(repository, cancellationToken))
            {
                Assert.Fail(diagnostic.ToString());
            }

            Environment.GetEnvironmentVariable("FormatTimeBuild").ShouldBe(original);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
