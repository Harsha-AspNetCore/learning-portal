# 29.08 — source checkpoint

The finished code of lecture 29.08, "Course Videos and Files". Entry: **29.07**. It is also the start of the next lecture that types code, unless that lecture has a starter kit of its own.

`Checkpoint Changes.diff` holds the exact change from the entry, and `Checkpoint Manifest.json` lists the files.

## Environment

.NET SDK: any 10.0 version (compiled with 10.0.403). ASP.NET Core and EF Core 10, React 19 with TypeScript and Vite. Packages added in this course so far: Microsoft.OpenTelemetry 1.2.0; Microsoft.Azure.Functions.Worker.OpenTelemetry 1.2.0; Azure.Identity 1.21.0; Azure.Messaging.ServiceBus 7.21.0; Azure.Extensions.AspNetCore.Configuration.Secrets 1.5.2; Microsoft.Extensions.Azure 1.14.1; Microsoft.EntityFrameworkCore.SqlServer 10.0.15; Microsoft.EntityFrameworkCore.Design 10.0.15; Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore 10.0.15; Swashbuckle.AspNetCore 11.0.1; Microsoft.Azure.Functions.Worker 2.52.0; Microsoft.Azure.Functions.Worker.Sdk 2.1.0; Microsoft.Azure.Functions.Worker.Extensions.ServiceBus 5.24.0; Microsoft.Azure.Functions.Worker.Extensions.Http.AspNetCore 2.1.1; dotnet-ef (local tool) 10.0.15; react, react-dom 19.3.x; vite 8.3.x; Azure.Storage.Blobs 12.30.1 (API kit; Functions from 29.17-start); Microsoft.Extensions.Http.Resilience 11.0.0; Polly.Core (transitive) 8.4.2; Azure.Core (transitive) 1.63.0; Bicep API Microsoft.Consumption/budgets 2024-08-01; Microsoft.Identity.Web 4.19.0 (29.11, dotnet add package); Microsoft.Bcl.Cryptography 10.0.16 (keeps Microsoft.Identity.Web off the vulnerable 10.0.2); Microsoft.Extensions.Caching.Hybrid 10.11.0 (kit); Microsoft.Extensions.Caching.StackExchangeRedis 10.0.15 (kit); Microsoft.Azure.StackExchangeRedis 3.3.1 (kit); MailKit 5.0.0 (Functions kit, Section 16's SmtpEmailNotifier); Microsoft.Azure.Functions.Worker.Extensions.Storage.Blobs 6.8.2 (Functions kit); QuestPDF 2026.9.2 (29.17-start, Community license); Microsoft.Azure.Cosmos 3.64.0 (29.20-start); Newtonsoft.Json 13.0.4 (29.20-start, needed by Microsoft.Azure.Cosmos); Microsoft.Azure.Functions.Worker.Extensions.CosmosDB 4.16.1 (29.20-start); xunit.v3.mtp-off 4.0.3 (LearningPortal.Api.Tests, VSTest output for dotnet test); xunit.runner.visualstudio 4.0.1; Microsoft.NET.Test.Sdk 18.12.0; Unchanged from Sections 27 and 28 Azure.Identity 1.21.0, Azure.Messaging.ServiceBus 7.21.0, Microsoft.Extensions.Azure 1.14.1, Microsoft.EntityFrameworkCore.SqlServer and Design 10.0.15, Microsoft.Extensions.Http.Resilience 11.0.0, Microsoft.OpenTelemetry 1.2.0, Microsoft.Azure.Functions.Worker 2.52.0, Worker.Sdk 2.1.0, Worker.OpenTelemetry 1.2.0, ServiceBus extension 5.24.0, Swashbuckle.AspNetCore 11.0.1, dotnet-ef 10.0.15; npm @azure/msal-browser 5.29.1, @azure/msal-react 5.8.2, @azure/storage-blob 12.34.0, vitest 5.1.0, react 19.3.1, react-router 8.5.1, vite 8.3.8, typescript 7.0.2; GitHub Actions actions/checkout@v7, actions/setup-dotnet@v6, actions/setup-node@v7, actions/upload-artifact@v7, actions/download-artifact@v8, azure/login@v3, Azure/functions-action@v1, Azure/static-web-apps-deploy@v1; go-sqlcmd v1.10.0 in the migration step; Bicep API versions userAssignedIdentities 2023-01-31, storageAccounts 2023-05-01, Sql 2023-08-01, ServiceBus 2024-01-01, Cache/redisEnterprise 2025-07-01 (publicNetworkAccess), KeyVault 2023-07-01, OperationalInsights 2023-09-01, Insights/components 2020-02-02, ContainerRegistry 2023-07-01, App 2024-03-01, Web 2024-04-01, EventGrid 2025-02-15, actionGroups 2023-01-01, metricAlerts 2018-03-01, scheduledQueryRules 2023-12-01, webtests 2022-06-15, Consumption/budgets 2024-08-01, DocumentDB 2024-11-15, roleAssignments 2022-04-01.

## Build

```powershell
dotnet build "LearningPortal.Api.Tests/LearningPortal.Api.Tests.csproj"
dotnet build "LearningPortal.Api/LearningPortal.Api.csproj"
dotnet build "LearningPortal.Functions/LearningPortal.Functions.csproj"
npm ci --prefix "LearningPortal.Web"
npm run build --prefix "LearningPortal.Web"
```

This code compiles with the .NET 10 SDK, and its React app type-checks and builds.

## Azure and local services

This code reads its Azure endpoints from configuration, and signs in with your Azure account through `DefaultAzureCredential` locally. No keys or connection strings are stored here. Create the resources as the lectures show, or use the local emulators named in the section's practice route. Delete what you create when you finish, as the course shows.
