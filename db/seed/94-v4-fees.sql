/*
Campus Insights - fees and price disclosure (industry expansion V4a, E17) (db/seed/94-v4-fees.sql)
Run after db/01-schema.sql and the earlier seeds. A fee schedule for every property, listing checks by channel over a year and a fictional disclosure rule for each region. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactFee)
 BEGIN
  ;WITH T AS(SELECT v.* FROM(VALUES(N'UTILITY',35,1),(N'TECHNOLOGY',25,1),(N'AMENITY',18,1),(N'VALET_TRASH',22,1),(N'PEST',6,1),(N'PARKING',60,0),(N'PET',40,0))v(Code,Amount,Mandatory))
  INSERT INTO dw.FactFee(FeeCode,PropertyKey,FeeTypeCode,MonthlyAmount,IsMandatory,ApprovedDate,YearIncome,BilledCount,WaivedCount,WaivedAmount)
  SELECT N'FE-'+p.PropertyCode+N'-'+t.Code,p.PropertyKey,t.Code,t.Amount+CONVERT(int,p.PropertyKey%4)*2,t.Mandatory,
         CASE WHEN p.PropertyCode=N'W-002' AND t.Code=N'VALET_TRASH' THEN NULL ELSE CONVERT(date,'20250801') END,
         b.Billed*12*(t.Amount+CONVERT(int,p.PropertyKey%4)*2),b.Billed,x.Waived,x.Waived*(t.Amount+CONVERT(int,p.PropertyKey%4)*2)
  FROM dw.DimProperty p CROSS JOIN T AS t
  CROSS APPLY(SELECT CONVERT(int,p.TotalBedCapacity*CASE WHEN t.Mandatory=1 THEN 0.92 WHEN t.Code=N'PARKING' THEN 0.35 ELSE 0.08 END) Billed)b
  CROSS APPLY(SELECT CONVERT(int,b.Billed*CASE WHEN p.PropertyCode=N'S-002' THEN 0.14 ELSE (p.PropertyKey%3+1)*0.01 END) Waived)x
  WHERE t.Code<>N'VALET_TRASH' OR p.PropertyKey%2=0;

  /* Each channel was checked every quarter. The partner sites of E-002 and C-001 show the base rent only. */
  INSERT INTO dw.FactListingCheck(CheckCode,PropertyKey,ChannelCode,CheckedDate,AdvertisedRent,MandatoryShown)
  SELECT N'LC-'+p.PropertyCode+N'-'+c.Code+N'-'+CONVERT(nvarchar(8),d.Checked,112),p.PropertyKey,c.Code,d.Checked,
         CONVERT(decimal(19,4),720+CONVERT(int,p.PropertyKey%7)*45),
         CASE WHEN c.Code=N'PARTNER_SITE' AND p.PropertyCode IN(N'E-002',N'C-001') THEN 0 WHEN c.Code=N'SOCIAL' AND p.PropertyKey%5=0 THEN f.Mandatory-1 ELSE f.Mandatory END
  FROM dw.DimProperty p CROSS JOIN(VALUES(N'WEBSITE'),(N'PARTNER_SITE'),(N'SOCIAL'),(N'PRINT'))c(Code)
  CROSS JOIN(VALUES(CONVERT(date,'20260115')),(CONVERT(date,'20260415')),(CONVERT(date,'20260715')),(CONVERT(date,'20261015')),(CONVERT(date,'20270115')),(CONVERT(date,'20270415')),(CONVERT(date,'20270715')))d(Checked)
  CROSS APPLY(SELECT COUNT(*) Mandatory FROM dw.FactFee x WHERE x.PropertyKey=p.PropertyKey AND x.IsMandatory=1)f;

  INSERT INTO dw.FactDisclosureRule(RegionKey,RequirementCode,EffectiveDate)
  SELECT r.RegionKey,CASE WHEN r.RegionCode IN(N'EAST',N'WEST') THEN N'TOTAL_PRICE' ELSE N'ITEMISED' END,CASE WHEN r.RegionCode=N'WEST' THEN CONVERT(date,'20270101') ELSE CONVERT(date,'20260101') END
  FROM dw.DimRegion r;
 END
 COMMIT TRANSACTION;
 PRINT N'fees and price disclosure (industry expansion V4a, E17) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
