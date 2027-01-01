// What the portal's admins need to hear about: the action group in every environment,
// the alert rules everywhere except dev, and the availability test in production only.
param environmentName string
param location string
param tags object

@description('Who gets the alert emails. It comes from the ALERT_EMAIL environment variable, never from the repository.')
param alertEmail string

param containerAppId string
param serviceBusId string
param workspaceId string
param appInsightsId string

@description('The API\'s address, for the availability test.')
param apiFqdn string

@description('How often the availability test runs, in seconds.')
param availabilityFrequency int = 300

@description('The service name of the function app, the same value that it gets as OTEL_SERVICE_NAME.')
param functionsServiceName string

var isProd = environmentName == 'prod'

// Dev is where we break things on purpose, so it gets no alert rules.
var isDev = environmentName == 'dev'

resource actionGroup 'Microsoft.Insights/actionGroups@2023-01-01' = {
  name: 'ag-learning-${environmentName}'
  location: 'global'
  tags: tags
  properties: {
    groupShortName: 'LP ${environmentName}'
    enabled: true
    emailReceivers: [
      {
        name: 'portal-admins'
        emailAddress: alertEmail
        useCommonAlertSchema: true
      }
    ]
  }
}

// More than five server errors in five minutes. A container app reports them through the statusCodeCategory dimension.
resource serverErrors 'Microsoft.Insights/metricAlerts@2018-03-01' = if (!isDev) {
  name: 'learning-api-server-errors'
  location: 'global'
  tags: tags
  properties: {
    severity: 2
    enabled: true
    scopes: [
      containerAppId
    ]
    evaluationFrequency: 'PT1M'
    windowSize: 'PT5M'
    criteria: {
      'odata.type': 'Microsoft.Azure.Monitor.SingleResourceMultipleMetricCriteria'
      allOf: [
        {
          criterionType: 'StaticThresholdCriterion'
          name: 'server-errors'
          metricNamespace: 'Microsoft.App/containerApps'
          metricName: 'Requests'
          dimensions: [
            {
              name: 'statusCodeCategory'
              operator: 'Include'
              values: [
                '5xx'
              ]
            }
          ]
          timeAggregation: 'Total'
          operator: 'GreaterThan'
          threshold: 5
        }
      ]
    }
    autoMitigate: true
    actions: [
      {
        actionGroupId: actionGroup.id
      }
    ]
  }
}

// Section 27's log search alert: any failed run of the functions in the last five minutes.
resource functionsFailures 'Microsoft.Insights/scheduledQueryRules@2023-12-01' = if (!isDev) {
  name: 'learning-functions-failures'
  location: location
  tags: tags
  properties: {
    severity: 1
    enabled: true
    scopes: [
      workspaceId
    ]
    evaluationFrequency: 'PT5M'
    windowSize: 'PT5M'
    criteria: {
      allOf: [
        {
          query: $'''
AppRequests
| where AppRoleName == '${functionsServiceName}'
| where Success == false
'''
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 0
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    autoMitigate: true
    actions: {
      actionGroups: [
        actionGroup.id
      ]
    }
  }
}

// A dead-lettered enrollment is a student stuck at Pending. The metric counts what's still in the dead-letter queue.
resource deadLetters 'Microsoft.Insights/metricAlerts@2018-03-01' = if (!isDev) {
  name: 'learning-dead-letters'
  location: 'global'
  tags: tags
  properties: {
    severity: 2
    enabled: true
    scopes: [
      serviceBusId
    ]
    evaluationFrequency: 'PT1M'
    windowSize: 'PT5M'
    criteria: {
      'odata.type': 'Microsoft.Azure.Monitor.SingleResourceMultipleMetricCriteria'
      allOf: [
        {
          criterionType: 'StaticThresholdCriterion'
          name: 'dead-letters'
          metricNamespace: 'Microsoft.ServiceBus/namespaces'
          metricName: 'DeadletteredMessages'
          timeAggregation: 'Average'
          operator: 'GreaterThan'
          threshold: 0
        }
      ]
    }
    autoMitigate: true
    actions: [
      {
        actionGroupId: actionGroup.id
      }
    ]
  }
}

// The availability test is charged for every run, so only production has it.
// Without the hidden-link tag, it runs, but never appears on Application Insights' Availability page.
resource healthTest 'Microsoft.Insights/webtests@2022-06-15' = if (isProd) {
  name: 'learning-api-health'
  location: location
  tags: union(tags, {
    'hidden-link:${appInsightsId}': 'Resource'
  })
  kind: 'standard'
  properties: {
    SyntheticMonitorId: 'learning-api-health'
    Name: 'learning-api-health'
    Enabled: true
    Kind: 'standard'
    Frequency: availabilityFrequency
    Timeout: 30
    RetryEnabled: true
    // East US, Central US, West US, UK South and Southeast Asia, as in Section 27.
    Locations: [
      {
        Id: 'us-va-ash-azr'
      }
      {
        Id: 'us-fl-mia-edge'
      }
      {
        Id: 'us-ca-sjc-azr'
      }
      {
        Id: 'emea-ru-msa-edge'
      }
      {
        Id: 'apac-sg-sin-azr'
      }
    ]
    Request: {
      RequestUrl: 'https://${apiFqdn}/health'
      HttpVerb: 'GET'
      ParseDependentRequests: false
    }
    ValidationRules: {
      ExpectedHttpStatusCode: 200
      SSLCheck: true
      SSLCertRemainingLifetimeCheck: 7
      ContentValidation: {
        ContentMatch: 'Healthy'
        IgnoreCase: false
        PassIfTextFound: true
      }
    }
  }
}

// Fires when three of the five locations fail.
resource availability 'Microsoft.Insights/metricAlerts@2018-03-01' = if (isProd) {
  name: 'learning-api-availability'
  location: 'global'
  tags: tags
  properties: {
    severity: 1
    enabled: true
    scopes: [
      healthTest.id
      appInsightsId
    ]
    evaluationFrequency: 'PT1M'
    windowSize: 'PT5M'
    criteria: {
      'odata.type': 'Microsoft.Azure.Monitor.WebtestLocationAvailabilityCriteria'
      webTestId: healthTest.id
      componentId: appInsightsId
      failedLocationCount: 3
    }
    autoMitigate: true
    actions: [
      {
        actionGroupId: actionGroup.id
      }
    ]
  }
}

output actionGroupId string = actionGroup.id
