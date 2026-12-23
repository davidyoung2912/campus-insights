/*
Campus Insights - handover, saved answers, a closed case and a roll-out (collaboration C10) (db/seed/111-c10-handover-knowledge.sql)
Run after seed 110. One handover offered at E-001, two saved answers (one due for review), a closed repair case that the open one finds as "seen before" with a proposed template, and a roll-out
across three properties. Re-running changes nothing that is already there. Everyone is fictional. One atomic transaction.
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
 DECLARE @coo BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.coo');
 DECLARE @property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
 IF @pm IS NULL OR @coo IS NULL OR @property IS NULL RAISERROR(N'Load seed 60 first.',16,1);

 /* The person behind the E-001 manager for maintenance is offered that duty. */
 DECLARE @backup BIGINT=(SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(@property,N'MAINTENANCE','2026-12-22T12:00:00') WHERE AppUserKey<>@pm ORDER BY CandidateRank);
 IF @backup IS NOT NULL AND NOT EXISTS(SELECT 1 FROM app.HandoverPack WHERE PropertyKey=@property AND FromUserKey=@pm)
  INSERT app.HandoverPack(PropertyKey,DutyCode,FromUserKey,ToUserKey,NoteText,StatusCode,CreatedByUserKey,CreatedAtUtc)
  VALUES(@property,N'MAINTENANCE',@pm,@backup,N'I am moving to the renewal work in January. The east stack leak is the one to watch.',N'OFFERED',@pm,'2026-12-21T16:00:00');

 INSERT app.KnowledgeNote(Title,QuestionText,AnswerText,PropertyKey,DutyCode,PlaybookCode,SourceTypeCode,OwnerUserKey,ReviewDate,StatusCode,CreatedByUserKey,CreatedAtUtc,UpdatedAtUtc)
 SELECT v.Title,v.Question,v.Answer,CASE WHEN v.OnProperty=1 THEN @property END,v.Duty,NULL,N'SCRATCH',v.Owner,v.Review,N'CURRENT',v.Owner,'2026-09-15T15:00:00','2026-09-15T15:00:00'
 FROM(VALUES
  (N'Shutting off water to the east stack',N'Where is the shut-off for the east stack leak?',N'The valve is in the ground-floor mechanical room, second from the door. Tell the front desk before closing it: it takes the water from twelve units.',CAST(1 AS BIT),N'MAINTENANCE',@pm,CAST('2027-03-15' AS DATE)),
  (N'When a repair needs a second visit',N'What do we do when a repair does not hold?',N'Open a case the second time, ask the vendor what they found, and do not replace finishes until the cause is known.',CAST(0 AS BIT),N'MAINTENANCE',@coo,CAST('2026-12-15' AS DATE))
 )v(Title,Question,Answer,OnProperty,Duty,Owner,Review)
 WHERE NOT EXISTS(SELECT 1 FROM app.KnowledgeNote n WHERE n.Title=v.Title);

 IF NOT EXISTS(SELECT 1 FROM app.CaseFile WHERE PropertyKey=@property AND Title=N'A leak under the east stairs came back')
 BEGIN
  INSERT app.CaseFile(PropertyKey,Title,TemplateCode,SourceTypeCode,StageCode,LeadUserKey,StandsText,CauseText,IsCauseUnknown,OutcomeCode,OutcomeText,OpenedByUserKey,OpenedAtUtc,UpdatedAtUtc,ClosedAtUtc)
  VALUES(@property,N'A leak under the east stairs came back',N'REPEAT_REPAIR',N'SCRATCH',N'CLOSED',@pm,N'Closed after a dry month.',N'A cracked fitting behind the riser, not the fixture that was replaced first.',0,N'FIXED',
   N'Dry for a month after the fitting was replaced.',@pm,'2026-10-05T15:00:00','2026-11-12T15:00:00','2026-11-12T15:00:00');
  DECLARE @case BIGINT=SCOPE_IDENTITY();
  INSERT app.CaseEvent(CaseFileKey,KindCode,DetailText,ByUserKey,AtUtc) VALUES(@case,N'OPENED',N'Case opened',@pm,'2026-10-05T15:00:00');
  INSERT app.CaseTemplateSaved(CaseFileKey,Label,TitleText,DutyCodesText,StateCode,ProposedByUserKey,ProposedAtUtc)
  VALUES(@case,N'Leak that comes back',N'A leak came back',N'MAINTENANCE,VENDOR',N'PROPOSED',@pm,'2026-11-13T15:00:00');
 END

 IF NOT EXISTS(SELECT 1 FROM app.RollOut WHERE InitiativeCode=N'PB-20261215-RISER001')
 BEGIN
  INSERT app.RollOut(Title,DescriptionText,PriorityCode,DueDate,InitiativeCode,LeadUserKey,CreatedByUserKey,CreatedAtUtc)
  VALUES(N'Check riser shut-off valves before the cold weeks',N'Find each riser valve, turn it once and record where it is.',N'HIGH','2027-01-08',N'PB-20261215-RISER001',@coo,@coo,'2026-12-15T15:00:00');
  INSERT app.ActionItem(ActionCode,PropertyKey,CreatedByUserKey,Title,Description,PriorityCode,StatusCode,DueDate,CreatedAtUtc,CompletedAtUtc,InitiativeCode)
  SELECT v.Code,p.PropertyKey,@coo,N'Check riser shut-off valves before the cold weeks',N'Find each riser valve, turn it once and record where it is.',N'HIGH',v.StatusCode,'2027-01-08','2026-12-15T15:00:00',v.Done,N'PB-20261215-RISER001'
  FROM(VALUES(N'ACT-S-RISER-1',N'E-001',N'IN_PROGRESS',CAST(NULL AS DATETIME2(3))),(N'ACT-S-RISER-2',N'C-003',N'COMPLETED',CAST('2026-12-18T17:00:00' AS DATETIME2(3))),(N'ACT-S-RISER-3',N'E-002',N'OPEN',CAST(NULL AS DATETIME2(3))))v(Code,PropertyCode,StatusCode,Done)
  JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode;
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
