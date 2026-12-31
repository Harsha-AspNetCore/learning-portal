// The environment's one user-assigned identity, shared by the API and the function app.
param name string
param location string
param tags object

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: name
  location: location
  tags: tags
}

// For attaching the identity to an app.
output id string = identity.id

// For the apps' AZURE_CLIENT_ID setting.
output clientId string = identity.properties.clientId

// For every role.
output principalId string = identity.properties.principalId
