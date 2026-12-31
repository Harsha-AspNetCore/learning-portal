# Gives one environment's pipeline its own identity, as in Section 26:
# the environment's resource group (if it doesn't exist yet), the identity id-learning-github-<environment>,
# Contributor on the group, Role Based Access Control Administrator limited to the roles that our template assigns,
# the federated credential for the repository's environment, and, with -AllowPullRequests, a second one for pull requests.
# New for the Learning Portal: -SqlAdminGroup adds the identity to the SQL server's Entra admin group, for the migrations.
# Example: ./scripts/github-identity.ps1 -EnvironmentName dev -Owner <your GitHub user> -Repository learning-portal -AllowPullRequests -SqlAdminGroup 'Learning Portal SQL Admins'
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('dev', 'staging', 'prod')]
    [string]$EnvironmentName,

    [Parameter(Mandatory = $true)]
    [string]$Owner,

    [Parameter(Mandatory = $true)]
    [string]$Repository,

    [switch]$AllowPullRequests,

    [string]$SqlAdminGroup = '',

    [string]$Location = 'westus3'
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$resourceGroup = "rg-learning-$EnvironmentName"
$identityName = "id-learning-github-$EnvironmentName"

# The roles that our template gives to the portal's identity. The pipeline may assign these, and no others.
$allowedRoles = @(
    '7f951dda-4ed3-4680-a7ca-43fe172d538d', # AcrPull
    'b7e6dc6d-f1e8-4753-8033-0f276bb0955b', # Storage Blob Data Owner
    '974c5e8b-45b9-4653-ba55-5f855dd0fb88', # Storage Queue Data Contributor
    '69a216fc-b8fb-44d8-bc22-1f3c2cd27a39', # Azure Service Bus Data Sender
    '4f6d3b9b-027b-4f4c-9142-0e5a2a2247e0', # Azure Service Bus Data Receiver
    '4633458b-17de-408a-b874-0445c86b69e6'  # Key Vault Secrets User
) -join ', '

# The two ids that never change, from GitHub's REST API, for the subject of a repository created after 15 July 2026.
$repo = Invoke-RestMethod -Uri "https://api.github.com/repos/$Owner/$Repository"
$repositorySubject = "repo:$Owner@$($repo.owner.id)/$Repository@$($repo.id)"

$exists = az group exists --name $resourceGroup
if ($exists -eq 'false') {
    Write-Host "Creating $resourceGroup"
    az group create --name $resourceGroup --location $Location --tags app=learning environment=$EnvironmentName --output none
}
else {
    Write-Host "$resourceGroup already exists, so it stays as it is"
}

Write-Host "Creating $identityName"
az identity create --name $identityName --resource-group $resourceGroup --location $Location --output none
$principalId = az identity show --name $identityName --resource-group $resourceGroup --query principalId --output tsv
$clientId = az identity show --name $identityName --resource-group $resourceGroup --query clientId --output tsv
$scope = az group show --name $resourceGroup --query id --output tsv

Write-Host 'Contributor on the group'
az role assignment create --assignee-object-id $principalId --assignee-principal-type ServicePrincipal `
    --role Contributor --scope $scope --output none

Write-Host 'Role Based Access Control Administrator, for our template''s roles only'
$condition = "((!(ActionMatches{'Microsoft.Authorization/roleAssignments/write'})) OR " +
    "(@Request[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {$allowedRoles})) AND " +
    "((!(ActionMatches{'Microsoft.Authorization/roleAssignments/delete'})) OR " +
    "(@Resource[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {$allowedRoles}))"
az role assignment create --assignee-object-id $principalId --assignee-principal-type ServicePrincipal `
    --role 'Role Based Access Control Administrator' --scope $scope `
    --condition $condition --condition-version '2.0' --output none

Write-Host "Federated credential github-$EnvironmentName"
az identity federated-credential create --name "github-$EnvironmentName" --identity-name $identityName `
    --resource-group $resourceGroup --issuer 'https://token.actions.githubusercontent.com' `
    --subject "${repositorySubject}:environment:$EnvironmentName" --audiences 'api://AzureADTokenExchange' --output none

if ($AllowPullRequests) {
    Write-Host 'Federated credential github-pull-request'
    az identity federated-credential create --name 'github-pull-request' --identity-name $identityName `
        --resource-group $resourceGroup --issuer 'https://token.actions.githubusercontent.com' `
        --subject "${repositorySubject}:pull_request" --audiences 'api://AzureADTokenExchange' --output none
}

if ($SqlAdminGroup -ne '') {
    Write-Host "Adding $identityName to $SqlAdminGroup"
    az ad group member add --group $SqlAdminGroup --member-id $principalId
}

Write-Host "Done. AZURE_CLIENT_ID for $EnvironmentName`: $clientId"
