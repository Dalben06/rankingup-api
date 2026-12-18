using RankingUp.Domain.Common;
using System.Reflection;

namespace RankingUp.Api.Errors
{
    /// <summary>
    /// Every error code the API can send: the public constants of the <c>*Errors</c> catalogs, one per context, in the
    /// domain and in the API (tech plan decision 15). <c>doc/error-codes.md</c> lists the same codes for the apps.
    /// </summary>
    public static class ErrorCatalog
    {
        public static readonly IReadOnlyList<ErrorCode> All = [.. Load(typeof(Entity).Assembly, typeof(ErrorCatalog).Assembly)];

        private static readonly HashSet<string> Codes = [.. All.Select(error => error.Code)];

        public static bool Contains(string code) => Codes.Contains(code);

        private static IEnumerable<ErrorCode> Load(params Assembly[] assemblies)
            => from type in assemblies.SelectMany(assembly => assembly.GetTypes())
               where type.IsClass && type.IsAbstract && type.IsSealed && type.Name.EndsWith("Errors", StringComparison.Ordinal)
               from field in type.GetFields(BindingFlags.Public | BindingFlags.Static)
               where field.IsLiteral && field.FieldType == typeof(string)
               select new ErrorCode(type.Name, field.Name, (string)field.GetRawConstantValue()!);
    }

    /// <summary>One constant of an error catalog.</summary>
    public sealed record ErrorCode(string Catalog, string Name, string Code);
}
