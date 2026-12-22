/*
Campus Insights - early warning (collaboration C5) (db/seed/80-early-warning.sql)
Run after db/01-schema.sql and seed 79. The knock-on rule switches and two heads-ups at E-001. Alerts are not seeded: the hourly job raises them from the records.
Re-running changes nothing that is already there. Everyone is fictional. One atomic transaction.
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
 DECLARE @pm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001');
 DECLARE @property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
 IF @pm IS NULL OR @property IS NULL RAISERROR(N'Load seed 60 first.',16,1);
 DECLARE @maintenance BIGINT=(SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(@property,N'MAINTENANCE','2026-12-21T17:00:00') ORDER BY CandidateRank);
 DECLARE @desk BIGINT=(SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(@property,N'FRONT_DESK','2026-12-21T17:10:00') ORDER BY CandidateRank);

 INSERT INTO ops.KnockOnRule(RuleCode)
 SELECT v.Code FROM (VALUES(N'TURN_SIGNED_BED'),(N'MILESTONE_SLIP'),(N'RATE_APPROVED'),(N'PACE_MOVED'),(N'CONTRACT_LAPSE'),(N'VISIT_BLOCKED'),(N'COST_OVER'),
   (N'VACANT_SLOW_LEADS'),(N'MARKET_CHANGE'),(N'DATA_STALE'),(N'OBLIGATION_EVIDENCE'))v(Code)
 WHERE NOT EXISTS(SELECT 1 FROM ops.KnockOnRule r WHERE r.RuleCode=v.Code);

 INSERT INTO app.HeadsUp(PropertyKey,DutyCode,NoteText,ExpectedDate,RaisedByUserKey,RaisedAtUtc,OwnerUserKey)
 SELECT @property,v.Duty,v.Note,v.Expected,@pm,v.At,CASE v.Duty WHEN N'MAINTENANCE' THEN @maintenance ELSE @desk END
 FROM (VALUES(N'MAINTENANCE',N'The east stack riser may leak again in the next hard freeze.',CONVERT(DATE,'2027-01-08'),CONVERT(DATETIME2(3),'2026-12-21T17:00:00')),
             (N'FRONT_DESK',N'Several January arrivals land outside office hours, so keys may not be ready.',CONVERT(DATE,'2027-01-04'),CONVERT(DATETIME2(3),'2026-12-21T17:10:00')))v(Duty,Note,Expected,At) WHERE NOT EXISTS(SELECT 1 FROM app.HeadsUp h WHERE h.NoteText=v.Note);
 COMMIT TRANSACTION;
 PRINT N'Early warning rows loaded (seed 80).';
END TRY
BEGIN CATCH
 IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
GO
SET NOEXEC OFF;
GO
