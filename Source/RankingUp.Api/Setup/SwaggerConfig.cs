using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi;
using RankingUp.Api.Errors;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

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
                options.OperationFilter<ErrorResponsesFilter>();
                // Nullable in the document only what is nullable in C#; allOf lets a reference to a schema be nullable.
                options.SupportNonNullableReferenceTypes();
                options.UseAllOfToExtendReferenceSchemas();
                options.SchemaFilter<NullablePropertyFilter>();
            });
        }

        /// <summary>
        /// Keeps a <c>string?</c> property nullable even with <c>[Required]</c>: that attribute validates the request, but
        /// the same view model is also a response, where the value can be null (e.g. the phone of a new account's player).
        /// </summary>
        private sealed class NullablePropertyFilter : ISchemaFilter
        {
            public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
            {
                if (schema is OpenApiSchema property && context.MemberInfo is PropertyInfo member
                    && new NullabilityInfoContext().Create(member).ReadState == NullabilityState.Nullable)
                    property.Type |= JsonSchemaType.Null;
            }
        }

        /// <summary>
        /// Declares the error envelope for the statuses an action can answer: 400 and 500 always, 401 when it requires
        /// a signed-in user and 429 when it is rate limited. The success type comes from the action's return type.
        /// </summary>
        private sealed class ErrorResponsesFilter : IOperationFilter
        {
            public void Apply(OpenApiOperation operation, OperationFilterContext context)
            {
                var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;

                AddError(operation, context, "400", "Bad Request");
                if (RequiresSignIn(metadata))
                    AddError(operation, context, "401", "Unauthorized");
                if (metadata.OfType<EnableRateLimitingAttribute>().Any())
                    AddError(operation, context, "429", "Too Many Requests");
                AddError(operation, context, "500", "Internal Server Error");
            }

            private static void AddError(OpenApiOperation operation, OperationFilterContext context, string status, string description)
            {
                operation.Responses ??= [];
                operation.Responses[status] = new OpenApiResponse
                {
                    Description = description,
                    Content = new Dictionary<string, IOpenApiMediaType>
                    {
                        ["application/json"] = new OpenApiMediaType
                        {
                            Schema = context.SchemaGenerator.GenerateSchema(typeof(ErrorEnvelope), context.SchemaRepository),
                        },
                    },
                };
            }
        }

        private static bool RequiresSignIn(IList<object> metadata)
            => metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();

        /// <summary>Marks only the endpoints that require a signed-in user.</summary>
        private sealed class BearerRequirementFilter : IOperationFilter
        {
            public void Apply(OpenApiOperation operation, OperationFilterContext context)
            {
                if (!RequiresSignIn(context.ApiDescription.ActionDescriptor.EndpointMetadata))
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
