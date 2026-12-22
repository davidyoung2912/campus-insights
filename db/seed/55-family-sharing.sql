/*
Campus Insights - Campus Family sharing seed (FAM6) (db/seed/55-family-sharing.sql)
Run after db/01-schema.sql and seed 54. Gives the two demonstration accounts what the pre-arrival resident shares with them: the supporter the move-in progress and tasks, the delegate the
arrival, tasks and pickup, ending when move-in day is over. Re-running restores both (an access stopped while demonstrating comes back). All fictional. One atomic transaction.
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
 IF (SELECT COUNT(*) FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey
     WHERE r.ProductCode=N'family' AND u.ExternalSubject IN(N'demo.family.supporter',N'demo.family.delegate') AND r.RelationshipCode IN(N'SUPPORTER',N'DELEGATE'))<>2
  RAISERROR(N'Load the Campus Family personas seed first (seed 54).',16,1);

 UPDATE r SET StatusCode=N'ACTIVE', EndUtc=NULL,
   EndsAtMoveIn=CASE u.ExternalSubject WHEN N'demo.family.delegate' THEN 1 ELSE 0 END,
   PurposeText=CASE u.ExternalSubject WHEN N'demo.family.delegate' THEN N'Help with the drive and unloading on move-in day' ELSE N'Keeping up with the move' END
 FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey
 WHERE r.ProductCode=N'family' AND u.ExternalSubject IN(N'demo.family.supporter',N'demo.family.delegate') AND r.RelationshipCode IN(N'SUPPORTER',N'DELEGATE');

 INSERT INTO app.ConsentGrant(GrantorUserKey,GranteeUserKey,RelationshipKey,TopicCode,StartUtc)
 SELECT r.GrantedByUserKey,r.AppUserKey,r.RelationshipKey,v.Topic,'2026-01-01'
 FROM app.Relationship r
 JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey
 JOIN(VALUES(N'demo.family.supporter',N'MOVE_IN_STATUS'),(N'demo.family.supporter',N'MOVE_IN_TASKS'),
            (N'demo.family.delegate',N'MOVE_IN_LOGISTICS'),(N'demo.family.delegate',N'MOVE_IN_TASKS'),(N'demo.family.delegate',N'MOVE_IN_PICKUP'))v(Subject,Topic) ON v.Subject=u.ExternalSubject
 WHERE r.ProductCode=N'family' AND NOT EXISTS(SELECT 1 FROM app.ConsentGrant g WHERE g.RelationshipKey=r.RelationshipKey AND g.TopicCode=v.Topic AND g.StatusCode=N'ACTIVE');
 COMMIT TRANSACTION;
 PRINT 'Campus Insights Campus Family sharing seed (FAM6) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 55-family-sharing.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
