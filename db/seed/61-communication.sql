/*
Campus Insights - communication hub seed (collaboration C1) (db/seed/61-communication.sql)
Run after seed 60. Gives the hub a history (an event and an app delivery for each current exception owner), one person away with cover, and a few staff channel choices.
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
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.pm.c001') RAISERROR(N'Load seed 60 first.',16,1);

 /* The owner notices seed 60 put in the bell, now with the event behind each and the delivery record. */
 INSERT INTO comm.Event(EventCode,EventVersion,SourceAppCode,SubjectTypeCode,SubjectPublicId,PropertyKey,DutyCode,SeverityCode,AttentionCode,Title,Summary,TargetRoute,DedupText,OccurredAtUtc)
 SELECT N'EXCEPTION_OWNER',1,N'INSIGHTS',N'EXCEPTION',e.PublicId,e.PropertyKey,a.DutyCode,e.SeverityCode,N'NOW',N'You own an exception',LEFT(e.Title,500),N'/work/exceptions/'+CONVERT(NVARCHAR(36),e.PublicId),
   N'SEED:OWNER:'+CONVERT(NVARCHAR(36),e.PublicId),a.AssignedAtUtc
 FROM app.ExceptionAssignment a JOIN app.Exception e ON e.ExceptionKey=a.ExceptionKey
 WHERE a.EndedAtUtc IS NULL AND NOT EXISTS(SELECT 1 FROM comm.Event x WHERE x.DedupText=N'SEED:OWNER:'+CONVERT(NVARCHAR(36),e.PublicId));
 INSERT INTO comm.Delivery(EventKey,AppUserKey,ChannelCode,OutcomeCode,IsSimulated,ReasonCode,AppNotificationKey,CreatedAtUtc)
 SELECT v.EventKey,n.AppUserKey,N'IN_APP',N'SENT',0,N'ADDRESSED',n.AppNotificationKey,v.OccurredAtUtc
 FROM comm.Event v JOIN app.AppNotification n ON n.NotificationTypeCode=N'EXCEPTION_OWNER' AND n.RelatedEntityPublicId=v.SubjectPublicId
 WHERE v.DedupText LIKE N'SEED:OWNER:%' AND NOT EXISTS(SELECT 1 FROM comm.Delivery x WHERE x.EventKey=v.EventKey AND x.AppUserKey=n.AppUserKey);

 /* Most owners have answered, so the first sweep passes on only the ones at E-001, which the walk-through uses. */
 UPDATE a SET AcknowledgedAtUtc=DATEADD(HOUR,1,a.AssignedAtUtc)
 FROM app.ExceptionAssignment a JOIN app.Exception e ON e.ExceptionKey=a.ExceptionKey JOIN dw.DimProperty p ON p.PropertyKey=e.PropertyKey
 WHERE a.EndedAtUtc IS NULL AND a.AcknowledgedAtUtc IS NULL AND p.PropertyCode<>N'E-001' AND a.AssignedAtUtc<'2026-12-20';

 /* The C-001 property manager is away over the demonstration date, covered by their regional manager. */
 INSERT INTO app.Absence(AppUserKey,CoverUserKey,StartDate,EndDate,CreatedAtUtc)
 SELECT u.AppUserKey,c.AppUserKey,'2026-12-21','2027-01-04','2026-12-18T16:00:00'
 FROM app.AppUser u
 CROSS APPLY(SELECT TOP(1) r.AppUserKey FROM dw.DimProperty p
   JOIN app.UserScopeGrant g ON g.GrantTypeCode=N'ALLOW' AND (g.PropertyKey=p.PropertyKey OR g.RegionKey=p.RegionKey)
   JOIN app.AppUser r ON r.AppUserKey=g.AppUserKey AND r.ExternalSubject LIKE N'demo.regional%'
   WHERE p.PropertyCode=N'C-001' ORDER BY r.ExternalSubject) c
 WHERE u.ExternalSubject=N'demo.pm.c001' AND NOT EXISTS(SELECT 1 FROM app.Absence x WHERE x.AppUserKey=u.AppUserKey);

 /* Channel choices: the COO takes a daily email summary; the E-001 property manager takes email as it happens, with quiet hours. Both are simulated. */
 INSERT INTO comm.Preference(AppUserKey,KindCode,ChannelCode,ModeCode)
 SELECT u.AppUserKey,N'*',N'EMAIL',v.ModeCode FROM(VALUES(N'demo.coo',N'DAILY'),(N'demo.pm.e001',N'NOW'))v(Subject,ModeCode) JOIN app.AppUser u ON u.ExternalSubject=v.Subject
 WHERE NOT EXISTS(SELECT 1 FROM comm.Preference x WHERE x.AppUserKey=u.AppUserKey AND x.KindCode=N'*' AND x.ChannelCode=N'EMAIL');
 INSERT INTO comm.StaffSetting(AppUserKey,QuietStartMinute,QuietEndMinute)
 SELECT u.AppUserKey,1320,420 FROM app.AppUser u WHERE u.ExternalSubject=N'demo.pm.e001' AND NOT EXISTS(SELECT 1 FROM comm.StaffSetting x WHERE x.AppUserKey=u.AppUserKey);

 /* C1f: the E-001 front desk passes a maintenance item to whoever is named for it, and it waits to be accepted. Skipped when nobody is named. */
 INSERT INTO app.DutyHandoff(PropertyKey,DutyCode,SourceAppCode,BodyText,FromUserKey,ToUserKey,CreatedAtUtc,UpdatedAtUtc)
 SELECT p.PropertyKey,N'MAINTENANCE',N'LIVING_TEAM',N'The lobby door closer is slamming, and two residents have mentioned it at the desk.',u.AppUserKey,c.AppUserKey,'2026-12-22T09:15:00','2026-12-22T09:15:00'
 FROM dw.DimProperty p JOIN app.AppUser u ON u.ExternalSubject=N'demo.living.desk'
 CROSS APPLY(SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(p.PropertyKey,N'MAINTENANCE','2026-12-22T09:15:00') ORDER BY CandidateRank) c
 WHERE p.PropertyCode=N'E-001' AND NOT EXISTS(SELECT 1 FROM app.DutyHandoff x WHERE x.FromUserKey=u.AppUserKey);
 COMMIT TRANSACTION;
 PRINT 'Campus Insights communication hub seed (C1) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 61-communication.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
