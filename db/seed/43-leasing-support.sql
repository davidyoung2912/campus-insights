/*
Campus Insights - Campus Leasing family supporter seed (LSG12) (db/seed/43-leasing-support.sql)
Run after db/01-schema.sql and seeds 25, 39 and 40. Adds a move-in guide for each listed property and one share from the demonstration applicant to the demonstration supporter.
All fictional. One atomic transaction. Each part skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.LeasingListing) RAISERROR(N'Load seed 25 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.supporter') RAISERROR(N'Load seed 39 first.',16,1);

 IF NOT EXISTS(SELECT 1 FROM app.LeasingMoveInGuide)
  INSERT INTO app.LeasingMoveInGuide(PropertyKey,ArrivalText,ParkingText,LoadingText,ServicesText,ReviewedOn)
  SELECT l.PropertyKey,
    N'Arrive in the time you were given. Start at the front desk for keys and a welcome pack, and bring photo identification.',
    N'There is no parking on site. Use a public car park nearby and walk in.',
    N'Unload for up to 30 minutes at the marked loading area. Lifts can be busy in the first hour. Trolleys are lent at the desk.',
    N'A grocery shop, pharmacy and hardware store are usually within a short ride. See the nearby places on the property page.',
    '2026-11-20'
  FROM app.LeasingListing l;

 /* Where the listing shows parking, say how to use it on the day. */
 UPDATE g SET ParkingText=N'Short stays near the entrance on arrival, then move the car to visitor spaces or the street.'
 FROM app.LeasingMoveInGuide g JOIN app.LeasingAmenity a ON a.PropertyKey=g.PropertyKey AND a.AmenityCode=N'PARKING';

 IF NOT EXISTS(SELECT 1 FROM app.LeasingShare)
 BEGIN
  DECLARE @Owner BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.applicant');
  DECLARE @Now DATETIME2(3)=SYSUTCDATETIME();
  INSERT INTO app.LeasingSavedPlace(AppUserKey,PropertyKey,SavedAtUtc)
  SELECT @Owner,p.PropertyKey,@Now FROM dw.DimProperty p
  WHERE p.PropertyCode IN(N'E-001',N'E-002') AND NOT EXISTS(SELECT 1 FROM app.LeasingSavedPlace s WHERE s.AppUserKey=@Owner AND s.PropertyKey=p.PropertyKey);
  /* The label and note columns were added by the schema script (LSG9). */
  UPDATE s SET LabelText=v.LabelText,NoteText=v.NoteText
  FROM app.LeasingSavedPlace s JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey
  JOIN(VALUES(N'E-001',N'Close to class',N'The walk is short and the study rooms look good.'),(N'E-002',N'Cheaper option',N'Ask about the parking.'))v(Code,LabelText,NoteText) ON v.Code=p.PropertyCode
  WHERE s.AppUserKey=@Owner AND s.NoteText IS NULL;
  INSERT INTO app.LeasingShare(OwnerUserKey,SupporterEmail,CreatedAtUtc,ExpiresAtUtc,IncludeNotes,IncludePlanLinks,AllowCallbackLink)
  VALUES(@Owner,N'demo.leasing.supporter@campusinsights.local',@Now,DATEADD(DAY,60,@Now),1,1,1);
  DECLARE @Share BIGINT=SCOPE_IDENTITY();
  INSERT INTO app.LeasingShareProperty(LeasingShareKey,PropertyKey)
  SELECT @Share,PropertyKey FROM dw.DimProperty WHERE PropertyCode IN(N'E-001',N'E-002');
 END

 COMMIT TRANSACTION;
 PRINT 'Campus Insights Campus Leasing family supporter seed (LSG12) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 43-leasing-support.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
