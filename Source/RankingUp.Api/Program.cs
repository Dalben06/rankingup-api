using RankingUp.Api.Errors;
using RankingUp.Api.Setup;

var migrate = MigrateCommand.IsRequested(args);
var builder = WebApplication.CreateBuilder(migrate ? [] : args);

var connectionString = builder.Configuration["DatabaseContext:ConnectionString"];
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("DatabaseContext:ConnectionString must be configured.");

if (migrate)
{
    using var loggerFactory = LoggerFactory.Create(logging => logging
        .AddConfiguration(builder.Configuration.GetSection("Logging"))
        .AddSimpleConsole());
    return MigrateCommand.Run(args[1..], connectionString, builder.Environment, loggerFactory);
}

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = ErrorResponse.InvalidModelState;
        // Bodiless client errors (e.g. 415) get the error envelope from UseStatusCodePages, not ProblemDetails.
        options.SuppressMapClientErrors = true;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerConfiguration();
builder.Services.AddSignalR();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");
builder.Services.RegisterServices(builder.Configuration);
builder.Services.AddReverseProxy(builder.Configuration);
builder.Services.AddRateLimits(builder.Configuration);
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()));

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages(FrameworkErrors.WriteEnvelopeAsync);

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
// No HTTPS redirection: the container only speaks HTTP, and HTTPS is enforced before requests reach it (step 4.1a).
app.UseCors();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHubs();
app.MapHealthEndpoints();
app.Run();
return 0;

/// <summary>Exposed so the journeys can host the API with <c>WebApplicationFactory</c>.</summary>
public partial class Program;
