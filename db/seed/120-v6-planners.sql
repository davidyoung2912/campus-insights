/*
Campus Insights - demonstration vendor quotes for the vendor award planner (industry expansion V6c) (db/seed/120-v6-planners.sql)
Run after db/01-schema.sql and the other seeds. Up to three quotes for each of the newest open work orders at every property.
Re-running changes nothing that is already there. Everything is fictional.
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
 IF NOT EXISTS(SELECT 1 FROM app.VendorQuote)
 BEGIN
  DECLARE @orders TABLE(WorkOrderKey BIGINT PRIMARY KEY, Estimate DECIMAL(19,4) NOT NULL, OrderNo INT NOT NULL);
  INSERT INTO @orders(WorkOrderKey,Estimate,OrderNo)
  SELECT x.WorkOrderKey, COALESCE(NULLIF(x.EstimatedCost,0),350), ROW_NUMBER() OVER(ORDER BY x.WorkOrderKey)
  FROM (SELECT w.WorkOrderKey, w.EstimatedCost, ROW_NUMBER() OVER(PARTITION BY w.PropertyKey ORDER BY w.OpenedDateKey DESC, w.WorkOrderKey DESC) AS rn
        FROM dw.FactWorkOrder w WHERE w.StatusCode IN(N'OPEN',N'IN_PROGRESS',N'ON_HOLD') AND w.OpenedDateKey<=20261222) x WHERE x.rn<=8;
  DECLARE @vendors TABLE(VendorNo INT PRIMARY KEY, VendorKey BIGINT NOT NULL);
  INSERT INTO @vendors(VendorNo,VendorKey) SELECT ROW_NUMBER() OVER(ORDER BY v.VendorKey), v.VendorKey FROM dw.DimVendor v WHERE v.IsActive=1;
  DECLARE @n INT=(SELECT COUNT(*) FROM @vendors);
  IF @n>=3
   INSERT INTO app.VendorQuote(WorkOrderKey,VendorKey,Amount,QuotedDate,ValidUntilDate,LeadDays)
   SELECT o.WorkOrderKey, v.VendorKey,
          CAST(o.Estimate*(CASE s.Slot WHEN 0 THEN 1.00 WHEN 1 THEN 0.94 ELSE 1.12 END + (o.OrderNo%7)*0.01) AS DECIMAL(19,4)),
          '2026-12-15', CASE WHEN s.Slot=1 AND o.OrderNo%9=0 THEN '2026-12-18' ELSE '2027-01-31' END, 2+((o.OrderNo+s.Slot*3)%12)
   FROM @orders o CROSS JOIN (VALUES(0),(1),(2)) s(Slot) JOIN @vendors v ON v.VendorNo=((o.OrderNo+s.Slot*2)%@n)+1
   WHERE NOT EXISTS(SELECT 1 FROM app.VendorQuote q WHERE q.WorkOrderKey=o.WorkOrderKey AND q.VendorKey=v.VendorKey);
 END
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
