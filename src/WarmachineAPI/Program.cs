using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Formatting.Compact;
using WarmachineAPI.Data;
using WarmachineAPI.Models;
using WarmachineAPI.Services;

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<WarmachineDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IRepository<Faction>, EfRepository<Faction>>();
builder.Services.AddScoped<IRepository<UnitDefinition>, EfRepository<UnitDefinition>>();
builder.Services.AddScoped<IRepository<Map>, EfRepository<Map>>();
builder.Services.AddScoped<IRepository<TerrainFeature>, EfRepository<TerrainFeature>>();
builder.Services.AddScoped<IRepository<Army>, EfRepository<Army>>();
builder.Services.AddScoped<IRepository<ArmyEntry>, EfRepository<ArmyEntry>>();
builder.Services.AddScoped<IRepository<GameSession>, EfRepository<GameSession>>();
builder.Services.AddScoped<IRepository<GameParticipant>, EfRepository<GameParticipant>>();
builder.Services.AddScoped<IRepository<ModelInstance>, EfRepository<ModelInstance>>();
builder.Services.AddScoped<IRepository<Spell>, EfRepository<Spell>>();
builder.Services.AddScoped<IRepository<Ability>, EfRepository<Ability>>();
builder.Services.AddScoped<IRepository<DeploymentZone>, EfRepository<DeploymentZone>>();
builder.Services.AddScoped<IRepository<Scenario>, EfRepository<Scenario>>();
builder.Services.AddScoped<IRepository<ControlZone>, EfRepository<ControlZone>>();
builder.Services.AddScoped<IRepository<CombatLogEntry>, EfRepository<CombatLogEntry>>();
builder.Services.AddScoped<IRepository<Account>, EfRepository<Account>>();
builder.Services.AddScoped<IRepository<UnitAttachment>, EfRepository<UnitAttachment>>();
builder.Services.AddScoped<IRepository<Feat>, EfRepository<Feat>>();
builder.Services.AddScoped<IRepository<Campaign>, EfRepository<Campaign>>();
builder.Services.AddScoped<IRepository<CampaignScenario>, EfRepository<CampaignScenario>>();
builder.Services.AddScoped<IRepository<CampaignProgress>, EfRepository<CampaignProgress>>();
builder.Services.AddScoped<IRepository<CampaignResult>, EfRepository<CampaignResult>>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<WarmachineDbContext>();

const string CorsPolicyName = "Default";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicyName, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var apiKey = httpContext.Request.Headers["X-Api-Key"].FirstOrDefault();
        var partitionKey = apiKey ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            Window = TimeSpan.FromMinutes(1),
            PermitLimit = 100,
            QueueLimit = 0
        });
    });
});

builder.Services.AddResponseCaching();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Warmachine API",
        Version = "v1",
        Description = "A data-store API for running Warmachine-style tabletop games: factions, " +
            "unit catalogs, armies, boards, and live game/session state."
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WarmachineDbContext>();
    db.Database.Migrate();
}

app.UseExceptionHandler();

app.UseSerilogRequestLogging();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors(CorsPolicyName);

app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.UseResponseCaching();

app.MapControllers();

app.MapHealthChecks("/health").DisableRateLimiting();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).DisableRateLimiting();

try
{
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "WarmachineAPI terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
