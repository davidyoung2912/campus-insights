/*
Campus Insights - shared work with vendors, universities and owners (collaboration C9) (db/seed/108-c9-shared.sql)
Run after db/01-schema.sql and the earlier seeds. One update to a vendor job, one to a university package and one owner publication with a question waiting for an answer.
Everyone and every figure is fictional. It skips itself when already loaded. One atomic transaction.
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
 DECLARE @legal BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.legal');
 DECLARE @pm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001');
 DECLARE @investor BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.investor');
 DECLARE @vehicle BIGINT=(SELECT OwnershipVehicleKey FROM dw.DimOwnershipVehicle WHERE VehicleCode=N'OV-FUND');
 IF @legal IS NULL OR @pm IS NULL OR @investor IS NULL OR @vehicle IS NULL RAISERROR(N'Load seeds 01 and 60 first.',16,1);
 DECLARE @job BIGINT=(SELECT TOP(1) m.CrewJobKey FROM app.CrewJobMessage m WHERE m.SideCode=N'VENDOR' ORDER BY m.CrewJobMessageKey);
 DECLARE @package BIGINT=(SELECT TOP(1) ConnectPackageKey FROM app.ConnectPackage WHERE StatusCode=N'APPROVED' AND Title=N'Fall quarter-start scorecard' ORDER BY ConnectPackageKey);
 IF @job IS NULL OR @package IS NULL RAISERROR(N'Load the Campus Crew and Campus Connect seeds first (seeds 21 and 30).',16,1);

 IF NOT EXISTS(SELECT 1 FROM app.Publication)
 BEGIN
  INSERT INTO app.Publication(KindCode,CrewJobKey,BodyText,ReplyByDate,PublishedByUserKey,PublishedAtUtc)
  VALUES(N'CREW_JOB',@job,N'The office closes at 3 pm on 24 December, so collect the key before then. Please confirm the day you will attend.','2026-12-23',@pm,'2026-12-14T11:30:00');
  INSERT INTO app.Publication(KindCode,ConnectPackageKey,BodyText,PublishedByUserKey,PublishedAtUtc)
  VALUES(N'CONNECT_PACKAGE',@package,N'The winter update will use the same measures. Tell us if the housing office needs another cut before it is prepared.',@legal,'2026-12-10T16:00:00');
  INSERT INTO app.Publication(KindCode,OwnershipVehicleKey,Title,BodyText,ContentJson,AsOfDate,PublishedByUserKey,PublishedAtUtc)
  VALUES(N'OWNER',@vehicle,N'Year-end reporting dates',N'The dates below are when each year-end item reaches you. Ask here if one of them does not work.',
   N'{"Columns":["Item","Expected"],"Rows":[["Fourth quarter summary","29 Jan 2027"],["Tax package","15 Mar 2027"]]}','2026-12-14',@legal,'2026-12-15T10:00:00');
  INSERT INTO app.PublicationNote(PublicationKey,SideCode,AuthorUserKey,NoteText,CreatedAtUtc)
  VALUES(SCOPE_IDENTITY(),N'OWNER',@investor,N'Can the tax package arrive a week earlier this year?','2026-12-16T09:20:00');
 END
 COMMIT TRANSACTION;
 PRINT N'shared outside (collaboration C9) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
