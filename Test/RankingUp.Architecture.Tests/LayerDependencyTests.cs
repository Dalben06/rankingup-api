using NetArchTest.Rules;

namespace RankingUp.Architecture.Tests;

/// <summary>Dependency direction between the projects (tech plan decision 3).</summary>
[TestClass]
public class LayerDependencyTests
{
    [TestMethod]
    public void Domain_depends_on_no_other_project()
    {
        var result = Types.InAssembly(Projects.Domain)
            .ShouldNot()
            .HaveDependencyOnAny(
                "RankingUp.Application",
                "RankingUp.Infrastructure",
                "RankingUp.Api",
                "RankingUp.Background",
                "RankingUp.Club",
                "RankingUp.Player",
                "RankingUp.Sport",
                "RankingUp.Tournament")
            .GetResult();

        ArchitectureResult.AssertSuccess(result);
    }

    [TestMethod]
    public void Application_does_not_depend_on_infrastructure()
    {
        var result = Types.InAssembly(Projects.Application)
            .ShouldNot()
            .HaveDependencyOnAny("RankingUp.Infrastructure", "RankingUp.Api")
            .GetResult();

        ArchitectureResult.AssertSuccess(result);
    }
}
