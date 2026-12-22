/*
Campus Insights - community programmes (industry expansion V4c, E19) (db/seed/96-v4-programmes.sql)
Run after db/01-schema.sql and the earlier seeds. Two years of community events with budget, spend, attendance and assistant hours. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactProgrammeEvent)
 BEGIN
  /* Two events a month at most properties. E-004 holds none in the August move-in month and C-003 spends on events few attend. */
  ;WITH M AS(SELECT TOP(33) DATEADD(MONTH,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20250101')) MonthStart FROM sys.all_columns),
  E AS(SELECT p.PropertyKey,p.PropertyCode,M.MonthStart,v.Slot,(p.PropertyKey*31+MONTH(M.MonthStart)*17+YEAR(M.MonthStart)+v.Slot*7) h
       FROM dw.DimProperty p CROSS JOIN M AS M CROSS JOIN(VALUES(1),(2))v(Slot)
       WHERE NOT(p.PropertyCode=N'E-004' AND MONTH(M.MonthStart)=8))
  INSERT INTO dw.FactProgrammeEvent(EventCode,PropertyKey,TypeCode,EventDate,PlannedCost,ActualCost,Attendance,AssistantHours)
  SELECT N'PG-'+E.PropertyCode+N'-'+CONVERT(nvarchar(6),E.MonthStart,112)+N'-'+CONVERT(nvarchar(2),E.Slot),E.PropertyKey,
         CASE WHEN MONTH(E.MonthStart)=8 THEN N'WELCOME' ELSE CHOOSE(1+CONVERT(int,E.h%4),N'SOCIAL',N'ACADEMIC',N'WELLBEING',N'SERVICE') END,
         DATEADD(DAY,CONVERT(int,3+(E.h*5)%22),E.MonthStart),x.Planned,CONVERT(decimal(19,4),x.Planned*(80+(E.h*3)%45)/100),
         CONVERT(int,CASE WHEN E.PropertyCode=N'C-003' THEN 5+E.h%8 ELSE 20+(E.h*7)%70 END),CONVERT(int,3+E.h%6)
  FROM E AS E CROSS APPLY(SELECT CONVERT(decimal(19,4),150+(E.h*13)%650) Planned)x;
 END
 COMMIT TRANSACTION;
 PRINT N'community programmes (industry expansion V4c, E19) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
