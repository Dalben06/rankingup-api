using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.RegularExpressions;
using RankingUp.Api.Errors;

namespace RankingUp.Architecture.Tests;

/// <summary>
/// The error catalogs (tech plan decision 15, plan step 3.4b and gap 3): codes in the <c>context.rule_snake_case</c>
/// format, each one defined once, and <c>doc/error-codes.md</c>, the list the apps translate, in sync with them.
/// </summary>
[TestClass]
public partial class ErrorCatalogTests
{
    private const string ErrorCodesDocument = "doc/error-codes.md";

    [TestMethod]
    public void There_is_one_catalog_per_context()
    {
        var catalogs = ErrorCatalog.All.Select(error => error.Catalog).Distinct().Order().ToArray();

        CollectionAssert.AreEqual(
            new[] { "AccountErrors", "AuthErrors", "ClubErrors", "MatchErrors", "PlayerErrors", "RequestErrors", "ServerErrors",
                "SessionErrors", "SportErrors" },
            catalogs);
    }

    [TestMethod]
    public void Codes_follow_context_rule_snake_case_with_the_catalog_context()
    {
        var wrong = ErrorCatalog.All
            .Where(error => !CodeFormat().IsMatch(error.Code)
                || error.Code.Split('.')[0] != error.Catalog[..^"Errors".Length].ToLowerInvariant())
            .Select(error => $"{error.Catalog}.{error.Name} = '{error.Code}'")
            .ToList();

        Assert.IsEmpty(wrong, $"Codes out of the format: {string.Join(", ", wrong)}");
    }

    [TestMethod]
    public void Each_code_is_defined_once()
    {
        var repeated = ErrorCatalog.All
            .GroupBy(error => error.Code)
            .Where(group => group.Count() > 1)
            .Select(group => $"'{group.Key}' in {string.Join(" and ", group.Select(error => $"{error.Catalog}.{error.Name}"))}")
            .ToList();

        Assert.IsEmpty(repeated, $"Repeated codes: {string.Join(", ", repeated)}");
    }

    [TestMethod]
    public void Shape_validation_reports_catalog_codes()
    {
        var wrong = Projects.Application.GetTypes()
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .SelectMany(property => property.GetCustomAttributes<ValidationAttribute>()
                    .Where(attribute => attribute.ErrorMessage is null || !ErrorCatalog.Contains(attribute.ErrorMessage))
                    .Select(attribute => $"{type.Name}.{property.Name} [{attribute.GetType().Name}] = '{attribute.ErrorMessage}'")))
            .ToList();

        Assert.IsEmpty(wrong, $"Validation messages that are not catalog codes: {string.Join(", ", wrong)}");
    }

    [TestMethod]
    public void The_error_codes_document_lists_every_code_once()
    {
        var documented = DocumentRow().Matches(File.ReadAllText(Path.Combine(RepositoryRoot(), ErrorCodesDocument)))
            .Select(match => match.Groups["code"].Value)
            .ToList();
        var codes = ErrorCatalog.All.Select(error => error.Code).ToList();

        var missing = codes.Except(documented).ToList();
        var unknown = documented.Except(codes).ToList();
        var repeated = documented.GroupBy(code => code).Where(group => group.Count() > 1).Select(group => group.Key).ToList();

        Assert.IsEmpty(missing, $"Missing in {ErrorCodesDocument}: {string.Join(", ", missing)}");
        Assert.IsEmpty(unknown, $"In {ErrorCodesDocument} but in no catalog: {string.Join(", ", unknown)}");
        Assert.IsEmpty(repeated, $"Listed twice in {ErrorCodesDocument}: {string.Join(", ", repeated)}");
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "RankingUp.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("RankingUp.sln not found above the test output.");
    }

    [GeneratedRegex("^[a-z]+\\.[a-z0-9]+(_[a-z0-9]+)*$")]
    private static partial Regex CodeFormat();

    /// <summary>A table row whose first cell is a code in backticks.</summary>
    [GeneratedRegex("^\\| `(?<code>[^`]+)` \\|", RegexOptions.Multiline)]
    private static partial Regex DocumentRow();
}
