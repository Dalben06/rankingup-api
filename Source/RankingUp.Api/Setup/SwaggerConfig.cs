using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace RankingUp.Api.Setup
{
    public static class SwaggerConfig
    {
        private const string BearerScheme = "Bearer";

        /// <summary>Swagger with the "Authorize" button: paste the token from <c>POST /api/tokens</c>.</summary>
        public static void AddSwaggerConfiguration(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
                {
                    Description = "The access token from POST /api/tokens.",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                });
                options.OperationFilter<BearerRequirementFilter>();
            });
        }

        /// <summary>Marks only the endpoints that require a signed-in user.</summary>
        private sealed class BearerRequirementFilter : IOperationFilter
        {
            public void Apply(OpenApiOperation operation, OperationFilterContext context)
            {
                var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
                if (!metadata.OfType<IAuthorizeData>().Any() || metadata.OfType<IAllowAnonymous>().Any())
                    return;

                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [],
                });
            }
        }
    }
}
