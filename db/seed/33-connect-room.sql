/*
Campus Insights - Campus Connect evidence room seed (CON6) (db/seed/33-connect-room.sql)
Run after db/01-schema.sql (which adds app.ConnectComment and app.ConnectAccessEvent) and seed 30 (the approved package of P3-JUNIPER). Adds one partner comment on that package with a
Campus reply, one comment still waiting for a reply, and a few access events, so the staff audit has something to show. Every name is fictional. One atomic transaction. It skips itself
when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.ConnectPackage WHERE StatusCode=N'APPROVED') RAISERROR(N'Load the Campus Connect packages seed first (seed 30).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.ConnectComment)
 BEGIN
  DECLARE @Pk BIGINT=(SELECT TOP 1 k.ConnectPackageKey FROM app.ConnectPackage k WHERE k.StatusCode=N'APPROVED' AND k.Title=N'Fall quarter-start scorecard' ORDER BY k.ConnectPackageKey);
  DECLARE @Ag BIGINT=(SELECT ConnectAgreementKey FROM app.ConnectPackage WHERE ConnectPackageKey=@Pk);
  DECLARE @Partner BIGINT=(SELECT TOP 1 AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.connect.director');
  DECLARE @Staff BIGINT=(SELECT TOP 1 AppUserKey FROM app.AppUser WHERE AccessDomainCode=N'EMPLOYEE' AND ExternalSubject LIKE N'demo.%' ORDER BY AppUserKey);
  IF @Pk IS NULL OR @Partner IS NULL OR @Staff IS NULL RAISERROR(N'The approved package, a Campus Connect account or a demonstration staff account was not found.',16,1);
  INSERT INTO app.ConnectComment(ConnectPackageKey,SideCode,ReplyToCommentKey,AuthorUserKey,NoteText,CreatedAtUtc)
  VALUES(@Pk,N'PARTNER',NULL,@Partner,N'Can the next package show the same four measures at month end?',DATEADD(DAY,-20,SYSUTCDATETIME()));
  DECLARE @First BIGINT=SCOPE_IDENTITY();
  INSERT INTO app.ConnectComment(ConnectPackageKey,SideCode,ReplyToCommentKey,AuthorUserKey,NoteText,CreatedAtUtc)
  VALUES(@Pk,N'CAMPUS',@First,@Staff,N'Yes. The month-end package uses the same four measures and is waiting for approval.',DATEADD(DAY,-19,SYSUTCDATETIME()));
  INSERT INTO app.ConnectComment(ConnectPackageKey,SideCode,ReplyToCommentKey,AuthorUserKey,NoteText,CreatedAtUtc)
  VALUES(@Pk,N'PARTNER',NULL,@Partner,N'Please confirm the date the snapshot was taken.',DATEADD(DAY,-2,SYSUTCDATETIME()));
  INSERT INTO app.ConnectAccessEvent(ConnectAgreementKey,UserKey,RoleCode,KindCode,OccurredAtUtc)
  VALUES(@Ag,@Partner,N'DIRECTOR',N'ROOM_OPENED',DATEADD(DAY,-21,SYSUTCDATETIME())),(@Ag,@Partner,N'DIRECTOR',N'COMMENT_ADDED',DATEADD(DAY,-20,SYSUTCDATETIME())),
        (@Ag,@Partner,N'DIRECTOR',N'ROOM_OPENED',DATEADD(DAY,-2,SYSUTCDATETIME())),(@Ag,@Partner,N'DIRECTOR',N'COMMENT_ADDED',DATEADD(DAY,-2,SYSUTCDATETIME()));
 END
 PRINT 'Campus Insights Campus Connect evidence room seed (CON6) done.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 33-connect-room.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
