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
/* comm (collaboration C1): the communication hub is the API's own, like app. */
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::comm TO ci_api;
/* slacksim (collaboration SL1): the pretend Slack, on a demonstration database only. */
IF SCHEMA_ID(N'slacksim') IS NOT NULL EXEC(N'GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::slacksim TO ci_api');
/* ci_api writes outside app: one grant per table the API writes, no more (src/gates/roles.test.ts keeps this list in step with the code). */
GRANT INSERT ON OBJECT::ops.AiUsage TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::ops.WinstonProposalCount TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::ops.ChartLoopCount TO ci_api;
GRANT INSERT ON OBJECT::ops.PipelineRun TO ci_api;
GRANT UPDATE ON OBJECT::ops.DatasetRefresh TO ci_api;
GRANT INSERT ON OBJECT::ops.DataQualityResult TO ci_api;
GRANT UPDATE ON OBJECT::ops.ExceptionRule TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::ops.ServiceNotice TO ci_api;
GRANT UPDATE ON OBJECT::ops.FreshnessClass TO ci_api;
GRANT UPDATE ON OBJECT::ops.DatasetGovernance TO ci_api;
GRANT UPDATE ON OBJECT::ops.MetricDefinition TO ci_api;
GRANT UPDATE ON OBJECT::ops.Assumption TO ci_api;
GRANT UPDATE ON OBJECT::ops.KnockOnRule TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::ops.Automation TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::dw.PropertyLifecycleState TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::dw.PropertyAnnualTarget TO ci_api;
GRANT INSERT, UPDATE ON OBJECT::dw.MappingEntry TO ci_api;
/* Mycroft (M1): the API owns the mycroft schema's data, and reads the simulated capture and runs its procedures (the agent's tick, pause and resume, cleanup). cdcsim exists only on a demonstration
   database (db/mycroft-capture-sim.sql), so its grant is conditional; the plain grant on mycroft is checked by src/gates/roles.test.ts like the rest. */
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::mycroft TO ci_api;
IF SCHEMA_ID(N'cdcsim') IS NOT NULL EXEC(N'GRANT SELECT, EXECUTE ON SCHEMA::cdcsim TO ci_api');
/* Mycroft (M4): the simulator's procedures (db/mycroft-simulator.sql, demonstration databases only) are the one way the API changes demonstration facts; they run as their owner, so the API needs only EXECUTE. */
/* One grant per procedure, never the schema: a procedure added to mycroft later is not callable by the API until someone grants it here. An earlier version of this script granted the whole schema, so that grant is taken away. */
IF DATABASE_PRINCIPAL_ID(N'ci_api') IS NOT NULL EXEC(N'REVOKE EXECUTE ON SCHEMA::mycroft FROM ci_api');
IF OBJECT_ID(N'mycroft.usp_Sim_StallApplications', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.usp_Sim_StallApplications TO ci_api');
IF OBJECT_ID(N'mycroft.usp_Sim_RecoverApplications', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.usp_Sim_RecoverApplications TO ci_api');
IF OBJECT_ID(N'mycroft.usp_Sim_CriticalWorkOrder', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.usp_Sim_CriticalWorkOrder TO ci_api');
IF OBJECT_ID(N'mycroft.usp_Sim_RecoverWorkOrder', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.usp_Sim_RecoverWorkOrder TO ci_api');
IF OBJECT_ID(N'mycroft.usp_Sim_SlipPace', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.usp_Sim_SlipPace TO ci_api');
IF OBJECT_ID(N'mycroft.usp_Sim_RecoverPace', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.usp_Sim_RecoverPace TO ci_api');
IF OBJECT_ID(N'mycroft.usp_Sim_ExpenseOverrun', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.usp_Sim_ExpenseOverrun TO ci_api');
IF OBJECT_ID(N'mycroft.usp_Sim_RecoverExpense', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.usp_Sim_RecoverExpense TO ci_api');
/* Living simulation (V7a): a season changes facts only through these procedures (db/sim-procedures.sql), which journal what they change; the API has no write of its own on them. */
IF OBJECT_ID(N'app.usp_SimStartSeason', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::app.usp_SimStartSeason TO ci_api');
IF OBJECT_ID(N'app.usp_SimAdvanceWeek', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::app.usp_SimAdvanceWeek TO ci_api');
IF OBJECT_ID(N'app.usp_SimReset', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::app.usp_SimReset TO ci_api');
IF OBJECT_ID(N'app.fnSimTerm', N'FN') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::app.fnSimTerm TO ci_api');
/* ci_etl: no access to mycroft or cdcsim. A write by ci_etl to a captured table is still captured, because the capture triggers belong to the schema owner and run with the owner's rights. */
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
