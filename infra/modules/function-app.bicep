// The function app, on a Flex Consumption plan, with identity-based connections and the mail password from Key Vault.
param name string
param planName string
param location string
param tags object
param identityId string
param identityClientId string

// The storage account: the host's own data, the deployment package and the course files.
param storageName string
param blobEndpoint string
param queueEndpoint string

param serviceBusNamespace string
param appInsightsConnectionString string
param sqlConnection string
param vaultName string

// The Mail settings. The password isn't here: it comes from the vault.
param mailHost string
param mailPort int
param mailFrom string
param mailUserName string

@description('The service name in the telemetry, which the alert query looks for.')
param serviceName string

@description('The reviews account, for the identity-based connection of the Cosmos DB trigger.')
param reviewsEndpoint string

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: planName
  location: location
  tags: tags
  kind: 'functionapp'
  sku: {
    // FC1 is the Flex Consumption plan.
    name: 'FC1'
    tier: 'FlexConsumption'
  }
  properties: {
    // A Linux plan.
    reserved: true
  }
}

resource site 'Microsoft.Web/sites@2024-04-01' = {
  name: name
  location: location
  tags: tags
  kind: 'functionapp,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identityId}': {}
    }
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    // The identity that the platform uses for Key Vault references: our app has no system-assigned identity.
    keyVaultReferenceIdentity: identityId
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: '${blobEndpoint}app-package'
          authentication: {
            type: 'UserAssignedIdentity'
            userAssignedIdentityResourceId: identityId
          }
        }
      }
      scaleAndConcurrency: {
        maximumInstanceCount: 40
        instanceMemoryMB: 2048
      }
      runtime: {
        name: 'dotnet-isolated'
        version: '10.0'
      }
    }
    siteConfig: {
      appSettings: [
        {
          name: 'AzureWebJobsStorage__accountName'
          value: storageName
        }
        {
          name: 'AzureWebJobsStorage__credential'
          value: 'managedidentity'
        }
        {
          name: 'AzureWebJobsStorage__clientId'
          value: identityClientId
        }
        {
          name: 'ServiceBus__fullyQualifiedNamespace'
          value: serviceBusNamespace
        }
        {
          name: 'ServiceBus__credential'
          value: 'managedidentity'
        }
        {
          name: 'ServiceBus__clientId'
          value: identityClientId
        }
        {
          name: 'CourseStorage__blobServiceUri'
          value: blobEndpoint
        }
        {
          name: 'CourseStorage__queueServiceUri'
          value: queueEndpoint
        }
        {
          name: 'CourseStorage__credential'
          value: 'managedidentity'
        }
        {
          name: 'CourseStorage__clientId'
          value: identityClientId
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: appInsightsConnectionString
        }
        {
          name: 'OTEL_SERVICE_NAME'
          value: serviceName
        }
        {
          name: 'AZURE_TOKEN_CREDENTIALS'
          value: 'ManagedIdentityCredential'
        }
        {
          name: 'AZURE_CLIENT_ID'
          value: identityClientId
        }
        {
          name: 'ConnectionStrings__LearningDb'
          value: sqlConnection
        }
        {
          name: 'Mail__Host'
          value: mailHost
        }
        {
          name: 'Mail__Port'
          value: string(mailPort)
        }
        {
          name: 'Mail__From'
          value: mailFrom
        }
        {
          name: 'Mail__UserName'
          value: mailUserName
        }
        {
          name: 'Mail__Password'
          value: '@Microsoft.KeyVault(VaultName=${vaultName};SecretName=Mail--Password)'
        }
        {
          name: 'ReviewsCosmos__accountEndpoint'
          value: reviewsEndpoint
        }
        {
          name: 'ReviewsCosmos__credential'
          value: 'managedidentity'
        }
        {
          name: 'ReviewsCosmos__clientId'
          value: identityClientId
        }
      ]
    }
  }
}

output name string = site.name
