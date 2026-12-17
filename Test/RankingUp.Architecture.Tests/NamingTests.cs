using NetArchTest.Rules;

namespace RankingUp.Architecture.Tests;

[TestClass]
public class NamingTests
{
    [TestMethod]
    public void Interfaces_start_with_I()
    {
        var result = Types.InAssemblies(Projects.All)
            .That().AreInterfaces()
            .Should().HaveNameStartingWith("I")
            .GetResult();

        ArchitectureResult.AssertSuccess(result);
    }

    [TestMethod]
    public void Base_classes_are_abstract()
    {
        var result = Types.InAssemblies(Projects.All)
            .That().AreClasses().And().HaveNameStartingWith("Base")
            .Should().BeAbstract()
            .GetResult();

        ArchitectureResult.AssertSuccess(result);
    }
}
