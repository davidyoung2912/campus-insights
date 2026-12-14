/*
Campus Insights - Campus Living staff side seed (Campus Living CL7) (db/seed/11-resident-comms.sql)
Run after db/01-schema.sql and the earlier seeds (it needs the Campus Living residents of seeds 09 and 10 to have anything to show). All people and figures are fictional.
Adds the two permissions of the staff side (RESIDENTCOMMS.READ: see how residents are being talked to; RESIDENTCOMMS.SEND: send a templated notice or request, decide a large send
that someone else asked for, and withdraw an item), grants them to the employee roles that run properties, and adds four exception rules over resident touchpoints
(overdue requests, disputed acknowledgements, low pulse ratings, urgent items with no answer). Thresholds are untuned starting values (docs/kpi-fixtures.md section 43).
One atomic transaction. It skips itself when already loaded, so it can be added to an existing database without a reset (a database made before CL7 needs the new
db/01-schema.sql first, which a reset gives you).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
IF DB_NAME() <> N'CampusInsights' AND NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase')
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS; a hosted database is marked by reset-db.ps1 -Remote). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRY
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'PROPERTY_MANAGER') RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'RESIDENTCOMMS.READ')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'RESIDENTCOMMS.READ',N'Read resident communications',N'See how residents are being told things and asked to do things: counts by status, acknowledgement rate and answer time, and the oldest open items, by account and unit code only.'),
   (N'RESIDENTCOMMS.SEND',N'Send resident communications',N'Send a templated notice or request to one resident, a unit, a building, a lease phase or a property; decide a large send someone else asked for; withdraw an item. Never free text.');
  /* Employee domain only: the resident domain holds LIVING.* and nothing else (the trigger and app.AccessDomainPermission keep the two products apart). */
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode IN(N'RESIDENTCOMMS.READ',N'RESIDENTCOMMS.SEND');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'LEASING_MANAGER',N'COO',N'EXECUTIVE') AND p.PermissionCode=N'RESIDENTCOMMS.READ')
     OR (r.RoleCode IN(N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'COO') AND p.PermissionCode=N'RESIDENTCOMMS.SEND');
 END

 /* Rules for resident touchpoints. A resident-facing exception is not one of the revenue or turn kinds, so it carries the type OTHER. */
 INSERT INTO ops.ExceptionRule(RuleCode,RuleName,RuleKindCode,ExceptionTypeCode,MetricCode,DatasetCode,SeverityCode,ThresholdValue)
 SELECT v.RuleCode,v.RuleName,v.KindCode,N'OTHER',NULL,NULL,v.SeverityCode,v.Threshold FROM(VALUES
  (N'RULE-RESCOM-001',N'A resident request past its due date',N'RESIDENT_REQUESTS_OVERDUE_ABOVE',N'MEDIUM',0),
  (N'RULE-RESCOM-002',N'A resident disputing an acknowledgement',N'RESIDENT_DISPUTES_ABOVE',N'HIGH',0),
  (N'RULE-RESCOM-003',N'A low rating after an interaction',N'RESIDENT_LOW_PULSES_ABOVE',N'MEDIUM',0),
  (N'RULE-RESCOM-004',N'An urgent item with no answer',N'RESIDENT_URGENT_UNANSWERED_ABOVE',N'HIGH',0))v(RuleCode,RuleName,KindCode,SeverityCode,Threshold)
 WHERE NOT EXISTS(SELECT 1 FROM ops.ExceptionRule r WHERE r.RuleCode=v.RuleCode);

 PRINT 'Campus Insights Campus Living staff side seed (CL7) done.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 11-resident-comms.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
