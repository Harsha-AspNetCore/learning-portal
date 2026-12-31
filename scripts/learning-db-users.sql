-- Creates the database user for an environment's identity, such as id-learning-dev, if it doesn't exist,
-- and lets it read and write data. Run it as a member of the server's Entra admin group, Learning Portal SQL Admins:
-- sqlcmd -S <server> -d sqldb-learning --authentication-method ActiveDirectoryDefault -i scripts/learning-db-users.sql
--   -v IdentityName=id-learning-dev -v IdentityClientId=<the identity's client ID>
-- The user is created from the identity's client ID, so SQL never has to look the name up in Entra ID.
-- That's what lets a pipeline's identity run this script too: an application can't look up names for SQL,
-- the way a signed-in person can.
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = '$(IdentityName)')
BEGIN
    DECLARE @clientId UNIQUEIDENTIFIER = '$(IdentityClientId)';
    DECLARE @sid NVARCHAR(100) = CONVERT(VARCHAR(100), CONVERT(VARBINARY(16), @clientId), 1);
    DECLARE @command NVARCHAR(400) = N'CREATE USER [$(IdentityName)] WITH SID = ' + @sid + N', TYPE = E;';
    EXEC (@command);
END;

IF IS_ROLEMEMBER('db_datareader', '$(IdentityName)') = 0
    ALTER ROLE db_datareader ADD MEMBER [$(IdentityName)];

IF IS_ROLEMEMBER('db_datawriter', '$(IdentityName)') = 0
    ALTER ROLE db_datawriter ADD MEMBER [$(IdentityName)];

SELECT role.name AS RoleName
FROM sys.database_role_members AS link
JOIN sys.database_principals AS role ON role.principal_id = link.role_principal_id
JOIN sys.database_principals AS member ON member.principal_id = link.member_principal_id
WHERE member.name = '$(IdentityName)'
ORDER BY role.name;
