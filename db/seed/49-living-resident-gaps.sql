/*
Campus Insights - Campus Living resident gaps seed (LVP2) (db/seed/49-living-resident-gaps.sql)
Run after db/01-schema.sql and seeds 10 and 34. All people and words are fictional.
Adds: rules and accessibility text for the four amenities; who issued each resident notice; two notices for Priya, the first replaced by the second and both with a relevance date;
and one reply from the property team on Priya's repair that is in progress. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.Amenity) OR NOT EXISTS(SELECT 1 FROM app.ResidentTouchpoint) RAISERROR(N'Load the touchpoint and daily routine seeds first (seeds 10 and 34).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.ResidentTouchpoint WHERE TemplateCode=N'NOTICE_LAUNDRY_CLOSED')
 BEGIN
  UPDATE app.Amenity SET
    RulesText=CASE WHEN AmenityKey%2=1 THEN N'Leave the space as you found it. Guests only with their resident.' ELSE N'Keep noise low and finish on time so the next booking can start.' END,
    AccessText=CASE WHEN AmenityKey%2=1 THEN N'Step-free entrance from the lobby. Ask the front desk for help with the door.' ELSE N'Reached by lift. The nearest accessible restroom is on the ground floor.' END
  WHERE RulesText IS NULL;

  UPDATE app.ResidentTouchpoint SET IssuerText=CASE CategoryCode WHEN N'COMMUNITY' THEN N'Community team' WHEN N'PROMOTION' THEN N'Community team' ELSE N'Property office' END WHERE IssuerText IS NULL;

  INSERT INTO app.ResidentTouchpoint(ResidentProfileKey,TemplateCode,KindCode,CategoryCode,StageCode,TitleText,BodyText,StatusCode,IssuedOffsetDays,IssuerText,RelevantUntilOffsetDays)
  SELECT rp.ResidentProfileKey,v.TemplateCode,N'NOTICE',N'SERVICE',N'DAILY',v.Title,v.Body,N'DELIVERED',v.Issued,N'Property office',v.Until
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey AND u.ExternalSubject=N'demo.living.daily'
  CROSS APPLY(VALUES
   (N'NOTICE_LAUNDRY_CLOSED',N'Laundry room closed on Tuesday',N'The laundry room is closed on Tuesday morning while a machine is replaced.',-3,2),
   (N'NOTICE_LAUNDRY_MOVED',N'Laundry room now closed on Wednesday',N'The replacement moved to Wednesday morning. The laundry room is open on Tuesday.',-1,3))v(TemplateCode,Title,Body,Issued,Until);

  UPDATE o SET ReplacedByTouchpointKey=n.ResidentTouchpointKey
  FROM app.ResidentTouchpoint o JOIN app.ResidentTouchpoint n ON n.ResidentProfileKey=o.ResidentProfileKey AND n.TemplateCode=N'NOTICE_LAUNDRY_MOVED'
  WHERE o.TemplateCode=N'NOTICE_LAUNDRY_CLOSED';

  INSERT INTO app.ResidentTouchpointEvent(ResidentTouchpointKey,EventCode,ChannelCode,ActorKindCode,OccurredAtUtc)
  SELECT t.ResidentTouchpointKey,e.EventCode,N'IN_APP',N'SYSTEM',DATEADD(MINUTE,e.Minutes+t.IssuedOffsetDays*1440,SYSUTCDATETIME())
  FROM app.ResidentTouchpoint t CROSS APPLY(VALUES(N'CREATED',0),(N'DELIVERED',1))e(EventCode,Minutes)
  WHERE t.TemplateCode IN(N'NOTICE_LAUNDRY_CLOSED',N'NOTICE_LAUNDRY_MOVED');

  INSERT INTO app.ResidentRequestNote(ResidentRequestKey,AuthorCode,KindCode,NoteText,OffsetDays)
  SELECT r.ResidentRequestKey,N'TEAM',N'REPLY',N'A technician has looked at it and ordered a part. We will update this request when it arrives.',-1
  FROM app.ResidentRequest r JOIN app.ResidentProfile rp ON rp.ResidentProfileKey=r.ResidentProfileKey JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
  WHERE u.ExternalSubject=N'demo.living.daily' AND r.StatusCode=N'IN_PROGRESS';

  PRINT 'Campus Insights Campus Living resident gaps seed (LVP2) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living resident gaps seed (LVP2) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 49-living-resident-gaps.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
