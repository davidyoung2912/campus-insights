/*
Campus Insights - stores, turn materials and warranties (industry expansion V4k, E31) (db/seed/104-v4-supplychain.sql)
Run after db/01-schema.sql and the earlier seeds. Stock by property, two years of supplier orders, turn kit needs by week, warranty cover and recalls, tools and vehicles with outages and work waiting on parts. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactStockItem)
 BEGIN
  DECLARE @Part TABLE(n INT,Code NVARCHAR(10),Name NVARCHAR(60),GroupCode NVARCHAR(10),Cost DECIMAL(19,4),Use1 DECIMAL(9,2),Supplier NVARCHAR(60));
  INSERT INTO @Part VALUES
   (1,N'PT-WHITE',N'Wall paint, 5 gallon',N'PAINT',118,3,N'Harbor Coatings (fictional)'),(2,N'PT-TRIM',N'Trim paint, gallon',N'PAINT',34,2,N'Harbor Coatings (fictional)'),
   (3,N'FL-PLANK',N'Vinyl plank, box',N'FLOORING',52,6,N'Gridline Floors (fictional)'),(4,N'FL-CARPET',N'Carpet tile, box',N'FLOORING',96,2,N'Gridline Floors (fictional)'),
   (5,N'PL-CART',N'Tap cartridge',N'PLUMBING',14,4,N'Keel Supply (fictional)'),(6,N'PL-FILL',N'Toilet fill valve',N'PLUMBING',11,3,N'Keel Supply (fictional)'),
   (7,N'EL-SWITCH',N'Switch and outlet set',N'ELECTRICAL',6,5,N'Keel Supply (fictional)'),(8,N'HV-FILTER',N'Air filter',N'HVAC',9,12,N'Northwind Parts (fictional)'),
   (9,N'HV-MOTOR',N'Fan motor',N'HVAC',164,0.5,N'Northwind Parts (fictional)'),(10,N'HW-LOCK',N'Door lock set',N'HARDWARE',48,2,N'Keel Supply (fictional)');

  /* E-003 and C-003 run short of paint and flooring; some counts do not match the record. */
  INSERT INTO dw.FactStockItem(ItemCode,PropertyKey,PartCode,PartName,GroupCode,OnHand,ReorderLevel,UnitCost,WeeklyUse,CountedQuantity,CountedDate)
  SELECT N'ST-'+p.PropertyCode+N'-'+t.Code,p.PropertyKey,t.Code,t.Name,t.GroupCode,x.OnHand,CONVERT(int,t.Use1*4)+1,t.Cost,t.Use1,
         x.OnHand-CASE WHEN (p.PropertyKey*7+t.n*3)%11=0 THEN CASE WHEN x.OnHand>4 THEN 4 ELSE x.OnHand END WHEN (p.PropertyKey+t.n)%13=0 THEN -2 ELSE 0 END,CONVERT(date,'20261102')
  FROM dw.DimProperty p CROSS JOIN @Part AS t
  CROSS APPLY(SELECT CASE WHEN p.PropertyCode IN(N'C-003',N'E-003') AND t.GroupCode IN(N'PAINT',N'FLOORING') THEN 1 ELSE CONVERT(int,t.Use1*(3+(p.PropertyKey+t.n)%7))+1 END OnHand)x;

  /* An order a month for each property and part. Gridline is late from mid 2026, and the fan motor price jumps in October 2026. */
  ;WITH M AS(SELECT TOP(21) DATEADD(MONTH,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20250401')) MonthStart FROM sys.all_columns),
  O AS(SELECT p.PropertyKey,p.PropertyCode,t.n,t.Code,t.GroupCode,t.Supplier,t.Cost,t.Use1,DATEADD(DAY,CONVERT(int,(p.PropertyKey*5+t.n*3)%24),M.MonthStart) Ordered,(p.PropertyKey*31+t.n*17+MONTH(M.MonthStart)) h
       FROM dw.DimProperty p CROSS JOIN @Part AS t CROSS JOIN M AS M WHERE (p.PropertyKey+t.n+MONTH(M.MonthStart))%2=0),
  P AS(SELECT O.PropertyKey,O.PropertyCode,O.Code,O.GroupCode,O.Supplier,O.Ordered,DATEADD(DAY,7,O.Ordered) Promised,CONVERT(int,O.Use1*5)+2 Quantity,
         CONVERT(decimal(19,4),O.Cost*(CASE WHEN O.Code=N'HV-MOTOR' AND O.Ordered>=CONVERT(date,'20261001') THEN 1.35 ELSE 1+(O.h%5)*0.01 END)) Price,
         DATEADD(DAY,CASE WHEN O.Supplier=N'Gridline Floors (fictional)' AND O.Ordered>=CONVERT(date,'20260601') THEN 12+O.h%14 ELSE 4+O.h%5 END,O.Ordered) Delivered,O.h FROM O AS O)
  INSERT INTO dw.FactSupplierOrder(OrderCode,PropertyKey,SupplierName,PartCode,GroupCode,OrderedDate,PromisedDate,DeliveredDate,OrderedQuantity,ReceivedQuantity,UnitPrice)
  SELECT N'PO-'+P.PropertyCode+N'-'+P.Code+N'-'+CONVERT(nvarchar(8),P.Ordered,112),P.PropertyKey,P.Supplier,P.Code,P.GroupCode,P.Ordered,P.Promised,P.Delivered,P.Quantity,CASE WHEN P.h%19=0 THEN P.Quantity-2 ELSE P.Quantity END,P.Price
  FROM P AS P;

  /* Turn kits for the August 2027 window: paint and flooring kits held fall short where stock is short. */
  INSERT INTO dw.FactTurnKit(PropertyKey,WeekStartDate,KitCode,NeededCount,HeldCount)
  SELECT p.PropertyKey,w.WeekStart,k.Code,x.Needed,CASE WHEN p.PropertyCode IN(N'C-003',N'E-003') AND k.Code IN(N'PAINT',N'FLOORING') THEN x.Needed/3 WHEN (p.PropertyKey+w.n)%9=0 THEN x.Needed-2 ELSE x.Needed+3 END
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,CONVERT(date,'20270726')),(2,CONVERT(date,'20270802')),(3,CONVERT(date,'20270809')),(4,CONVERT(date,'20270816')))w(n,WeekStart)
  CROSS JOIN(VALUES(N'PAINT',10),(N'FLOORING',20),(N'PLUMBING',30),(N'HARDWARE',40))k(Code,Divisor)
  CROSS APPLY(SELECT CONVERT(int,p.TotalBedCapacity*w.n/k.Divisor/4)+4 Needed)x;

  ;WITH N AS(SELECT TOP(6) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns)
  INSERT INTO dw.FactWarrantyCover(CoverCode,PropertyKey,ItemName,EndDate,RecallDate,RepairPaid,ClaimedAmount)
  SELECT N'WC-'+p.PropertyCode+N'-'+CONVERT(nvarchar(4),N.n),p.PropertyKey,CHOOSE(N.n,N'Water heater',N'Rooftop unit',N'Dryer bank',N'Elevator drive',N'Range set',N'Access controller'),
         DATEADD(MONTH,CONVERT(int,(p.PropertyKey*5+N.n*7)%36),CONVERT(date,'20260101')),CASE WHEN N.n=5 AND p.PropertyKey%4=0 THEN CONVERT(date,'20261020') END,
         CASE WHEN (p.PropertyKey+N.n)%3=0 THEN 350+N.n*190 ELSE 0 END,CASE WHEN (p.PropertyKey+N.n)%6=0 THEN 350+N.n*190 ELSE 0 END
  FROM dw.DimProperty p CROSS JOIN N AS N;

  INSERT INTO dw.FactToolAsset(AssetCode,PropertyKey,AssetName,ServiceDueDate)
  SELECT N'TA-'+p.PropertyCode+N'-'+v.Code,p.PropertyKey,v.Name,DATEADD(DAY,CONVERT(int,(p.PropertyKey*23+v.n*41)%200)-40,CONVERT(date,'20261201'))
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,N'CART',N'Maintenance cart'),(2,N'VAN',N'Service van'),(3,N'LIFT',N'Ladder lift'))v(n,Code,Name);
  INSERT INTO dw.FactToolOutage(ToolAssetKey,FromDate,ToDate)
  SELECT a.ToolAssetKey,x.FromDate,CASE WHEN x.FromDate>=CONVERT(date,'20261120') AND a.ToolAssetKey%4=0 THEN NULL ELSE DATEADD(DAY,2+CONVERT(int,a.ToolAssetKey%6),x.FromDate) END
  FROM dw.FactToolAsset a CROSS APPLY(VALUES(DATEADD(DAY,CONVERT(int,(a.ToolAssetKey*29)%200),CONVERT(date,'20260501'))),(DATEADD(DAY,CONVERT(int,(a.ToolAssetKey*7)%25),CONVERT(date,'20261105'))))x(FromDate);

  ;WITH N AS(SELECT TOP(20) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_columns),
  W AS(SELECT p.PropertyKey,p.PropertyCode,N.n,(p.PropertyKey*43+N.n*13) h,DATEADD(DAY,CONVERT(int,(p.PropertyKey*19+N.n*37)%200),CONVERT(date,'20260525')) Since FROM dw.DimProperty p CROSS JOIN N AS N
       WHERE N.n<=CASE WHEN p.PropertyCode IN(N'C-003',N'E-003') THEN 20 ELSE 6 END)
  INSERT INTO dw.FactWaitingWork(WaitCode,PropertyKey,CauseCode,PartCode,IsUrgent,SinceDate,ResolvedDate)
  SELECT N'WW-'+W.PropertyCode+N'-'+CONVERT(nvarchar(4),W.n),W.PropertyKey,CASE WHEN W.PropertyCode IN(N'C-003',N'E-003') AND W.h%3<>0 THEN N'LATE_DELIVERY' ELSE CHOOSE(1+CONVERT(int,W.h%4),N'NOT_STOCKED',N'RUN_OUT',N'LATE_DELIVERY',N'WRONG_PART') END,
         CASE WHEN W.PropertyCode IN(N'C-003',N'E-003') THEN CASE WHEN W.h%2=0 THEN N'PT-WHITE' ELSE N'FL-PLANK' END ELSE N'PL-CART' END,CASE WHEN W.h%5=0 THEN 1 ELSE 0 END,W.Since,
         CASE WHEN W.Since>=CONVERT(date,'20261110') THEN NULL ELSE DATEADD(DAY,3+CONVERT(int,W.h%15),W.Since) END
  FROM W AS W;
 END
 COMMIT TRANSACTION;
 PRINT N'stores, turn materials and warranties (industry expansion V4k, E31) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
