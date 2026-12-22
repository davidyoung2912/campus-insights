/*
Campus Insights - carry staff comments into threads (collaboration C2) (db/seed/63-threads.sql)
Run after seed 62. Copies action comments, note replies and finding comments into comm.Thread and comm.Message with their author and date, once each. Re-running copies only what is new.
The old tables are left as they are. One atomic transaction.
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
 DROP TABLE IF EXISTS #Carry;
 CREATE TABLE #Carry(SourceCode NVARCHAR(20) NOT NULL, SourceKey BIGINT NOT NULL, SubjectTypeCode NVARCHAR(20) NOT NULL, SubjectPublicId UNIQUEIDENTIFIER NOT NULL,
  PropertyKey BIGINT NULL, AuthorUserKey BIGINT NOT NULL, BodyText NVARCHAR(2000) NOT NULL, CreatedAtUtc DATETIME2(3) NOT NULL);

 INSERT INTO #Carry SELECT N'ACTION_COMMENT',k.ActionCommentKey,N'ACTION',a.PublicId,a.PropertyKey,k.AppUserKey,k.CommentText,k.CreatedAtUtc
 FROM app.ActionComment k JOIN app.ActionItem a ON a.ActionItemKey=k.ActionItemKey;
 INSERT INTO #Carry SELECT N'NOTE_REPLY',r.AnnotationReplyKey,N'NOTE',n.PublicId,n.PropertyKey,r.AuthorUserKey,r.BodyText,r.CreatedAtUtc
 FROM app.AnnotationReply r JOIN app.Annotation n ON n.AnnotationKey=r.AnnotationKey;
 /* Assignments stay with the finding: they are events, not talk. */
 INSERT INTO #Carry SELECT N'FINDING_NOTE',x.FindingNoteKey,N'FINDING',f.PublicId,f.PropertyKey,x.AuthorUserKey,x.BodyText,x.CreatedAtUtc
 FROM mycroft.FindingNote x JOIN mycroft.Finding f ON f.FindingKey=x.FindingKey WHERE x.KindCode=N'COMMENT' AND x.BodyText IS NOT NULL;

 INSERT INTO comm.Thread(SubjectTypeCode,SubjectPublicId,SideCode,PropertyKey,CreatedAtUtc)
 SELECT c.SubjectTypeCode,c.SubjectPublicId,N'INTERNAL',MIN(c.PropertyKey),MIN(c.CreatedAtUtc) FROM #Carry c
 WHERE NOT EXISTS(SELECT 1 FROM comm.Thread t WHERE t.SubjectTypeCode=c.SubjectTypeCode AND t.SubjectPublicId=c.SubjectPublicId AND t.MarkText=N'' AND t.SideCode=N'INTERNAL')
 GROUP BY c.SubjectTypeCode,c.SubjectPublicId;

 INSERT INTO comm.Message(ThreadKey,AuthorUserKey,TypeCode,BodyText,CreatedAtUtc,SourceCode,SourceKey)
 SELECT t.ThreadKey,c.AuthorUserKey,N'COMMENT',c.BodyText,c.CreatedAtUtc,c.SourceCode,c.SourceKey
 FROM #Carry c JOIN comm.Thread t ON t.SubjectTypeCode=c.SubjectTypeCode AND t.SubjectPublicId=c.SubjectPublicId AND t.MarkText=N'' AND t.SideCode=N'INTERNAL'
 WHERE NOT EXISTS(SELECT 1 FROM comm.Message m WHERE m.SourceCode=c.SourceCode AND m.SourceKey=c.SourceKey)
 ORDER BY c.CreatedAtUtc,c.SourceKey;
 COMMIT TRANSACTION;
 PRINT 'Campus Insights threads carry-over (C2) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 63-threads.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
