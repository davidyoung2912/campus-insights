/*
Campus Insights - procurement and utilities seed (expansion plan R4) (db/seed/05-supply-utilities.sql)
Run after db/01-schema.sql and the earlier seeds. All records are fictional. Adds the batch permissions, so run it before 06 to 08.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactVendorContract)
 BEGIN
  /* Permissions for the whole batch (employee domain). */
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'SUPPLY.WORK',N'Work procurement and utilities',N'Raise purchase requests, start renewals and open utility investigations for permitted properties.'),
   (N'SUPPLY.APPROVE',N'Approve purchases',N'Approve or reject a purchase request raised by someone else.'),
   (N'MARKET.WORK',N'Work market and marketing',N'Record surveys, watch items, campaign changes and service recovery plans.'),
   (N'MARKET.APPROVE',N'Approve campaign budgets',N'Approve or reject a campaign budget move asked for by someone else.'),
   (N'PLAN.WORK',N'Work budgets, capital and close',N'Submit budgets and capital requests, complete close tasks and write variance commentary.'),
   (N'PLAN.REVIEW',N'Review budgets',N'Review a budget submitted by someone else before approval.'),
   (N'PLAN.APPROVE',N'Approve budgets and capital',N'Approve or reject budgets, capital requests and change orders raised by someone else.'),
   (N'WORKFORCE.WORK',N'Plan staffing',N'Open requisitions, ask for overtime and record staffing plans by role.'),
   (N'WORKFORCE.APPROVE',N'Approve staffing',N'Approve or reject a requisition or overtime request raised by someone else.'),
   (N'RISK.READ',N'Read risk and insurance',N'View coded incidents, inspections, insurance and the risk register for permitted properties.'),
   (N'RISK.WORK',N'Work risk actions',N'Record corrective actions, policy renewals and risk reviews.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode IN(N'SUPPLY.WORK',N'SUPPLY.APPROVE',N'MARKET.WORK',N'MARKET.APPROVE',N'PLAN.WORK',N'PLAN.REVIEW',N'PLAN.APPROVE',N'WORKFORCE.WORK',N'WORKFORCE.APPROVE',N'RISK.READ',N'RISK.WORK');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'PROCUREMENT',N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'FACILITIES') AND p.PermissionCode=N'SUPPLY.WORK')
     OR (r.RoleCode IN(N'PROCUREMENT',N'REGIONAL_MANAGER',N'FINANCE',N'COO') AND p.PermissionCode=N'SUPPLY.APPROVE')
     OR (r.RoleCode IN(N'MARKETING',N'LEASING_MANAGER',N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'ASSET_MANAGER') AND p.PermissionCode=N'MARKET.WORK')
     OR (r.RoleCode IN(N'LEASING_MANAGER',N'REGIONAL_MANAGER',N'EXECUTIVE') AND p.PermissionCode=N'MARKET.APPROVE')
     OR (r.RoleCode IN(N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'FINANCE',N'ASSET_MANAGER',N'DEVELOPMENT') AND p.PermissionCode=N'PLAN.WORK')
     OR (r.RoleCode IN(N'REGIONAL_MANAGER',N'ASSET_MANAGER') AND p.PermissionCode=N'PLAN.REVIEW')
     OR (r.RoleCode IN(N'FINANCE',N'EXECUTIVE',N'ASSET_MANAGER') AND p.PermissionCode=N'PLAN.APPROVE')
     OR (r.RoleCode IN(N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'FACILITIES',N'COO') AND p.PermissionCode=N'WORKFORCE.WORK')
     OR (r.RoleCode IN(N'REGIONAL_MANAGER',N'COO',N'FINANCE') AND p.PermissionCode=N'WORKFORCE.APPROVE')
     OR (r.RoleCode IN(N'LEGAL_RISK',N'COO',N'REGIONAL_MANAGER',N'PROPERTY_MANAGER',N'EXECUTIVE') AND p.PermissionCode=N'RISK.READ')
     OR (r.RoleCode IN(N'LEGAL_RISK',N'COO',N'REGIONAL_MANAGER',N'PROPERTY_MANAGER') AND p.PermissionCode=N'RISK.WORK');
  /* The risk persona holds no property grant; coded risk records are read by property, so give it the organisation. */
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,OrganizationKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT u.AppUserKey,N'ORGANIZATION',o.OrganizationKey,N'ALLOW','2026-01-01',N'demo.seed' FROM app.AppUser u CROSS JOIN dw.DimOrganization o
  WHERE u.ExternalSubject=N'demo.legal' AND o.OrganizationCode=N'CI-MGMT';

  /* VENDORS: thirty-five more fictional suppliers, so rankings do not run out. */
  ;WITH N AS(SELECT TOP(35) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_objects)
  INSERT INTO dw.DimVendor(VendorCode,VendorName,VendorCategoryCode)
  SELECT N'VEN-'+RIGHT(N'000'+CONVERT(nvarchar(3),N.n+5),3),
         CHOOSE(1+(N.n-1)%7,N'Larkspur',N'Granite',N'Northwind',N'Silverline',N'Orchard',N'Beacon',N'Tidewater')+N' '+CHOOSE(1+(N.n-1)/7,N'Services',N'Partners',N'Works',N'Supply',N'Group'),
         CHOOSE(1+(N.n-1)%6,N'MAINTENANCE',N'HVAC',N'LANDSCAPING',N'HOUSEKEEPING',N'SECURITY',N'WASTE')
  FROM N;

  CREATE TABLE #Cat(Seq INT PRIMARY KEY,CategoryCode NVARCHAR(40) NOT NULL,PerBed DECIMAL(9,2) NOT NULL);
  INSERT INTO #Cat VALUES(1,N'MAINTENANCE',180),(2,N'HVAC',110),(3,N'LANDSCAPING',45),(4,N'HOUSEKEEPING',150),(5,N'SECURITY',95),(6,N'WASTE',55);

  INSERT INTO dw.FactVendorContract(ContractCode,VendorKey,PropertyKey,CategoryCode,AnnualValue,StartDate,EndDate,NoticeDays,InsuranceExpiryDate)
  SELECT N'CON-'+p.PropertyCode+N'-'+CONVERT(nvarchar(2),c.Seq),v.VendorKey,p.PropertyKey,c.CategoryCode,
         CONVERT(decimal(19,4),ROUND(c.PerBed*p.TotalBedCapacity*(0.9+((p.PropertyKey+c.Seq)%5)*0.05),-2)),
         DATEADD(YEAR,-2,e.EndDate),e.EndDate,CASE WHEN c.Seq%2=0 THEN 60 ELSE 90 END,
         DATEADD(DAY,CASE WHEN (p.PropertyKey*3+c.Seq)%17=0 THEN -20 ELSE 40+((p.PropertyKey*11+c.Seq*37)%300) END,CONVERT(date,'20261201'))
  FROM dw.DimProperty p CROSS JOIN #Cat c
  CROSS APPLY(SELECT DATEADD(DAY,20+((p.PropertyKey*53+c.Seq*101)%700),CONVERT(date,'20261201')) EndDate)e
  CROSS APPLY(SELECT TOP(1) x.VendorKey FROM dw.DimVendor x WHERE x.VendorCategoryCode=c.CategoryCode ORDER BY (x.VendorKey*7+p.PropertyKey*3)%11,x.VendorKey)v;

  INSERT INTO dw.FactCategoryBudget(PropertyKey,CategoryCode,FiscalYear,BudgetAmount)
  SELECT k.PropertyKey,k.CategoryCode,2026,CONVERT(decimal(19,4),ROUND(k.AnnualValue*1.03,-2)) FROM dw.FactVendorContract k;

  /* One order a month under each contract. Riverbend's HVAC runs well over its budget. */
  ;WITH M AS(SELECT m.n FROM(VALUES(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11))m(n))
  INSERT INTO dw.FactPurchaseOrder(PurchaseOrderCode,VendorKey,PropertyKey,CategoryCode,OrderDate,Amount)
  SELECT N'PO-'+k.ContractCode+N'-'+RIGHT(N'0'+CONVERT(nvarchar(2),M.n),2),k.VendorKey,k.PropertyKey,k.CategoryCode,DATEFROMPARTS(2026,M.n,3),
         CONVERT(decimal(19,4),ROUND(k.AnnualValue/12*(0.92+((k.VendorContractKey+M.n)%9)*0.02)
           *CASE WHEN p.PropertyCode=N'C-003' AND k.CategoryCode=N'HVAC' THEN 1.38 ELSE 1 END,2))
  FROM dw.FactVendorContract k JOIN dw.DimProperty p ON p.PropertyKey=k.PropertyKey CROSS JOIN M;

  /* Invoices follow their orders. November's are partly unreceived (committed), and one vendor reference is billed twice. */
  INSERT INTO dw.FactVendorInvoice(InvoiceCode,PurchaseOrderKey,VendorKey,PropertyKey,VendorReference,InvoiceDate,ReceivedDate,PaidDate,Amount)
  SELECT N'INV-'+SUBSTRING(o.PurchaseOrderCode,4,36),o.PurchaseOrderKey,o.VendorKey,o.PropertyKey,N'R'+CONVERT(nvarchar(20),o.PurchaseOrderKey+10000),
         DATEADD(DAY,12,o.OrderDate),DATEADD(DAY,15,o.OrderDate),
         CASE WHEN DATEADD(DAY,30+o.PurchaseOrderKey%25,o.OrderDate)<='20261130' THEN DATEADD(DAY,30+o.PurchaseOrderKey%25,o.OrderDate) END,o.Amount
  FROM dw.FactPurchaseOrder o WHERE NOT (o.OrderDate>='20261101' AND o.PurchaseOrderKey%3<>0);
  INSERT INTO dw.FactVendorInvoice(InvoiceCode,PurchaseOrderKey,VendorKey,PropertyKey,VendorReference,InvoiceDate,ReceivedDate,PaidDate,Amount)
  SELECT TOP(6) i.InvoiceCode+N'-X',NULL,i.VendorKey,i.PropertyKey,i.VendorReference,i.InvoiceDate,DATEADD(DAY,9,i.ReceivedDate),NULL,i.Amount
  FROM dw.FactVendorInvoice i WHERE i.InvoiceDate>='20261001' ORDER BY (i.VendorInvoiceKey*7919)%1009;

  INSERT INTO app.ReviewRecord(ReviewCode,KindCode,PropertyKey,Title,Amount,ChoiceCode,StatusCode,RequestedByUserKey,RequestedDate)
  SELECT N'contracts',N'PURCHASE_REQUEST',p.PropertyKey,v.Title,v.Amount,v.CategoryCode,N'PENDING',u.AppUserKey,'20261125'
  FROM(VALUES(N'E-001',N'Replace lobby access readers',18400,N'SECURITY',N'demo.pm.e001'),(N'C-003',N'Emergency chiller compressor',41200,N'HVAC',N'demo.facilities'))v(PropertyCode,Title,Amount,CategoryCode,Subject)
  JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode JOIN app.AppUser u ON u.ExternalSubject=v.Subject;

  /* UTILITIES: two years of monthly readings by building. Consumption follows the weather. S-003 building 1 jumps from June 2026 (SCN-006). */
  ;WITH M AS(SELECT TOP(24) DATEADD(MONTH,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20241201')) MonthStart FROM sys.all_objects)
  INSERT INTO dw.FactUtilityReading(PropertyKey,BuildingKey,UtilityCode,MonthStartDate,Consumption,Cost,DegreeDays,IsEstimated)
  SELECT b.PropertyKey,b.BuildingKey,u.UtilityCode,M.MonthStart,q.Qty,CONVERT(decimal(19,4),ROUND(q.Qty*u.Rate*CASE WHEN M.MonthStart<'20260101' THEN 0.94 ELSE 1 END,2)),d.DegreeDays,
         CASE WHEN (b.BuildingKey*5+MONTH(M.MonthStart)+u.Seq)%29=0 THEN 1 ELSE 0 END
  FROM dw.DimBuilding b JOIN dw.DimProperty p ON p.PropertyKey=b.PropertyKey
  CROSS APPLY(SELECT p.TotalBedCapacity*1.0/(SELECT COUNT(*) FROM dw.DimBuilding x WHERE x.PropertyKey=p.PropertyKey) Beds)s
  CROSS JOIN(VALUES(1,N'ELECTRIC',210.0,0.14),(2,N'WATER',2.6,6.20),(3,N'GAS',9.0,1.15))u(Seq,UtilityCode,PerBed,Rate)
  CROSS JOIN M
  CROSS APPLY(SELECT CHOOSE(MONTH(M.MonthStart),780,690,520,300,180,260,380,360,220,260,480,700) DegreeDays)d
  CROSS APPLY(SELECT CONVERT(decimal(19,4),ROUND(s.Beds*u.PerBed*(0.7+d.DegreeDays/1500.0)*(0.97+((b.BuildingKey+MONTH(M.MonthStart)*3+YEAR(M.MonthStart))%7)*0.01)
     *CASE WHEN p.PropertyCode=N'S-003' AND b.BuildingCode=N'S-003-B1' AND u.UtilityCode<>N'GAS' AND M.MonthStart>='20260601' THEN 1.34 ELSE 1 END,2)) Qty)q;

  /* TARIFFS: one rate to the end of 2025 and a higher one from January 2026, matching the costs above. */
  INSERT INTO dw.FactUtilityTariff(PropertyKey,UtilityCode,EffectiveFromDate,UnitRate)
  SELECT p.PropertyKey,u.UtilityCode,t.FromDate,CONVERT(decimal(9,4),ROUND(u.Rate*t.Factor,4))
  FROM dw.DimProperty p CROSS JOIN(VALUES(N'ELECTRIC',0.14),(N'WATER',6.20),(N'GAS',1.15))u(UtilityCode,Rate)
  CROSS JOIN(VALUES(CONVERT(date,'20241201'),0.94),(CONVERT(date,'20260101'),1.00))t(FromDate,Factor);

  /* RESIDENT OVERAGE: use above a building's monthly cap (ten percent over a typical bed) in the last six months. */
  INSERT INTO dw.FactUtilityOverage(OverageCode,PropertyKey,BuildingKey,UtilityCode,MonthStartDate,CapQuantity,ActualQuantity,OverageAmount,AccountCount)
  SELECT N'OVG-'+b.BuildingCode+N'-'+r.UtilityCode+N'-'+CONVERT(nvarchar(6),r.MonthStartDate,112),r.PropertyKey,r.BuildingKey,r.UtilityCode,r.MonthStartDate,c.Cap,r.Consumption,
         CONVERT(decimal(19,4),ROUND((r.Consumption-c.Cap)*c.Rate,2)),CONVERT(int,s.Beds*0.6)
  FROM dw.FactUtilityReading r JOIN dw.DimBuilding b ON b.BuildingKey=r.BuildingKey JOIN dw.DimProperty p ON p.PropertyKey=r.PropertyKey
  JOIN(VALUES(N'ELECTRIC',210.0,0.14),(N'WATER',2.6,6.20))u(UtilityCode,PerBed,Rate) ON u.UtilityCode=r.UtilityCode
  CROSS APPLY(SELECT p.TotalBedCapacity*1.0/(SELECT COUNT(*) FROM dw.DimBuilding x WHERE x.PropertyKey=p.PropertyKey) Beds)s
  CROSS APPLY(SELECT CONVERT(decimal(19,4),ROUND(s.Beds*u.PerBed*1.10,2)) Cap,u.Rate Rate)c
  WHERE r.MonthStartDate>='20260601' AND r.MonthStartDate<'20261201' AND r.Consumption>c.Cap;
  DROP TABLE #Cat;
  PRINT 'Campus Insights procurement and utilities seed (expansion plan R4) done.';
 END
 ELSE PRINT 'Campus Insights procurement and utilities seed (expansion plan R4) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 05-supply-utilities.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
