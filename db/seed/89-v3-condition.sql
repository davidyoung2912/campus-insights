/*
Campus Insights - furniture, pests, water and mould (industry expansion V3h, E16) (db/seed/89-v3-condition.sql)
Run after db/01-schema.sql and the earlier seeds. Furniture condition for every unit and two years of pest, leak and mould reports. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimUnit) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactFurniture)
 BEGIN
  /* Furniture was put in when a property opened, and about a third of it has been replaced since. Older properties have more in poor condition. */
  INSERT INTO dw.FactFurniture(UnitKey,PropertyKey,ConditionCode,InstalledDate,ReplacementCost)
  SELECT u.UnitKey,u.PropertyKey,CASE WHEN x.Installed<CONVERT(date,'20200901') AND (u.UnitKey*13)%10<3 THEN N'POOR' WHEN x.Installed<CONVERT(date,'20230101') AND (u.UnitKey*13)%10<6 THEN N'FAIR' ELSE N'GOOD' END,
         x.Installed,CONVERT(decimal(19,4),u.BedCapacity*950)
  FROM dw.DimUnit u JOIN dw.DimProperty p ON p.PropertyKey=u.PropertyKey
  CROSS APPLY(SELECT CASE WHEN (u.UnitKey*7)%3=0 OR p.OpenedDate IS NULL THEN DATEFROMPARTS(2021+CONVERT(int,u.UnitKey%5),8,1) ELSE p.OpenedDate END Installed)x;

  /* Reports over two years; S-003 has water after the storm, and a few units at E-003 keep having pests. */
  ;WITH U AS(SELECT u.UnitKey,u.PropertyKey,p.PropertyCode,ROW_NUMBER() OVER(PARTITION BY u.PropertyKey ORDER BY u.UnitCode) n FROM dw.DimUnit u JOIN dw.DimProperty p ON p.PropertyKey=u.PropertyKey),
  R AS(SELECT U.UnitKey,U.PropertyKey,CHOOSE(1+CONVERT(int,(U.UnitKey*11)%3),N'PEST',N'LEAK',N'MOULD') Code,
         DATEADD(DAY,CONVERT(int,(U.UnitKey*37)%700),CONVERT(date,'20250101')) Reported FROM U AS U WHERE U.UnitKey%11=0
       UNION ALL SELECT U.UnitKey,U.PropertyKey,N'LEAK',DATEADD(DAY,CONVERT(int,U.n%4),CONVERT(date,'20261208')) FROM U AS U WHERE U.PropertyCode=N'S-003' AND U.n<=18
       UNION ALL SELECT U.UnitKey,U.PropertyKey,N'PEST',DATEADD(DAY,v.Offset+CONVERT(int,U.n),CONVERT(date,'20260601')) FROM U AS U CROSS JOIN(VALUES(0),(70),(160))v(Offset) WHERE U.PropertyCode=N'E-003' AND U.n<=7)
  INSERT INTO dw.FactUnitIssue(ReportCode,UnitKey,PropertyKey,IssueCode,ReportedDate,ClearedDate)
  SELECT N'UI-'+CONVERT(nvarchar(20),ROW_NUMBER() OVER(ORDER BY R.Reported,R.UnitKey,R.Code)),R.UnitKey,R.PropertyKey,R.Code,R.Reported,
         CASE WHEN R.Reported>=CONVERT(date,'20261110') AND R.UnitKey%3<>0 THEN NULL ELSE DATEADD(DAY,2+CONVERT(int,(R.UnitKey*5)%17),R.Reported) END
  FROM R AS R WHERE R.Reported<=CONVERT(date,'20270930');
 END
 COMMIT TRANSACTION;
 PRINT N'furniture, pests, water and mould (industry expansion V3h, E16) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
