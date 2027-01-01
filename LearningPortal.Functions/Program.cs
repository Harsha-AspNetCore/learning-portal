using System.Text.Json;
using Azure.Identity;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.Azure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenTelemetry;
using OpenTelemetry;
using OpenTelemetry.Resources;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// The distro in the worker, as in Section 27: only when Application Insights is configured.
if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseMicrosoftOpenTelemetry(options =>
        {
            options.Exporters = ExportTarget.AzureMonitor;
        })
        .ConfigureResource(resource => resource.AddEnvironmentVariableDetector())
        .WithTracing(tracing => tracing.AddSource(EnrollmentTelemetry.Source.Name));

    builder.Logging.AddOpenTelemetry(options =>
    {
        options.IncludeScopes = true;
    });
}

// One credential for every Azure call from our own code, as in the API: AZURE_TOKEN_CREDENTIALS picks it.
var credential = new DefaultAzureCredential(DefaultAzureCredential.DefaultEnvironmentVariableName);

// Every Azure SDK client that this app registers shares that one credential.
builder.Services.AddAzureClients(clients =>
{
    clients.UseCredential(credential);

    // The certificates' storage: the same account as the CourseStorage connection, signed in with our credential.
    clients.AddBlobServiceClient(new Uri(builder.Configuration["CourseStorage:blobServiceUri"]!));
});

builder.Services.AddDbContext<LearningDbContext>(options =>
    options.UseAzureSql(
        builder.Configuration.GetConnectionString("LearningDb"),
        sql => sql.EnableRetryOnFailure()));

// The reviews' account, the same way as in the API: on our machines, ReviewsCosmos is the emulator's connection string,
// which the trigger uses too; in Azure, ReviewsCosmos__accountEndpoint and our credential.
builder.Services.AddSingleton(services =>
{
    var options = new CosmosClientOptions
    {
        UseSystemTextJsonSerializerWithOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    };

    var emulatorConnection = builder.Configuration["ReviewsCosmos"];
    if (!string.IsNullOrEmpty(emulatorConnection))
    {
        options.ConnectionMode = ConnectionMode.Gateway;
        return new CosmosClient(emulatorConnection, options);
    }

    return new CosmosClient(builder.Configuration["ReviewsCosmos:accountEndpoint"], credential, options);
});

// Email, as in Section 16: the Mail settings, and SmtpEmailNotifier behind our own IEmailNotifier.
builder.Services.AddOptions<MailOptions>().BindConfiguration("Mail");
builder.Services.AddSingleton<IEmailNotifier, SmtpEmailNotifier>();

builder.Build().Run();
