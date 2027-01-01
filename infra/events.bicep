// Storage's blob events, pushed to the CourseFileUploaded function by Event Grid.
// Deployed after the function code, because the blobs_extension key exists only once a blob trigger is deployed:
// az deployment group create --resource-group rg-learning-dev --template-file infra/events.bicep
//   --parameters environmentName=dev storageAccountName=<name> functionAppName=<name>
param environmentName string
param storageAccountName string
param functionAppName string

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: storageAccountName
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' existing = {
  name: functionAppName
}

resource systemTopic 'Microsoft.EventGrid/systemTopics@2025-02-15' = {
  name: 'egst-learning-${environmentName}'
  location: resourceGroup().location
  tags: {
    app: 'learning'
    environment: environmentName
  }
  properties: {
    source: storage.id
    topicType: 'Microsoft.Storage.StorageAccounts'
  }
}

resource courseFileUploaded 'Microsoft.EventGrid/systemTopics/eventSubscriptions@2025-02-15' = {
  parent: systemTopic
  name: 'course-file-uploaded'
  properties: {
    destination: {
      endpointType: 'WebHook'
      properties: {
        // The blob extension's address, with its system key, read during the deployment.
        endpointUrl: 'https://${functionApp.properties.defaultHostName}/runtime/webhooks/blobs?functionName=Host.Functions.CourseFileUploaded&code=${listKeys('${functionApp.id}/host/default', '2024-04-01').systemKeys.blobs_extension}'
      }
    }
    filter: {
      includedEventTypes: [
        'Microsoft.Storage.BlobCreated'
      ]
      // Only the course files: our own deployment package, in app-package, must not send events.
      subjectBeginsWith: '/blobServices/default/containers/course-files/'
      subjectEndsWith: '.mp4'
    }
  }
}
