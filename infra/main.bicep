// The Learning Portal: one environment, in its own resource group, such as rg-learning-dev.
// Preview: az deployment group what-if --resource-group rg-learning-dev --parameters infra/main.dev.bicepparam

@minLength(3)
@maxLength(10)
param appName string = 'learning'

@allowed([
  'dev'
  'staging'
  'prod'
])
param environmentName string

param location string = resourceGroup().location

@description('The display name of the SQL server\'s Entra admin group, Learning Portal SQL Admins.')
param sqlAdminGroupName string

@description('The object id of the same group. It isn\'t a secret.')
param sqlAdminGroupId string

@description('Dev only: your own object id, for your personal data roles. Empty everywhere else.')
param developerPrincipalId string = ''

@description('Dev only: your public IP address, for the SQL firewall. Empty everywhere else.')
param developerIp string = ''

@description('The image of the API. Empty uses the quickstart image from Microsoft, for a brand-new environment.')
param apiImage string = ''

@minValue(0)
@maxValue(3)
param apiMinReplicas int

param apiMaxReplicas int = 3

@description('The host of the SMTP provider. The password is the Mail--Password secret in the vault.')
param mailHost string

param mailPort int = 587

@description('The sender, such as Learning Portal <learning@example.com>.')
param mailFrom string

param mailUserName string

@description('Who gets the alert emails. Personal data, so it comes from the ALERT_EMAIL environment variable.')
param alertEmail string

@description('How often the availability test runs in production, in seconds.')
param availabilityFrequency int = 300

@description('The monthly budget of this environment, in your billing currency.')
param monthlyBudget int

@description('The budget starts on the first day of this month.')
param budgetStartDate string = utcNow('yyyy-MM-01')

@description('False for the quiet months: the API reads the catalog from SQL, and no cache is billed.')
param cacheEnabled bool = true

var tags = {
  app: appName
  environment: environmentName
}
var suffix = take(uniqueString(resourceGroup().id), 5)
var isProd = environmentName == 'prod'

var identityName = 'id-${appName}-${environmentName}'
var storageName = 'st${appName}${environmentName}${suffix}'
var sqlServerName = 'sql-${appName}-${environmentName}-${suffix}'
var serviceBusName = 'sbns-${appName}-${environmentName}-${suffix}'
var cacheName = 'redis-${appName}-${environmentName}-${suffix}'
// A vault's name has at most 24 characters, so it takes only the first four characters of the suffix.
var vaultName = 'kv-${appName}-${environmentName}-${take(suffix, 4)}'

var workspaceName = 'log-${appName}-${environmentName}'
var appInsightsName = 'appi-${appName}-${environmentName}'
var registryName = 'cr${appName}${environmentName}${suffix}'
var containerEnvironmentName = 'cae-${appName}-${environmentName}'
var apiAppName = 'ca-${appName}-api-${environmentName}'
var functionPlanName = 'asp-${appName}-func-${environmentName}'
var functionAppName = 'func-${appName}-${environmentName}-${suffix}'
var staticSiteName = 'swa-${appName}-${environmentName}'
var cosmosName = 'cosmos-${appName}-${environmentName}-${suffix}'

// One name, in one place: the function app's service name, and the alert query that looks for it.
var functionsServiceName = 'learning-functions'

module identity 'modules/identity.bicep' = {
  name: 'identity'
  params: {
    name: identityName
    location: location
    tags: tags
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: {
    name: storageName
    location: location
    tags: tags
    containerNames: [
      'course-files'
      'app-package'
      'certificates'
    ]
    // Dev's account is also used by the React app on our machines.
    allowedOrigins: environmentName == 'dev' ? [
      'https://${staticWebApp.outputs.defaultHostname}'
      'http://localhost:5173'
    ] : [
      'https://${staticWebApp.outputs.defaultHostname}'
    ]
    principalId: identity.outputs.principalId
    developerPrincipalId: developerPrincipalId
  }
}

module sql 'modules/sql.bicep' = {
  name: 'sql'
  params: {
    serverName: sqlServerName
    location: location
    tags: tags
    adminGroupName: sqlAdminGroupName
    adminGroupId: sqlAdminGroupId
    developerIp: developerIp
    // A rule, and not a choice: production never gets the free database.
    useFreeTier: !isProd
  }
}

module messaging 'modules/messaging.bicep' = {
  name: 'messaging'
  params: {
    name: serviceBusName
    location: location
    tags: tags
    queueNames: [
      'enrollments'
      'certificate-requests'
    ]
    principalId: identity.outputs.principalId
    developerPrincipalId: developerPrincipalId
  }
}

module cache 'modules/cache.bicep' = if (cacheEnabled) {
  name: 'cache'
  params: {
    name: cacheName
    location: location
    tags: tags
    principalId: identity.outputs.principalId
  }
}

module vault 'modules/vault.bicep' = {
  name: 'vault'
  params: {
    name: vaultName
    location: location
    tags: tags
    principalId: identity.outputs.principalId
    developerPrincipalId: developerPrincipalId
  }
}

module reviews 'modules/reviews.bicep' = {
  name: 'reviews'
  params: {
    name: cosmosName
    location: location
    tags: tags
    principalId: identity.outputs.principalId
    developerPrincipalId: developerPrincipalId
  }
}

// The passwordless connection string, for both apps: the identity signs in to SQL with Entra ID.
var sqlConnection = 'Server=tcp:${sql.outputs.fullyQualifiedDomainName},1433;Database=${sql.outputs.databaseName};Authentication=Active Directory Default;User Id=${identity.outputs.clientId};Encrypt=True;'

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    workspaceName: workspaceName
    appInsightsName: appInsightsName
    location: location
    tags: tags
  }
}

module registry 'modules/registry.bicep' = {
  name: 'registry'
  params: {
    name: registryName
    location: location
    tags: tags
    principalId: identity.outputs.principalId
  }
}

module staticWebApp 'modules/static-web-app.bicep' = {
  name: 'staticWebApp'
  params: {
    name: staticSiteName
    location: 'eastus2'
    tags: tags
  }
}

module containerApp 'modules/container-app.bicep' = {
  name: 'containerApp'
  params: {
    name: apiAppName
    managedEnvironmentName: containerEnvironmentName
    location: location
    tags: tags
    workspaceName: monitoring.outputs.workspaceName
    identityId: identity.outputs.id
    identityClientId: identity.outputs.clientId
    registryLoginServer: registry.outputs.loginServer
    apiImage: apiImage
    minReplicas: apiMinReplicas
    maxReplicas: apiMaxReplicas
    sqlConnection: sqlConnection
    blobEndpoint: storage.outputs.blobEndpoint
    serviceBusNamespace: messaging.outputs.fullyQualifiedNamespace
    redisHostName: cacheEnabled ? cache!.outputs.hostName : ''
    allowedOrigin: 'https://${staticWebApp.outputs.defaultHostname}'
    appInsightsConnectionString: monitoring.outputs.connectionString
    reviewsEndpoint: reviews.outputs.documentEndpoint
  }
}

module functionApp 'modules/function-app.bicep' = {
  name: 'functionApp'
  params: {
    name: functionAppName
    planName: functionPlanName
    location: location
    tags: tags
    identityId: identity.outputs.id
    identityClientId: identity.outputs.clientId
    storageName: storage.outputs.name
    blobEndpoint: storage.outputs.blobEndpoint
    queueEndpoint: storage.outputs.queueEndpoint
    serviceBusNamespace: messaging.outputs.fullyQualifiedNamespace
    appInsightsConnectionString: monitoring.outputs.connectionString
    sqlConnection: sqlConnection
    vaultName: vault.outputs.name
    mailHost: mailHost
    mailPort: mailPort
    mailFrom: mailFrom
    mailUserName: mailUserName
    serviceName: functionsServiceName
    reviewsEndpoint: reviews.outputs.documentEndpoint
  }
}

module alerts 'modules/alerts.bicep' = {
  name: 'alerts'
  params: {
    environmentName: environmentName
    location: location
    tags: tags
    alertEmail: alertEmail
    containerAppId: resourceId('Microsoft.App/containerApps', apiAppName)
    serviceBusId: resourceId('Microsoft.ServiceBus/namespaces', serviceBusName)
    workspaceId: monitoring.outputs.workspaceId
    appInsightsId: monitoring.outputs.appInsightsId
    apiFqdn: containerApp.outputs.fqdn
    availabilityFrequency: availabilityFrequency
    functionsServiceName: functionsServiceName
  }
}

// A budget deployed into a resource group watches only that group.
// It emails the group's Owners and the environment's action group: a role alone isn't accepted.
resource budget 'Microsoft.Consumption/budgets@2024-08-01' = {
  name: 'budget-${appName}-${environmentName}'
  properties: {
    category: 'Cost'
    amount: monthlyBudget
    timeGrain: 'Monthly'
    timePeriod: {
      startDate: budgetStartDate
    }
    notifications: {
      actual80: {
        enabled: true
        operator: 'GreaterThan'
        threshold: 80
        thresholdType: 'Actual'
        contactEmails: []
        contactRoles: [
          'Owner'
        ]
        contactGroups: [
          alerts.outputs.actionGroupId
        ]
      }
      forecast100: {
        enabled: true
        operator: 'GreaterThan'
        threshold: 100
        thresholdType: 'Forecasted'
        contactEmails: []
        contactRoles: [
          'Owner'
        ]
        contactGroups: [
          alerts.outputs.actionGroupId
        ]
      }
    }
  }
}

// For the pipeline: the names and the address that its later steps need.
output apiAppName string = containerApp.outputs.name
output apiFqdn string = containerApp.outputs.fqdn
output functionAppName string = functionApp.outputs.name
output registryName string = registryName
output staticWebAppName string = staticWebApp.outputs.name
output storageAccountName string = storage.outputs.name
