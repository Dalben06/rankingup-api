using System.Reflection;
using RankingUp.Api.Setup;
using RankingUp.Application.Common.ViewModels;
using RankingUp.Domain.Common;
using RankingUp.Infrastructure.Persistence;

namespace RankingUp.Architecture.Tests;

/// <summary>The four projects of tech plan decision 1.</summary>
internal static class Projects
{
    public static readonly Assembly Domain = typeof(BaseEntity).Assembly;
    public static readonly Assembly Application = typeof(BaseViewModel).Assembly;
    public static readonly Assembly Infrastructure = typeof(DapperRepository).Assembly;
    public static readonly Assembly Api = typeof(GlobalExceptionHandler).Assembly;

    public static readonly Assembly[] All = [Domain, Application, Infrastructure, Api];
}
