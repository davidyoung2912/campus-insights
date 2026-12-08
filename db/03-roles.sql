/*
Campus Insights - database roles (db/03-roles.sql). Optional; run after db/01-schema.sql, inside the CampusInsights database.
Creates three database roles with the least privilege each part of the product needs. It creates no logins and no users: map your own
logins or users to these roles (CREATE USER ... FOR LOGIN ...; ALTER ROLE ci_api ADD MEMBER ...). Re-runnable. The reset (00-drop-all.sql)
drops the schemas, which removes their grants; run this script again after a reset.

  ci_api       the API (Dapper): read the warehouse, reference data and semantic views; read and write the app schema; append audit events;
               read operational metadata, and write only the operational and application-maintained tables listed below, table by table. It cannot
               change structure, cannot write facts or dimensions, and cannot delete outside the app schema.
  ci_etl       data loading: write staging, warehouse and operations tables; read reference data. It cannot touch the app or audit schemas.
  ci_migrator  schema changes: db_ddladmin plus data reader. Used only when applying a numbered change script.
*/
SET NOCOUNT ON;
GO
IF DB_NAME() <> N'CampusInsights' AND NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase')
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS; a hosted database is marked by reset-db.ps1 -Remote). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
IF DATABASE_PRINCIPAL_ID(N'ci_api') IS NULL CREATE ROLE ci_api;
IF DATABASE_PRINCIPAL_ID(N'ci_etl') IS NULL CREATE ROLE ci_etl;
IF DATABASE_PRINCIPAL_ID(N'ci_migrator') IS NULL CREATE ROLE ci_migrator;
GO
/* ci_api */
GRANT SELECT ON SCHEMA::ref TO ci_api;
GRANT SELECT ON SCHEMA::dw TO ci_api;
GRANT SELECT ON SCHEMA::sem TO ci_api;
GRANT SELECT ON SCHEMA::ops TO ci_api;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::app TO ci_api;
GRANT INSERT ON SCHEMA::audit TO ci_api;
GRANT SELECT ON SCHEMA::audit TO ci_api;
/* ci_api writes outside app: one grant per table the API writes, no more (src/gates/roles.test.ts keeps this list in step with the code). */
GRANT INSERT ON OBJECT::ops.AiUsage TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::ops.WinstonProposalCount TO ci_api;
GRANT INSERT ON OBJECT::ops.PipelineRun TO ci_api;
GRANT UPDATE ON OBJECT::ops.DatasetRefresh TO ci_api;
GRANT INSERT ON OBJECT::ops.DataQualityResult TO ci_api;
GRANT UPDATE ON OBJECT::ops.ExceptionRule TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::ops.ServiceNotice TO ci_api;
GRANT UPDATE ON OBJECT::ops.FreshnessClass TO ci_api;
GRANT UPDATE ON OBJECT::ops.DatasetGovernance TO ci_api;
GRANT UPDATE ON OBJECT::ops.MetricDefinition TO ci_api;
GRANT UPDATE ON OBJECT::ops.Assumption TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::dw.PropertyLifecycleState TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::dw.PropertyAnnualTarget TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::dw.MappingEntry TO ci_api;
/* ci_etl */
GRANT SELECT ON SCHEMA::ref TO ci_etl;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::stg TO ci_etl;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::dw TO ci_etl;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::ops TO ci_etl;
/* ci_migrator */
IF IS_ROLEMEMBER(N'db_ddladmin', N'ci_migrator') = 0 ALTER ROLE db_ddladmin ADD MEMBER ci_migrator;
IF IS_ROLEMEMBER(N'db_datareader', N'ci_migrator') = 0 ALTER ROLE db_datareader ADD MEMBER ci_migrator;
GO
PRINT 'Campus Insights roles ready: ci_api, ci_etl, ci_migrator. Add your logins or users to them.';
SET NOEXEC OFF;
GO
