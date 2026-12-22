/*
Campus Insights - licences, training and rule changes (industry expansion V3g, E15) (db/seed/88-v3-licences.sql)
Run after db/01-schema.sql and the earlier seeds. Licences and certificates with expiry dates, training counts by role and a register of fictional rule changes. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLicence)
 BEGIN
  /* A year's certificates for each property. E-002's rental licence has lapsed and W-001's fire certificate is close. */
  INSERT INTO dw.FactLicence(LicenceCode,PropertyKey,TypeCode,IssuedDate,ExpiryDate)
  SELECT N'LIC-'+p.PropertyCode+N'-'+t.Code,p.PropertyKey,t.Code,DATEADD(YEAR,-1,e.Expiry),e.Expiry
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,N'RENTAL'),(2,N'ELEVATOR'),(3,N'FIRE'),(4,N'BOILER'),(5,N'POOL'))t(Seq,Code)
  CROSS APPLY(SELECT CASE WHEN p.PropertyCode=N'E-002' AND t.Code=N'RENTAL' THEN CONVERT(date,'20261130') WHEN p.PropertyCode=N'W-001' AND t.Code=N'FIRE' THEN CONVERT(date,'20270122')
                         ELSE DATEADD(DAY,CONVERT(int,(p.PropertyKey*47+t.Seq*89)%330)+30,CONVERT(date,'20261201')) END Expiry)e
  WHERE NOT(t.Code=N'POOL' AND p.PropertyKey%3=0);

  INSERT INTO dw.FactTrainingCoverage(PropertyKey,CourseCode,AsOfDate,RoleCount,TrainedCount)
  SELECT p.PropertyKey,c.Code,CONVERT(date,'20261130'),n.Need,
         CASE WHEN p.PropertyCode=N'S-002' AND c.Code=N'FAIR_HOUSING' THEN n.Need/2 ELSE n.Need-CASE WHEN (p.PropertyKey*c.Seq)%7=0 THEN 2 ELSE 0 END END
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,N'FAIR_HOUSING'),(2,N'FIRE_SAFETY'),(3,N'DATA_PRIVACY'),(4,N'FIRST_AID'))c(Seq,Code)
  CROSS APPLY(SELECT 6+CONVERT(int,p.TotalBedCapacity/90)+c.Seq%2 Need)n;

  INSERT INTO dw.FactRuleChange(RuleCode,RegionKey,Title,PublishedDate,EffectiveDate,AssessedDate)
  SELECT v.Code,g.RegionKey,v.Title,v.Published,v.Effective,v.Assessed FROM dw.DimRegion g JOIN(VALUES
    (N'RC-001',N'EAST',N'Fees must be shown in the advertised price',CONVERT(date,'20260901'),CONVERT(date,'20270101'),CONVERT(date,NULL)),
    (N'RC-002',N'CENTRAL',N'Assistance animal requests answered within ten days',CONVERT(date,'20261015'),CONVERT(date,'20270201'),NULL),
    (N'RC-003',N'SOUTH',N'Security deposit return period shortened',CONVERT(date,'20261102'),CONVERT(date,'20270701'),NULL),
    (N'RC-004',N'WEST',N'Use of shared pricing software restricted',CONVERT(date,'20260605'),CONVERT(date,'20270101'),CONVERT(date,'20260920')),
    (N'RC-005',N'WEST',N'Building energy benchmarking filing added',CONVERT(date,'20261120'),CONVERT(date,'20270501'),NULL))v(Code,Region,Title,Published,Effective,Assessed) ON v.Region=g.RegionCode;
 END
 COMMIT TRANSACTION;
 PRINT N'licences, training and rule changes (industry expansion V3g, E15) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
