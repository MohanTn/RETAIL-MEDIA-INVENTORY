using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using RetailMedia.AvailabilityEngine.Api.Filters;
using RetailMedia.AvailabilityEngine.Api.Middleware;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Repositories;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.EntityFramework;
using RetailMedia.AvailabilityEngine.EntityFramework.Repositories;
using RetailMedia.AvailabilityEngine.EntityFramework.Services;
using RetailMedia.AvailabilityEngine.EntityFramework.Strategies;

var builder = WebApplication.CreateBuilder(args);

// --- Database ---
var connectionString = builder.Configuration["CONNECTION_STRING"] ?? "Data Source=availability.db";
var providerName = builder.Configuration["DB_PROVIDER"] ?? "sqlite";

builder.Services.AddAvailabilityEngineEf(connectionString, providerName);

// --- Tenant Context (scoped per-request) ---
builder.Services.AddScoped<TenantContext>();
builder.Services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());

// --- Availability Query Strategy ---
builder.Services.AddScoped<IAvailabilityQueryStrategy>(sp =>
{
    var db = sp.GetRequiredService<AvailabilityDbContext>();
    return providerName.ToLowerInvariant() switch
    {
        "postgresql" => (IAvailabilityQueryStrategy)new PostgreSqlAvailabilityStrategy(db),
        "sqlserver" => new SqlServerAvailabilityStrategy(db),
        _ => new SqliteAvailabilityStrategy(db)
    };
});

// --- Caching ---
var cacheProvider = builder.Configuration["CACHE_PROVIDER"] ?? "memory";
var cacheTtl = int.TryParse(builder.Configuration["CACHE_TTL_SECONDS"], out var ttl) ? ttl : 300;

if (cacheProvider.Equals("redis", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddStackExchangeRedisCache(opts =>
        opts.Configuration = builder.Configuration["REDIS_CONNECTION_STRING"]);
}
else
{
    builder.Services.AddDistributedMemoryCache();
}
builder.Services.AddMemoryCache();

// --- Domain Services ---
builder.Services.AddScoped<AvailabilityEngineService>();
builder.Services.AddScoped<IAvailabilityEngine>(sp =>
    new CachedAvailabilityEngine(
        sp.GetRequiredService<AvailabilityEngineService>(),
        sp.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>(),
        sp.GetRequiredService<ITenantContext>(),
        sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<CachedAvailabilityEngine>>(),
        cacheTtl));

builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IHierarchyService, HierarchyService>();
builder.Services.AddScoped<IPlacementTypeService, PlacementTypeService>();
builder.Services.AddScoped<IPlanogramService, PlanogramService>();
builder.Services.AddScoped<IInsightsSummaryRepository, InsightsSummaryRepository>();
builder.Services.AddScoped<IInsightsService, InsightsService>();
builder.Services.AddScoped<IApiKeyService, ApiKeyService>();

// --- API ---
builder.Services.AddControllers();
builder.Services.AddScoped<ScopeAuthorizationFilter>();

// --- OpenAPI / Swagger (T20) ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Retail Media Availability Engine API",
        Version = "v1",
        Description = "Open-source retail media inventory management engine — availability, bookings, planogram, and insights.",
        Contact = new OpenApiContact { Name = "Retail Media OSS", Url = new Uri("https://github.com/retail-media-oss/availability-engine") },
        License = new OpenApiLicense { Name = "MIT" }
    });

    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = "X-Api-Key",
        Description = "API key issued via POST /api/v1/admin/tenants/{tenantId}/api-keys"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" } },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath)) c.IncludeXmlComments(xmlPath);
});

// --- Response Compression ---
builder.Services.AddResponseCompression(opts => opts.EnableForHttps = true);

var app = builder.Build();

// --- Middleware Pipeline ---
app.UseResponseCompression();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<FinancialDataProtectionMiddleware>();
app.UseMiddleware<TenantAuthMiddleware>();

// Swagger UI only in Development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Retail Media Availability Engine v1"));
}

// --- Auto migrate if enabled ---
var autoMigrate = builder.Configuration["AUTO_MIGRATE"];
if (string.Equals(autoMigrate, "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AvailabilityDbContext>();
    await db.Database.MigrateAsync();
}

app.MapControllers();
app.Run();

public partial class Program { } // Required for WebApplicationFactory in integration tests
