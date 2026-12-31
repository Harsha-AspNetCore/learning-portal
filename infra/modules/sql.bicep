// The SQL server, with an Entra group as its admin and no SQL password, and the portal's database.
param serverName string
param location string
param tags object
param adminGroupName string
param adminGroupId string

@description('Dev only: the developer\'s public IP address, for the migrations. Empty adds no rule.')
param developerIp string

@description('True for the free tier (dev and staging), false for Standard S0 (prod).')
param useFreeTier bool

resource server 'Microsoft.Sql/servers@2023-08-01' = {
  name: serverName
  location: location
  tags: tags
  properties: {
    minimalTlsVersion: '1.2'
    administrators: {
      administratorType: 'ActiveDirectory'
      principalType: 'Group'
      login: adminGroupName
      sid: adminGroupId
      tenantId: tenant().tenantId
      azureADOnlyAuthentication: true
    }
  }
}

// The special range 0.0.0.0 lets Azure services in, such as the container app and the function app.
resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2023-08-01' = {
  parent: server
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource developerMachine 'Microsoft.Sql/servers/firewallRules@2023-08-01' = if (!empty(developerIp)) {
  parent: server
  name: 'DeveloperMachine'
  properties: {
    startIpAddress: developerIp
    endIpAddress: developerIp
  }
}

// Free tier: General Purpose serverless, Gen5, up to 2 vCores (GP_S_Gen5_2), paused when the free amount runs out.
// Production: Standard S0, with geo-redundant backups.
resource database 'Microsoft.Sql/servers/databases@2023-08-01' = {
  parent: server
  name: 'sqldb-learning'
  location: location
  tags: tags
  sku: useFreeTier ? {
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 2
  } : {
    name: 'S0'
    tier: 'Standard'
  }
  properties: useFreeTier ? {
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
    maxSizeBytes: 34359738368
    requestedBackupStorageRedundancy: 'Local'
  } : {
    useFreeLimit: false
    requestedBackupStorageRedundancy: 'Geo'
  }
}

output fullyQualifiedDomainName string = server.properties.fullyQualifiedDomainName
output databaseName string = database.name
