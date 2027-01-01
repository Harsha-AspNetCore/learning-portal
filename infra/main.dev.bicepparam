using 'main.bicep'

param environmentName = 'dev'

// The SQL server's Entra admin group. Put your own group's object id here, from az ad group create.
param sqlAdminGroupName = 'Learning Portal SQL Admins'
param sqlAdminGroupId = '1692c8a5-6d8a-4366-aa62-76adf313aec9'

// Read from the machine that deploys, when this file is compiled. Set them in your terminal, for dev only:
//   $env:DEVELOPER_PRINCIPAL_ID = az ad signed-in-user show --query id --output tsv
//   $env:DEVELOPER_IP = Invoke-RestMethod https://api.ipify.org
param developerPrincipalId = readEnvironmentVariable('DEVELOPER_PRINCIPAL_ID', '')
param developerIp = readEnvironmentVariable('DEVELOPER_IP', '')

// Dev scales to zero when nobody uses it.
param apiMinReplicas = 0

// Your test SMTP provider's host and user name, and the school's sender address. None of them is a secret.
param mailHost = 'smtp.gmail.com'
param mailUserName = 'jacob.turner.bankportal@gmail.com'
param mailFrom = 'Learning Portal <jacob.turner.bankportal@gmail.com>'

// The admins' address is personal data, and the repository is public. No default: if it's missing, the deployment fails.
param alertEmail = readEnvironmentVariable('ALERT_EMAIL')

// About 25 US dollars a month, in your billing currency. The eighty percent email and the forecast email go to the Owners and to the action group.
param monthlyBudget = 2500

// The first day of the month in which this environment's budget is first deployed: change it to your own month.
// Azure can't change the start date of an existing budget, so keep this date in the later releases.
param budgetStartDate = '2027-01-01'
