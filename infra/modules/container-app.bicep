// The Container Apps environment, and the API's container app.
param name string
param managedEnvironmentName string
param location string
param tags object

@description('The Log Analytics workspace that receives the environment\'s logs.')
param workspaceName string

param identityId string
param identityClientId string
param registryLoginServer string

@description('The API\'s image. Empty in a brand-new environment, whose registry is still empty.')
param apiImage string

param minReplicas int
param maxReplicas int

// The settings that the API reads.
param sqlConnection string
param blobEndpoint string
param serviceBusNamespace string
param redisHostName string
param allowedOrigin string
param appInsightsConnectionString string
param reviewsEndpoint string

resource workspace 'Microsoft.OperationalInsights/workspaces@2023-09-01' existing = {
  name: workspaceName
}

resource environment 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: managedEnvironmentName
  location: location
  tags: tags
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: workspace.properties.customerId
        // Read during the deployment: the key goes from Azure back to Azure, and never into a file or an output.
        sharedKey: workspace.listKeys().primarySharedKey
      }
    }
    workloadProfiles: [
      {
        name: 'Consumption'
        workloadProfileType: 'Consumption'
      }
    ]
  }
}

resource app 'Microsoft.App/containerApps@2024-03-01' = {
  name: name
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identityId}': {}
    }
  }
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        // Microsoft's quickstart image listens on port 80, and our API on port 8080.
        targetPort: empty(apiImage) ? 80 : 8080
      }
      registries: [
        {
          server: registryLoginServer
          identity: identityId
        }
      ]
    }
    template: {
      containers: [
        {
          name: 'api'
          image: empty(apiImage) ? 'mcr.microsoft.com/k8se/quickstart:latest' : apiImage
          resources: {
            cpu: json('0.5')
            memory: '1Gi'
          }
          env: [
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
              name: 'Storage__serviceUri'
              value: blobEndpoint
            }
            {
              name: 'ServiceBus__fullyQualifiedNamespace'
              value: serviceBusNamespace
            }
            {
              name: 'Enrollments__QueueName'
              value: 'enrollments'
            }
            {
              name: 'Certificates__QueueName'
              value: 'certificate-requests'
            }
            {
              // Empty when the cache is off: the API then keeps only HybridCache's memory layer.
              name: 'ConnectionStrings__Redis'
              value: empty(redisHostName) ? '' : '${redisHostName}:10000,ssl=True,abortConnect=False'
            }
            {
              name: 'Redis__UseEntraId'
              value: 'true'
            }
            {
              name: 'Catalog__PageSize'
              value: '20'
            }
            {
              name: 'Cors__AllowedOrigins__0'
              value: allowedOrigin
            }
            {
              name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
              value: appInsightsConnectionString
            }
            {
              name: 'Reviews__Endpoint'
              value: reviewsEndpoint
            }
          ]
        }
      ]
      scale: {
        minReplicas: minReplicas
        maxReplicas: maxReplicas
        rules: [
          {
            name: 'http-requests'
            http: {
              metadata: {
                concurrentRequests: '50'
              }
            }
          }
        ]
      }
    }
  }
}

output name string = app.name
output fqdn string = app.properties.configuration.ingress.fqdn
