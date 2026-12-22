/*
Campus Insights - Campus Family move-in delegate seed (FAM8) (db/seed/57-family-delegate.sql)
Run after db/01-schema.sql and seeds 54 and 55. Gives the demonstration delegate two tasks the pre-arrival resident assigned and one room key pickup, and clears any delay report and contact
number left by an earlier demonstration. Task dates and the pickup are counted from today, and re-running puts them back. All fictional. One atomic transaction.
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
 DECLARE @Rel BIGINT=(SELECT r.RelationshipKey FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey
                     WHERE u.ExternalSubject=N'demo.family.delegate' AND r.ProductCode=N'family' AND r.RelationshipCode=N'DELEGATE');
 IF @Rel IS NULL RAISERROR(N'Load the Campus Family personas seed first (seed 54).',16,1);
 DECLARE @Today DATE=CAST(SYSUTCDATETIME() AS DATE);

 UPDATE t SET StatusCode=N'OPEN', AcknowledgedAtUtc=NULL, CompletedAtUtc=NULL, DueDate=DATEADD(DAY,v.Days,@Today)
 FROM app.FamilyShareTask t JOIN(VALUES(N'CONFIRM_ARRIVAL',3),(N'HELP_UNLOAD',14))v(Code,Days) ON v.Code=t.TaskCode
 WHERE t.RelationshipKey=@Rel AND t.StatusCode<>N'WITHDRAWN';

 INSERT INTO app.FamilyShareTask(RelationshipKey,TaskCode,DueDate)
 SELECT @Rel,v.Code,DATEADD(DAY,v.Days,@Today) FROM(VALUES(N'CONFIRM_ARRIVAL',3),(N'HELP_UNLOAD',14))v(Code,Days)
 WHERE NOT EXISTS(SELECT 1 FROM app.FamilyShareTask t WHERE t.RelationshipKey=@Rel AND t.TaskCode=v.Code AND t.StatusCode<>N'WITHDRAWN');

 DELETE FROM app.FamilyPickup WHERE RelationshipKey=@Rel;
 INSERT INTO app.FamilyPickup(RelationshipKey,ItemCode,TaskCode,ExpiresAtUtc) VALUES(@Rel,N'ROOM_KEY',N'PU-DEMO42',DATEADD(DAY,14,SYSUTCDATETIME()));
 DELETE FROM app.FamilyArrivalDelay WHERE RelationshipKey=@Rel;
 DELETE FROM app.FamilyContactVerification WHERE RelationshipKey=@Rel;
 COMMIT TRANSACTION;
 PRINT 'Campus Insights Campus Family move-in delegate seed (FAM8) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 57-family-delegate.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
