/*
Campus Insights - cases, blockers and a question on a figure (collaboration C3) (db/seed/64-cases.sql)
Run after seed 63. Two cases with a story (repeat repairs at E-001, late turns at C-003), what they are waiting on, and one open question on occupancy at E-001.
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
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.pm.c003') RAISERROR(N'Load seed 60 first.',16,1);

 DROP TABLE IF EXISTS #Case;
 CREATE TABLE #Case(Code NVARCHAR(10) NOT NULL, PropertyCode NVARCHAR(30) NOT NULL, Lead NVARCHAR(100) NOT NULL, Title NVARCHAR(160) NOT NULL, TemplateCode NVARCHAR(30) NOT NULL,
  StageCode NVARCHAR(12) NOT NULL, Stands NVARCHAR(500) NOT NULL, NextDate DATE NOT NULL, Cause NVARCHAR(500) NULL, Stake DECIMAL(19,4) NULL, Basis NVARCHAR(200) NULL, Duty1 NVARCHAR(20) NOT NULL, Duty2 NVARCHAR(20) NOT NULL);
 INSERT INTO #Case VALUES
  (N'LEAK',N'E-001',N'demo.pm.e001',N'The same leak keeps coming back on the east stack',N'REPEAT_REPAIR',N'DIAGNOSING',
   N'Two repairs have not held. A plumber needs to open the riser before more drywall is replaced.','2026-12-23',NULL,4800,N'Estimated drywall, paint and one month of rent credit for two units','MAINTENANCE','VENDOR'),
  (N'TURNS',N'C-003',N'demo.pm.c003',N'Turns are running late for January',N'LATE_TURNS',N'DOING',
   N'Painting is on schedule. The flooring order is the thing to chase.','2026-12-28',N'The flooring order went in two weeks late.',NULL,NULL,'TURNS','LEASING');

 INSERT INTO app.CaseFile(PropertyKey,Title,TemplateCode,SourceTypeCode,StageCode,LeadUserKey,StandsText,TurnUserKey,NextDate,CauseText,StakeAmount,StakeBasisText,OpenedByUserKey,OpenedAtUtc,UpdatedAtUtc)
 SELECT p.PropertyKey,s.Title,s.TemplateCode,N'SCRATCH',s.StageCode,u.AppUserKey,s.Stands,u.AppUserKey,s.NextDate,s.Cause,s.Stake,s.Basis,u.AppUserKey,'2026-12-18T15:00:00','2026-12-21T17:00:00'
 FROM #Case s JOIN dw.DimProperty p ON p.PropertyCode=s.PropertyCode JOIN app.AppUser u ON u.ExternalSubject=s.Lead
 WHERE NOT EXISTS(SELECT 1 FROM app.CaseFile k WHERE k.PropertyKey=p.PropertyKey AND k.Title=s.Title);

 INSERT INTO app.CaseEvent(CaseFileKey,KindCode,DetailText,ByUserKey,AtUtc)
 SELECT k.CaseFileKey,N'OPENED',N'Case opened',k.OpenedByUserKey,k.OpenedAtUtc FROM app.CaseFile k JOIN #Case s ON s.Title=k.Title
 WHERE NOT EXISTS(SELECT 1 FROM app.CaseEvent e WHERE e.CaseFileKey=k.CaseFileKey);

 /* The first person named for each of the two teams, other than the lead. */
 INSERT INTO app.CaseParticipant(CaseFileKey,AppUserKey,DutyCode,AddedByUserKey,AddedAtUtc)
 SELECT k.CaseFileKey,c.AppUserKey,d.Duty,k.LeadUserKey,k.OpenedAtUtc
 FROM app.CaseFile k JOIN #Case s ON s.Title=k.Title
 CROSS APPLY(VALUES(s.Duty1),(s.Duty2))d(Duty)
 CROSS APPLY(SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(k.PropertyKey,d.Duty,k.OpenedAtUtc) WHERE AppUserKey<>k.LeadUserKey ORDER BY CandidateRank) c
 WHERE NOT EXISTS(SELECT 1 FROM app.CaseParticipant y WHERE y.CaseFileKey=k.CaseFileKey AND y.AppUserKey=c.AppUserKey);

 /* Up to two open exceptions and two open actions at the same property. */
 INSERT INTO app.CaseLink(CaseFileKey,SubjectTypeCode,SubjectPublicId,AddedByUserKey,AddedAtUtc)
 SELECT k.CaseFileKey,l.SubjectType,l.PublicId,k.LeadUserKey,k.OpenedAtUtc
 FROM app.CaseFile k JOIN #Case s ON s.Title=k.Title
 CROSS APPLY(
   SELECT * FROM (SELECT TOP(2) N'EXCEPTION' AS SubjectType,e.PublicId FROM app.Exception e WHERE e.PropertyKey=k.PropertyKey AND e.StatusCode IN(N'OPEN',N'IN_PROGRESS') ORDER BY e.ExceptionKey) x
   UNION ALL
   SELECT * FROM (SELECT TOP(2) N'ACTION' AS SubjectType,a.PublicId FROM app.ActionItem a WHERE a.PropertyKey=k.PropertyKey AND a.StatusCode IN(N'OPEN',N'IN_PROGRESS',N'BLOCKED') ORDER BY a.ActionItemKey) y) l
 WHERE NOT EXISTS(SELECT 1 FROM app.CaseLink z WHERE z.CaseFileKey=k.CaseFileKey);

 /* Each case waits on someone: the leak on the regional manager's approval, the turns on an order. */
 INSERT INTO app.Blocker(ItemTypeCode,ItemPublicId,PropertyKey,KindCode,OnUserKey,NoteText,CreatedByUserKey,CreatedAtUtc)
 SELECT N'CASE',k.PublicId,k.PropertyKey,v.Kind,c.AppUserKey,v.Note,k.LeadUserKey,'2026-12-21T17:00:00'
 FROM (VALUES(N'LEAK',N'APPROVAL',N'Approval to have the riser opened.'),(N'TURNS',N'ANSWER',N'A delivery date for the flooring order.'))v(Code,Kind,Note)
 JOIN #Case s ON s.Code=v.Code JOIN app.CaseFile k ON k.Title=s.Title
 CROSS APPLY(SELECT TOP(1) r.AppUserKey FROM app.UserScopeGrant g JOIN app.AppUser r ON r.AppUserKey=g.AppUserKey AND r.ExternalSubject LIKE N'demo.regional%'
   JOIN dw.DimProperty p ON p.PropertyKey=k.PropertyKey AND (g.PropertyKey=p.PropertyKey OR g.RegionKey=p.RegionKey)
   WHERE g.GrantTypeCode=N'ALLOW' ORDER BY r.ExternalSubject) c
 WHERE NOT EXISTS(SELECT 1 FROM app.Blocker b WHERE b.ItemPublicId=k.PublicId);

 INSERT INTO app.FigureQuestion(PropertyKey,AnchorKindCode,AnchorCode,QuestionText,AskedByUserKey,AskedAtUtc,RespondByDate)
 SELECT p.PropertyKey,N'METRIC',N'OCC-005',N'How much of this gap is the offline units, and when do they come back?',u.AppUserKey,'2026-12-21T16:00:00','2026-12-24'
 FROM dw.DimProperty p JOIN app.AppUser u ON u.ExternalSubject=N'demo.coo'
 WHERE p.PropertyCode=N'E-001' AND NOT EXISTS(SELECT 1 FROM app.FigureQuestion q WHERE q.PropertyKey=p.PropertyKey AND q.AnchorCode=N'OCC-005');
 INSERT INTO app.FigureQuestionTarget(FigureQuestionKey,AppUserKey)
 SELECT q.FigureQuestionKey,u.AppUserKey FROM app.FigureQuestion q JOIN dw.DimProperty p ON p.PropertyKey=q.PropertyKey AND p.PropertyCode=N'E-001'
 JOIN app.AppUser u ON u.ExternalSubject=N'demo.pm.e001'
 WHERE q.AnchorCode=N'OCC-005' AND NOT EXISTS(SELECT 1 FROM app.FigureQuestionTarget t WHERE t.FigureQuestionKey=q.FigureQuestionKey);

 COMMIT TRANSACTION;
 PRINT 'Campus Insights cases seed (C3) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 64-cases.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
