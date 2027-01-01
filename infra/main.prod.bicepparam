using 'main.bicep'

param environmentName = 'prod'

// The SQL server's Entra admin group. Put your own group's object id here, from az ad group create.
param sqlAdminGroupName = 'Learning Portal SQL Admins'
param sqlAdminGroupId = '1692c8a5-6d8a-4366-aa62-76adf313aec9'

// Two replicas for the start of term, always running: no cold start for the catalog, and the outbox publisher keeps sending.
param apiMinReplicas = 2

// Your test SMTP provider's host and user name, and the school's sender address. None of them is a secret.
param mailHost = 'smtp.gmail.com'
param mailUserName = 'jacob.turner.bankportal@gmail.com'
param mailFrom = 'Learning Portal <jacob.turner.bankportal@gmail.com>'

// The admins' address is personal data, and the repository is public. No default: if it's missing, the deployment fails.
param alertEmail = readEnvironmentVariable('ALERT_EMAIL')

// About 100 US dollars a month, in your billing currency. The eighty percent email and the forecast email go to the Owners and to the action group.
param monthlyBudget = 10000

// The first day of the month in which this environment's budget is first deployed: change it to your own month.
// Azure can't change the start date of an existing budget, so keep this date in the later releases.
param budgetStartDate = '2027-01-01'

// The term has started: the cache is back, and the availability test runs every five minutes.
param cacheEnabled = true
param availabilityFrequency = 300
