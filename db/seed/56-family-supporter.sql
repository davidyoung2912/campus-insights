/*
Campus Insights - Campus Family supporter seed (FAM7) (db/seed/56-family-supporter.sql)
Run after db/01-schema.sql and seeds 54 and 55. Gives the demonstration supporter two tasks the pre-arrival resident assigned and one answered question. Task dates are counted from today, and
re-running puts both tasks back to open. All fictional. One atomic transaction.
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
                     WHERE u.ExternalSubject=N'demo.family.supporter' AND r.ProductCode=N'family' AND r.RelationshipCode=N'SUPPORTER');
 IF @Rel IS NULL RAISERROR(N'Load the Campus Family personas seed first (seed 54).',16,1);
 DECLARE @Today DATE=CAST(SYSUTCDATETIME() AS DATE);

 UPDATE t SET StatusCode=N'OPEN', AcknowledgedAtUtc=NULL, CompletedAtUtc=NULL, DueDate=DATEADD(DAY,v.Days,@Today)
 FROM app.FamilyShareTask t JOIN(VALUES(N'PLAN_TRAVEL',5),(N'GATHER_SUPPLIES',12))v(Code,Days) ON v.Code=t.TaskCode
 WHERE t.RelationshipKey=@Rel AND t.StatusCode<>N'WITHDRAWN';

 INSERT INTO app.FamilyShareTask(RelationshipKey,TaskCode,DueDate)
 SELECT @Rel,v.Code,DATEADD(DAY,v.Days,@Today) FROM(VALUES(N'PLAN_TRAVEL',5),(N'GATHER_SUPPLIES',12))v(Code,Days)
 WHERE NOT EXISTS(SELECT 1 FROM app.FamilyShareTask t WHERE t.RelationshipKey=@Rel AND t.TaskCode=v.Code AND t.StatusCode<>N'WITHDRAWN');

 IF NOT EXISTS(SELECT 1 FROM app.FamilySupportCase WHERE ReferenceCode=N'FQ-DEMO01')
  INSERT INTO app.FamilySupportCase(RelationshipKey,ReferenceCode,TopicCode,MessageText,StatusCode,AnswerText,CreatedAtUtc,AnsweredAtUtc)
  VALUES(@Rel,N'FQ-DEMO01',N'PROPERTY',N'Is there somewhere to wait while the car is being unloaded?',N'ANSWERED',
         N'Yes. The lobby seating by the front desk is open to guests on move-in days.',DATEADD(DAY,-3,SYSUTCDATETIME()),DATEADD(DAY,-2,SYSUTCDATETIME()));
 COMMIT TRANSACTION;
 PRINT 'Campus Insights Campus Family supporter seed (FAM7) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 56-family-supporter.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
