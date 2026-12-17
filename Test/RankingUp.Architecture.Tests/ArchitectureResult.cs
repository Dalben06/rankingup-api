namespace RankingUp.Architecture.Tests;

internal static class ArchitectureResult
{
    public static void AssertSuccess(NetArchTest.Rules.TestResult result) =>
        Assert.IsTrue(result.IsSuccessful,
            "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []));
}
