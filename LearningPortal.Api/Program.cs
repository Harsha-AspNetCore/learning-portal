using System.Text.Json;
using Azure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.StackExchangeRedis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using Microsoft.Identity.Web;
using Microsoft.OpenTelemetry;
using OpenTelemetry.Resources;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// The OpenTelemetry distro, as in Section 27: only when Application Insights is configured, so never on our machines.
if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.UseMicrosoftOpenTelemetry(options =>
    {
        options.Exporters = ExportTarget.AzureMonitor;
    });

    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("learning-api", serviceVersion: AppVersion.Current))
        .WithTracing(tracing => tracing.AddSource(EnrollmentTelemetry.Source.Name));

    builder.Logging.AddOpenTelemetry(options =>
    {
        options.IncludeScopes = true;
    });
}

// One credential for every Azure call: AZURE_TOKEN_CREDENTIALS picks dev on our machines
// and ManagedIdentityCredential in Azure, where AZURE_CLIENT_ID names the environment's identity.
var credential = new DefaultAzureCredential(DefaultAzureCredential.DefaultEnvironmentVariableName);

var serviceBusSettings = builder.Configuration.GetSection("ServiceBus");

builder.Services.AddAzureClients(clients =>
{
    clients.UseCredential(credential);

    // The retry settings that every Azure SDK client gets, as in Section 4.
    clients.ConfigureDefaults(builder.Configuration.GetSection("AzureDefaults"));

    // The course files: Azurite's connection string on our machines, the account's blob endpoint (serviceUri) in Azure.
    clients.AddBlobServiceClient(builder.Configuration.GetSection("Storage"));

    if (serviceBusSettings.GetValue<bool>("UseEmulator"))
    {
        clients.AddServiceBusClient(serviceBusSettings["EmulatorConnectionString"])
            .ConfigureOptions(options =>
            {
                options.RetryOptions.MaxRetries = 2;
                options.RetryOptions.TryTimeout = TimeSpan.FromSeconds(10);
            });
    }
    else
    {
        clients.AddServiceBusClientWithNamespace(serviceBusSettings["FullyQualifiedNamespace"])
            .ConfigureOptions(options =>
            {
                options.RetryOptions.MaxRetries = 2;
                options.RetryOptions.TryTimeout = TimeSpan.FromSeconds(10);
            });
    }
});

builder.Services.AddDbContext<LearningDbContext>(options =>
    options.UseAzureSql(
        builder.Configuration.GetConnectionString("LearningDb"),
        sql => sql.EnableRetryOnFailure()));

// The catalog cache: HybridCache, with Azure Managed Redis as its second layer, as in Section 12.
// Without a Redis connection string, HybridCache keeps only its memory layer.
var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrEmpty(redisConnection))
{
    var redisOptions = ConfigurationOptions.Parse(redisConnection);

    // A missing or slow Redis can never hold a catalog request for seconds.
    redisOptions.BacklogPolicy = BacklogPolicy.FailFast;
    redisOptions.AsyncTimeout = 1000;

    if (builder.Configuration.GetValue<bool>("Redis:UseEntraId"))
    {
        await redisOptions.ConfigureForAzureWithTokenCredentialAsync(credential);
    }

    var redis = await ConnectionMultiplexer.ConnectAsync(redisOptions);
    builder.Services.AddSingleton<IConnectionMultiplexer>(redis);

    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.ConnectionMultiplexerFactory = () => Task.FromResult<IConnectionMultiplexer>(redis);
        options.InstanceName = "learning:";
    });
}

builder.Services.AddHybridCache();
builder.Services.AddScoped<CatalogCache>();

// The reviews, in Cosmos DB, as in Section 11: the emulator with its well-known key in Development,
// and the account's endpoint with our credential in Azure.
builder.Services.AddSingleton(services =>
{
    var options = new CosmosClientOptions
    {
        UseSystemTextJsonSerializerWithOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    };

    if (builder.Environment.IsDevelopment())
    {
        options.ConnectionMode = ConnectionMode.Gateway;
        return new CosmosClient(builder.Configuration["Reviews:EmulatorConnectionString"], options);
    }

    return new CosmosClient(builder.Configuration["Reviews:Endpoint"], credential, options);
});

builder.Services.AddSingleton<EnrollmentMessages>();
builder.Services.AddScoped<StudentDirectory>();
builder.Services.AddHostedService<IdempotencyRecordCleanup>();
builder.Services.AddHostedService<OutboxPublisher>();

// The payment provider, from Section 28, with its resilience handler. Payments:Enabled switches it off:
// every course is free in the first term, so CreateAsync never charges while the setting is false.
builder.Services.AddHttpClient<PaymentsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Payments:BaseUrl"]!);
})
// Microsoft's defaults here, not Section 28's demo values: those open the breaker after five calls on one
// machine, but in production a short blip at low traffic would open it and fail good charges after the
// provider recovers.
.AddStandardResilienceHandler();

// The catalog's page size, validated when the app starts.
builder.Services.AddOptions<CatalogOptions>()
    .BindConfiguration("Catalog")
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Two user schemes, and no default one: students from the external tenant, staff from the staff tenant.
builder.Services.AddAuthentication()
    .AddMicrosoftIdentityWebApi(builder.Configuration, "ExternalId", "Students");

builder.Services.AddAuthentication()
    .AddMicrosoftIdentityWebApi(builder.Configuration, "AzureAd", "Staff");

builder.Services.Configure<JwtBearerOptions>("Staff", options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters.RoleClaimType = "roles";
});

// The scope says that the React app may act for the user; the role says that the user may do this job.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Student", policy => policy
        .AddAuthenticationSchemes("Students")
        .RequireScope("Enrollments.ReadWrite"))
    .AddPolicy("Instructor", policy => policy
        .AddAuthenticationSchemes("Staff")
        .RequireScope("Courses.Manage")
        .RequireRole("Instructor"))
    .AddPolicy("Admin", policy => policy
        .AddAuthenticationSchemes("Staff")
        .RequireScope("Courses.Manage")
        .RequireRole("Admin"))
    .SetFallbackPolicy(new AuthorizationPolicyBuilder("Students", "Staff")
        .RequireAuthenticatedUser()
        .Build());

builder.Services.AddHealthChecks()
    .AddDbContextCheck<LearningDbContext>("sql")
    .AddCheck<ServiceBusHealthCheck>("servicebus", timeout: TimeSpan.FromSeconds(10));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// The React app's origins: the dev server on our machines, the Static Web App's address in Azure.
builder.Services.AddCors(options =>
{
    options.AddPolicy("LearningWeb", policy =>
    {
        policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// On our machines: the migration, the sample students and Ethan's reset. In Azure, the pipeline applies the migrations.
// Every environment opens the database once at startup, so that the first request doesn't wait for EF Core's model.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
    if (app.Environment.IsDevelopment())
    {
        await db.Database.MigrateAsync();
        await DevelopmentData.SeedAsync(db, app.Logger);
    }

    await db.Courses.AnyAsync();
}

// Swagger is mapped in every environment, only for learning, so that it opens in Azure too.
app.UseSwagger();
app.UseSwaggerUI();

// No UseHttpsRedirection: Container Apps' ingress takes HTTPS and forwards plain HTTP to port 8080.

app.UseCors("LearningWeb");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription().AllowAnonymous();

CourseEndpoints.Map(app);
CourseFileEndpoints.Map(app);
EnrollmentEndpoints.Map(app);
StaffCourseEndpoints.Map(app);
StaffEnrollmentEndpoints.Map(app);
ProgressEndpoints.Map(app);
ReviewEndpoints.Map(app);
StatusEndpoints.Map(app);

app.MapHealthChecks("/health").AllowAnonymous();

app.Run();
