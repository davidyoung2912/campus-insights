/*
Campus Insights - acquisitions and disposals (industry expansion V3c, E11) (db/seed/84-v3-deals.sql)
Run after db/01-schema.sql and the earlier seeds. The deal pipeline with stages and diligence, comparable sales and the deal permissions. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'DEALS.READ')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'DEALS.READ',N'Read deals',N'View the acquisition and disposal pipeline, underwriting and diligence.'),
   (N'DEALS.WORK',N'Work deals',N'Add a deal, record a stage, assign diligence and submit to the committee.'),
   (N'DEALS.APPROVE',N'Decide deals',N'Approve or reject a deal submitted by someone else.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode IN(N'DEALS.READ',N'DEALS.WORK',N'DEALS.APPROVE');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'EXECUTIVE',N'COO',N'FINANCE',N'ASSET_MANAGER',N'DEVELOPMENT') AND p.PermissionCode=N'DEALS.READ')
     OR (r.RoleCode IN(N'ASSET_MANAGER',N'DEVELOPMENT') AND p.PermissionCode=N'DEALS.WORK')
     OR (r.RoleCode=N'EXECUTIVE' AND p.PermissionCode=N'DEALS.APPROVE');
 END
 IF NOT EXISTS(SELECT 1 FROM dw.FactDeal)
 BEGIN
  /* Five targets near campuses already held and one disposal. Cedar Gate is at the committee with a diligence item late; the Eastbridge pair would crowd one campus. */
  INSERT INTO dw.FactDeal(DealCode,DealName,DirectionCode,CampusKey,AnchorPropertyKey,Beds,Price,CapRate,DecisionDate,PlanX,PlanY)
  SELECT D.Code,D.Name,D.Direction,p.PrimaryCampusKey,p.PropertyKey,D.Beds,D.Price,D.Cap,D.Decide,D.X,D.Y FROM(VALUES
    (N'DL-001',N'Cedar Gate Commons',N'ACQUISITION',N'E-001',412,46500000,0.0585,CONVERT(date,'20270121'),22,30),
    (N'DL-002',N'Ferry Street Lofts',N'ACQUISITION',N'E-001',318,33800000,0.0610,CONVERT(date,'20270315'),61,24),
    (N'DL-003',N'Quarry Ridge',N'ACQUISITION',N'W-001',524,49800000,0.0655,NULL,40,66),
    (N'DL-004',N'Lantern Court',N'ACQUISITION',N'S-003',286,31200000,0.0625,NULL,72,58),
    (N'DL-005',N'Orchard Line',N'ACQUISITION',N'C-004',366,35900000,0.0640,NULL,30,48),
    (N'DL-006',N'Sale of Oak Terrace',N'DISPOSAL',N'W-001',610,61000000,0.0630,CONVERT(date,'20270430'),50,50))AS D(Code,Name,Direction,Anchor,Beds,Price,Cap,Decide,X,Y) JOIN dw.DimProperty p ON p.PropertyCode=D.Anchor;

  INSERT INTO dw.FactDealStage(DealKey,StageCode,EnteredDate)
  SELECT d.DealKey,v.Stage,v.Entered FROM dw.FactDeal d JOIN(VALUES
    (N'DL-001',N'SCREENING',CONVERT(date,'20260708')),(N'DL-001',N'UNDERWRITING','20260820'),(N'DL-001',N'DILIGENCE','20261012'),(N'DL-001',N'COMMITTEE','20261209'),
    (N'DL-002',N'SCREENING','20260901'),(N'DL-002',N'UNDERWRITING','20261005'),(N'DL-002',N'DILIGENCE','20261118'),
    (N'DL-003',N'SCREENING','20261002'),(N'DL-003',N'UNDERWRITING','20261130'),
    (N'DL-004',N'SCREENING','20261116'),
    (N'DL-005',N'SCREENING','20260615'),(N'DL-005',N'UNDERWRITING','20260730'),(N'DL-005',N'DROPPED','20260925'),
    (N'DL-006',N'SCREENING','20260910'),(N'DL-006',N'UNDERWRITING','20261103'))v(Code,Stage,Entered) ON v.Code=d.DealCode;

  INSERT INTO dw.FactDealDiligence(DealKey,ItemCode,Title,OpenedDate,DueDate,CompletedDate)
  SELECT d.DealKey,v.Item,v.Title,v.Opened,v.Due,v.Done FROM dw.FactDeal d JOIN(VALUES
    (N'DL-001',N'ROOF',N'Roof and envelope survey',CONVERT(date,'20261015'),CONVERT(date,'20261115'),CONVERT(date,'20261110')),
    (N'DL-001',N'TITLE',N'Title and ground lease',CONVERT(date,'20261015'),CONVERT(date,'20261201'),CONVERT(date,'20261128')),
    (N'DL-001',N'ENVIRON',N'Environmental report',CONVERT(date,'20261015'),CONVERT(date,'20261210'),NULL),
    (N'DL-001',N'ZONING',N'Occupancy and zoning letter',CONVERT(date,'20261101'),CONVERT(date,'20270108'),NULL),
    (N'DL-002',N'ROOF',N'Roof and envelope survey',CONVERT(date,'20261120'),CONVERT(date,'20261230'),NULL),
    (N'DL-002',N'LEASES',N'Lease file sample',CONVERT(date,'20261120'),CONVERT(date,'20270115'),NULL),
    (N'DL-006',N'DATAROOM',N'Data room for buyers',CONVERT(date,'20261110'),CONVERT(date,'20270131'),NULL))v(Code,Item,Title,Opened,Due,Done) ON v.Code=d.DealCode;

  /* Comparable sales near each campus held. */
  INSERT INTO dw.FactComparableSale(SaleCode,CampusKey,SaleDate,Beds,Price,CapRate)
  SELECT N'CS-'+c.CampusCode+N'-'+CONVERT(nvarchar(4),n.N),c.CampusKey,DATEADD(MONTH,-n.N*4,CONVERT(date,'20261101')),220+CONVERT(int,(c.CampusKey*97+n.N*131)%400),
         CONVERT(decimal(19,4),(220+(c.CampusKey*97+n.N*131)%400)*(88000+((c.CampusKey*7+n.N*11)%40)*1000)),CONVERT(decimal(9,6),0.0560+((c.CampusKey*3+n.N*5)%12)*0.001)
  FROM dw.DimCampus c CROSS JOIN(VALUES(1),(2))n(N);
 END
 COMMIT TRANSACTION;
 PRINT N'acquisitions and disposals (industry expansion V3c, E11) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
