/*
Campus Insights - short stays (industry expansion V2j, E7) (db/seed/74-v2-shortstays.sql)
Run after db/01-schema.sql and the earlier seeds. Summer, intern, conference and partner enquiries for 2026 and 2027. All records are fictional.
One atomic transaction. It skips itself when already loaded, so it can be added to an existing database without a reset.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimProperty) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactShortStay)
 BEGIN
  /* Enquiries arrive through the winter and spring before each summer. C-001, beside a campus with a large intern intake, has many more. */
  ;WITH N AS(SELECT TOP(30) CONVERT(int,ROW_NUMBER() OVER(ORDER BY(SELECT NULL))) n FROM sys.all_objects),
  R AS(SELECT p.PropertyKey,p.PropertyCode,y.Summer,N.n,(p.PropertyKey*37+y.Summer*11+N.n*53)%1000 H
       FROM dw.DimProperty p CROSS JOIN(VALUES(2026),(2027))y(Summer) CROSS JOIN N
       WHERE N.n<=CASE WHEN p.PropertyCode=N'C-001' THEN 30 ELSE 9 END)
  INSERT INTO dw.FactShortStay(PropertyKey,BookingCode,SegmentCode,Beds,NightlyRate,ArrivalDate,DepartureDate,EnquiryDate,QuotedDate,HeldDate,ConfirmedDate)
  SELECT R.PropertyKey,N'SS-'+R.PropertyCode+N'-'+CONVERT(nvarchar(4),R.Summer)+N'-'+CONVERT(nvarchar(3),R.n),
         CASE WHEN R.PropertyCode=N'C-001' AND R.n%3<>0 THEN N'INTERN' ELSE CHOOSE(1+R.H%4,N'INTERN',N'CONFERENCE',N'SUMMER',N'PARTNER') END,
         2+R.H%38,34+R.H%22,d.Arrival,DATEADD(DAY,14+R.H%60,d.Arrival),d.Asked,
         CASE WHEN R.H%10<8 THEN DATEADD(DAY,3,d.Asked) END,CASE WHEN R.H%10<6 THEN DATEADD(DAY,12,d.Asked) END,CASE WHEN R.H%10<5 THEN DATEADD(DAY,30,d.Asked) END
  FROM R CROSS APPLY(SELECT DATEADD(DAY,R.H%45,DATEFROMPARTS(R.Summer,5,20)) Arrival,DATEADD(DAY,(R.H*7)%170,DATEFROMPARTS(R.Summer-1,11,1)) Asked)d;
 END
 COMMIT TRANSACTION;
 PRINT N'short stays (industry expansion V2j, E7) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
