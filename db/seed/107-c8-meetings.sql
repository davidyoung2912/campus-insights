/*
Campus Insights - meetings and decisions (collaboration C8) (db/seed/107-c8-meetings.sql)
Run after db/01-schema.sql and the earlier seeds. One monthly meeting of the East region with its attendees and topics, an open decision request and a decided one.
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
 DECLARE @coo BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.coo');
 DECLARE @cfo BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.cfo');
 DECLARE @rm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.regional.east');
 DECLARE @asset BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.asset.east');
 DECLARE @pm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001');
 DECLARE @e001 BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
 IF @coo IS NULL OR @cfo IS NULL OR @rm IS NULL OR @asset IS NULL OR @pm IS NULL OR @e001 IS NULL RAISERROR(N'Load seeds 01 and 60 first.',16,1);

 IF NOT EXISTS(SELECT 1 FROM app.DecisionRequest)
 BEGIN
  INSERT INTO app.MeetingPack(OwnerUserKey,Title,CadenceCode,NextMeetingDate,IsActive,CreatedAtUtc)
  VALUES(@rm,N'East monthly review',N'MONTHLY','20261217',1,'20261102');
  DECLARE @pack BIGINT=SCOPE_IDENTITY();
  INSERT INTO app.MeetingAgendaItem(MeetingPackKey,Position,Title,ViewRoute) VALUES(@pack,1,N'Occupancy and leasing',N'/performance'),(@pack,2,N'Month against budget',N'/finance');
  INSERT INTO app.MeetingAttendee(MeetingPackKey,AppUserKey,RoleCode,AddedAtUtc)
  VALUES(@pack,@pm,N'ATTENDEE','20261102'),(@pack,@asset,N'FACILITATOR','20261102'),(@pack,@coo,N'ATTENDEE','20261102');
  INSERT INTO app.MeetingTopic(MeetingPackKey,Title,SourceCode,StateCode,Position,CarriedCount,AddedByUserKey,AddedAtUtc)
  VALUES(@pack,N'Turn parts that have not arrived',N'MANUAL',N'ACCEPTED',1,1,@pm,'20261110'),
        (@pack,N'Weekend front desk cover in January',N'MANUAL',N'PROPOSED',2,0,@pm,'20261214');

  INSERT INTO app.DecisionRequest(Title,QuestionText,OptionsText,RecommendedOption,RecommendationText,RequestedByUserKey,DeciderUserKey,PropertyKey,NeededByDate,ReviewDate,IsCommittee,StatusCode,RequestedAtUtc)
  VALUES(N'Second parts supplier for turns',N'Add a second supplier before the summer turn season?',N'Add a second supplier'+NCHAR(10)+N'Order earlier from the current one'+NCHAR(10)+N'Leave as it is',
         1,N'A second source shortens the wait when one order is late.',@pm,@coo,@e001,'20261218','20270901',0,N'OPEN','20261211');
  DECLARE @open BIGINT=SCOPE_IDENTITY();
  INSERT INTO app.DecisionView(DecisionRequestKey,AppUserKey,RoleCode,RespondByDate,ResponseCode,OptionNo,NoteText,RespondedAtUtc)
  VALUES(@open,@rm,N'CONSULTED','20261216',N'AGREE',1,N'Worth trying at Harborstone first.','20261212'),
        (@open,@cfo,N'CONSULTED','20261216',NULL,NULL,NULL,NULL);
  INSERT INTO app.DecisionEvent(DecisionRequestKey,AppUserKey,KindCode,AtUtc) VALUES(@open,@pm,N'ASKED','20261211');

  INSERT INTO app.Decision(DecidedByUserKey,PropertyKey,Title,Detail,DecidedDate)
  VALUES(@coo,@e001,N'Model unit refresh',N'Refresh one model unit. A single unit is enough to test the effect on tours.','20261120');
  DECLARE @decision BIGINT=SCOPE_IDENTITY();
  INSERT INTO app.DecisionRequest(Title,QuestionText,OptionsText,RecommendedOption,RequestedByUserKey,DeciderUserKey,PropertyKey,NeededByDate,ReviewDate,IsCommittee,StatusCode,RequestedAtUtc,
    ChosenOption,ReasonText,DecidedByUserKey,DecidedAtUtc,DecisionKey)
  VALUES(N'Model unit refresh',N'Refresh the model unit before spring tours?',N'Refresh one model unit'+NCHAR(10)+N'Refresh two'+NCHAR(10)+N'Do not refresh',1,@pm,@coo,@e001,
         '20261125','20261214',0,N'DECIDED','20261116',1,N'A single unit is enough to test the effect on tours.',@coo,'20261120',@decision);
  DECLARE @done BIGINT=SCOPE_IDENTITY();
  INSERT INTO app.DecisionEvent(DecisionRequestKey,AppUserKey,KindCode,NoteText,AtUtc)
  VALUES(@done,@pm,N'ASKED',NULL,'20261116'),(@done,@coo,N'DECIDED',N'Refresh one model unit. A single unit is enough to test the effect on tours.','20261120');
 END
 COMMIT TRANSACTION;
 PRINT N'meetings and decisions (collaboration C8) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
