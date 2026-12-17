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
                "RankingUp.Api")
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

    /// <remarks>SignalR lives in the API; the application sends live updates through <c>ISessionLiveUpdates</c>.</remarks>
    [TestMethod]
    public void Application_does_not_depend_on_aspnetcore()
    {
        var result = Types.InAssembly(Projects.Application)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.AspNetCore")
            .GetResult();

        ArchitectureResult.AssertSuccess(result);
    }
}
