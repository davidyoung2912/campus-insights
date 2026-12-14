/*
Campus Insights - playbooks seed (Phase 27 C5) (db/seed/14-playbooks.sql)
Run after db/01-schema.sql and seeds 01 to 13. Adds the playbooks Winston and the chart recommendation panel choose from. A playbook is the condition it answers, when it applies, the step in words,
the role that owns it and the measure to re-measure; the code selects, and nothing here predicts an improvement. Review days are untuned starting values. All text is fictional guidance for the demonstration.
Skips itself when already loaded, so it can be run on an existing database without a reset (after db/01-schema.sql, which adds app.Playbook).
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'REGIONAL_MANAGER') RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Playbook)
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'PACE-CONTRIBUTORS',N'PACE_GAP',N'ALWAYS',N'Check the properties that contribute most to the pace gap',
    N'For each of the three properties with the largest contribution, compare its net leased beds with last year at the same days before term start, and confirm the figures with the property team.',
    N'REGIONAL_MANAGER',N'LEA-012',14,N'The gap may be concentrated in a few properties rather than spread across the scope.',10),
   (N'PACE-FUNNEL',N'PACE_GAP',N'ALWAYS',N'Compare the leasing stage rates at the top contributors',
    N'At each of the three largest contributors, compare the lead to application and the application to lease rates with the rates across the same scope, and note which stage is lower.',
    N'LEASING_MANAGER',N'LEA-012',14,N'A lower rate at one stage may be where leases are being lost, which a stage review can confirm or rule out.',20),
   (N'PACE-LIKE-FOR-LIKE',N'PACE_GAP',N'NOT_LIKE_FOR_LIKE',N'Confirm the comparison is like for like',
    N'For each property whose target beds changed since last year, confirm the bed count and target used for both years before the gap is quoted to anyone.',
    N'ANALYST',N'LEA-012',7,N'A changed target can move the gap without any change in leasing.',30),
   (N'PACE-MISSING-SNAPSHOTS',N'PACE_GAP',N'HAS_EXCLUDED',N'Find the properties with no pace snapshot to compare',
    N'List the properties left out of the gap because a pace snapshot is missing now or at the matched day last year, and ask the data team when each snapshot will load.',
    N'ANALYST',N'LEA-012',7,NULL,40);
 END
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
