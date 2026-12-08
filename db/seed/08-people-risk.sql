/*
Campus Insights - people, risk and insurance seed (expansion plan R7) (db/seed/08-people-risk.sql)
Run after db/01-schema.sql and the earlier seeds. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactStaffPosition)
 BEGIN
  /* STAFFING by role only: no person and no individual pay. Riverbend carries vacancies and overtime. */
  INSERT INTO dw.FactStaffPosition(PropertyKey,RoleCode,BudgetedFte,FilledFte)
  SELECT p.PropertyKey,r.RoleCode,f.Budgeted,
         f.Budgeted-CASE WHEN p.PropertyCode=N'C-003' AND r.RoleCode=N'MAINTENANCE_TECH' THEN 2 WHEN (p.PropertyKey*5+r.Seq)%7=0 THEN 1 ELSE 0 END
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,N'MANAGEMENT',400),(2,N'LEASING_AGENT',220),(3,N'MAINTENANCE_TECH',170),(4,N'HOUSEKEEPING',200),(5,N'RESIDENT_LIFE',300))r(Seq,RoleCode,BedsPerFte)
  CROSS APPLY(SELECT CONVERT(decimal(6,2),CASE WHEN p.TotalBedCapacity/r.BedsPerFte<1 THEN 1 ELSE p.TotalBedCapacity/r.BedsPerFte END) Budgeted)f;
  ;WITH W AS(SELECT TOP(12) ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1 n FROM sys.all_objects)
  INSERT INTO dw.FactStaffWeek(PropertyKey,RoleCode,WeekStartDate,ScheduledHours,OvertimeHours,WorkItems)
  SELECT s.PropertyKey,s.RoleCode,DATEADD(WEEK,W.n,CONVERT(date,'20260907')),s.FilledFte*40,
         CONVERT(decimal(9,2),s.FilledFte*(1+(s.PropertyKey+W.n)%3)+CASE WHEN s.FilledFte<s.BudgetedFte THEN 14 ELSE 0 END),
         CONVERT(int,s.BudgetedFte*(9+(s.PropertyKey*3+W.n)%6))
  FROM dw.FactStaffPosition s CROSS JOIN W;

  INSERT INTO app.ReviewRecord(ReviewCode,KindCode,PropertyKey,Title,Amount,ChoiceCode,TargetDate,StatusCode,RequestedByUserKey,RequestedDate)
  SELECT N'people',N'REQUISITION',p.PropertyKey,N'Maintenance technician, backfill',1,N'MAINTENANCE_TECH','20270115',N'PENDING',u.AppUserKey,'20261118'
  FROM dw.DimProperty p JOIN app.AppUser u ON u.ExternalSubject=N'demo.facilities' WHERE p.PropertyCode=N'C-003';

  /* SAFETY: coded incidents and inspections. No names, narratives or documents. */
  ;WITH N AS(SELECT TOP(14) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n FROM sys.all_objects)
  INSERT INTO dw.FactSafetyIncident(IncidentCode,PropertyKey,IncidentDate,CategoryCode,SeverityCode)
  SELECT N'INC-'+p.PropertyCode+N'-'+RIGHT(N'0'+CONVERT(nvarchar(2),N.n),2),p.PropertyKey,DATEADD(DAY,-CONVERT(int,(p.PropertyKey*41+N.n*53)%364),CONVERT(date,'20261130')),
         CHOOSE(1+CONVERT(int,(p.PropertyKey+N.n)%5),N'SLIP_TRIP',N'WATER_LEAK',N'ACCESS',N'FIRE_ALARM',N'PROPERTY_DAMAGE'),
         CASE WHEN (p.PropertyKey*7+N.n)%19=0 THEN N'HIGH' WHEN (p.PropertyKey+N.n)%4=0 THEN N'MEDIUM' ELSE N'LOW' END
  FROM dw.DimProperty p CROSS JOIN N WHERE N.n<=6+p.PropertyKey%5+CASE WHEN p.PropertyCode=N'C-003' THEN 4 ELSE 0 END;
  INSERT INTO dw.FactSafetyInspection(InspectionCode,PropertyKey,InspectionTypeCode,DueDate,CompletedDate,ResultCode)
  SELECT N'INSP-'+p.PropertyCode+N'-'+t.TypeCode+N'-'+CONVERT(nvarchar(6),d.DueDate,112),p.PropertyKey,t.TypeCode,d.DueDate,
         CASE WHEN d.DueDate<='20261130' AND NOT (d.DueDate>='20261001' AND (p.PropertyKey+t.Seq)%7=0) THEN DATEADD(DAY,-2,d.DueDate) END,
         CASE WHEN d.DueDate<='20261130' AND NOT (d.DueDate>='20261001' AND (p.PropertyKey+t.Seq)%7=0) THEN CASE WHEN (p.PropertyKey*3+t.Seq+MONTH(d.DueDate))%13=0 THEN N'FAIL' ELSE N'PASS' END END
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,N'FIRE_SYSTEM'),(2,N'ELEVATOR'),(3,N'LIFE_SAFETY_WALK'))t(Seq,TypeCode)
  CROSS APPLY(VALUES(CONVERT(date,'20260415')),('20260715'),('20261015'),('20270115'))d(DueDate);

  INSERT INTO dw.FactInsurancePolicy(PolicyCode,PropertyKey,CoverCode,AnnualPremium,LimitAmount,ExpiryDate)
  SELECT N'POL-'+p.PropertyCode+N'-'+c.CoverCode,p.PropertyKey,c.CoverCode,CONVERT(decimal(19,4),p.TotalBedCapacity*c.PerBed),c.LimitAmount,
         DATEADD(DAY,30+CONVERT(int,(p.PropertyKey*47+c.Seq*89)%330),CONVERT(date,'20261201'))
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,N'PROPERTY',145,75000000),(2,N'LIABILITY',60,10000000),(3,N'FLOOD',22,5000000))c(Seq,CoverCode,PerBed,LimitAmount);
  INSERT INTO dw.FactInsuranceClaim(ClaimCode,InsurancePolicyKey,ClaimDate,Amount,ClaimStatusCode)
  SELECT N'CLM-'+SUBSTRING(k.PolicyCode,5,36),k.InsurancePolicyKey,DATEADD(DAY,-CONVERT(int,(k.InsurancePolicyKey*67)%700),CONVERT(date,'20261120')),
         CONVERT(decimal(19,4),3500+(k.InsurancePolicyKey*7919)%64000),CASE WHEN k.InsurancePolicyKey%4=0 THEN N'OPEN' ELSE N'CLOSED' END
  FROM dw.FactInsurancePolicy k WHERE k.InsurancePolicyKey%3=0;

  INSERT INTO dw.FactRiskItem(RiskCode,PropertyKey,Title,Likelihood,Impact,OwnerRoleCode,NextReviewDate)
  SELECT N'RSK-'+p.PropertyCode+N'-'+CONVERT(nvarchar(2),r.Seq),p.PropertyKey,r.Title,
         CONVERT(tinyint,CASE WHEN p.PropertyCode=N'C-003' AND r.Seq=1 THEN 5 ELSE 1+(p.PropertyKey+r.Seq*2)%4 END),
         CONVERT(tinyint,CASE WHEN p.PropertyCode=N'C-003' AND r.Seq=1 THEN 4 ELSE 1+(p.PropertyKey*3+r.Seq)%5 END),r.OwnerRole,
         DATEADD(DAY,CONVERT(int,(p.PropertyKey*29+r.Seq*43)%150)-40,CONVERT(date,'20261201'))
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,N'Building system failure in term time',N'FACILITIES'),(2,N'Water damage from ageing plumbing',N'PROPERTY_MANAGER'),(3,N'Unauthorised building access',N'PROPERTY_MANAGER'))r(Seq,Title,OwnerRole);

  /* The new feeds appear in data health beside the others. */
  INSERT INTO ops.DatasetRefresh(DatasetCode,SourceSystemId,PipelineRunKey,LastRefreshAtUtc,NextExpectedAtUtc,DataStatusCode,RowsLoaded,DataVersion)
  SELECT v.DatasetCode,s.SourceSystemId,NULL,'2026-12-01T08:05:00','2026-12-02T08:00:00',N'CURRENT',v.RowsLoaded,N'SYN-1.0'
  FROM(VALUES(N'PROCUREMENT',(SELECT COUNT_BIG(*) FROM dw.FactVendorInvoice)),(N'UTILITY_READINGS',(SELECT COUNT_BIG(*) FROM dw.FactUtilityReading)),
             (N'CAMPAIGN_RESULTS',(SELECT COUNT_BIG(*) FROM dw.FactCampaignMonth)),(N'STAFFING',(SELECT COUNT_BIG(*) FROM dw.FactStaffWeek)),
             (N'SAFETY_RECORDS',(SELECT COUNT_BIG(*) FROM dw.FactSafetyInspection)))v(DatasetCode,RowsLoaded)
  CROSS APPLY(SELECT TOP(1) SourceSystemId FROM ref.SourceSystem ORDER BY SourceSystemId)s
  WHERE NOT EXISTS(SELECT 1 FROM ops.DatasetRefresh x WHERE x.DatasetCode=v.DatasetCode);
  INSERT INTO ops.DatasetGovernance(DatasetCode,BusinessOwnerRoleCode,DataStewardRoleCode,TechnicalCustodianRoleCode,FreshnessClassKey)
  SELECT v.DatasetCode,v.Owner,N'DATA_STEWARD',N'DATA_ENGINEERING',c.FreshnessClassKey
  FROM(VALUES(N'PROCUREMENT',N'PROCUREMENT'),(N'UTILITY_READINGS',N'OPERATIONS'),(N'CAMPAIGN_RESULTS',N'MARKETING'),(N'STAFFING',N'OPERATIONS'),(N'SAFETY_RECORDS',N'LEGAL'))v(DatasetCode,Owner)
  JOIN ops.FreshnessClass c ON c.ClassCode=N'MONTHLY'
  WHERE NOT EXISTS(SELECT 1 FROM ops.DatasetGovernance g WHERE g.DatasetCode=v.DatasetCode);

  /* Rules for the four new kinds. Thresholds are untuned starting values. */
  INSERT INTO ops.ExceptionRule(RuleCode,RuleName,RuleKindCode,ExceptionTypeCode,MetricCode,DatasetCode,SeverityCode,ThresholdValue)
  SELECT v.RuleCode,v.RuleName,v.KindCode,v.TypeCode,NULL,NULL,v.SeverityCode,v.Threshold FROM(VALUES
   (N'RULE-VEN-001',N'A vendor contract without current insurance',N'VENDOR_UNINSURED_ABOVE',N'FINANCIAL_VARIANCE',N'MEDIUM',0),
   (N'RULE-DEBT-001',N'Covenant cover within 0.15 of the lender minimum',N'COVENANT_HEADROOM_BELOW',N'FINANCIAL_VARIANCE',N'HIGH',0.15),
   (N'RULE-SAFE-001',N'A safety inspection past its due date',N'INSPECTIONS_OVERDUE_ABOVE',N'UNIT_TURN',N'HIGH',0),
   (N'RULE-STAFF-001',N'Two or more positions vacant',N'VACANT_POSITIONS_ABOVE',N'UNIT_TURN',N'MEDIUM',1))v(RuleCode,RuleName,KindCode,TypeCode,SeverityCode,Threshold)
  WHERE NOT EXISTS(SELECT 1 FROM ops.ExceptionRule r WHERE r.RuleCode=v.RuleCode);

  /* Rules for the pricing, collections, turn, maintenance and review domains (completion run). */
  INSERT INTO ops.ExceptionRule(RuleCode,RuleName,RuleKindCode,ExceptionTypeCode,MetricCode,DatasetCode,SeverityCode,ThresholdValue)
  SELECT v.RuleCode,v.RuleName,v.KindCode,v.TypeCode,NULL,NULL,v.SeverityCode,v.Threshold FROM(VALUES
   (N'RULE-SPEND-001',N'Contract spend above 100 percent of budget',N'BUDGET_COMMITTED_ABOVE',N'FINANCIAL_VARIANCE',N'MEDIUM',100),
   (N'RULE-CON-001',N'A contract ending with no renewal started',N'CONTRACTS_UNREVIEWED_ABOVE',N'FINANCIAL_VARIANCE',N'MEDIUM',0),
   (N'RULE-INV-001',N'Invoices sharing a vendor reference',N'DUPLICATE_INVOICES_ABOVE',N'FINANCIAL_VARIANCE',N'HIGH',0),
   (N'RULE-SUP-001',N'More than 300 new beds nearby',N'NEW_SUPPLY_ABOVE',N'LEASING_PACE',N'MEDIUM',300),
   (N'RULE-ENR-001',N'Campus enrolment down more than 1 percent',N'ENROLMENT_CHANGE_BELOW',N'LEASING_PACE',N'MEDIUM',-1),
   (N'RULE-MKT-001',N'Campaign spending with no tour',N'NO_TOUR_SPEND_ABOVE',N'LEASING_PACE',N'MEDIUM',2000),
   (N'RULE-RES-001',N'Resident score down 5 points or more',N'SCORE_DROP_ABOVE',N'LEASING_PACE',N'HIGH',4.99),
   (N'RULE-DEBT-002',N'Debt maturing within 18 months',N'DEBT_MATURING_ABOVE',N'FINANCIAL_VARIANCE',N'MEDIUM',0),
   (N'RULE-PRICE-001',N'A floor plan not on course to sell out',N'PLANS_NOT_SELLING_ABOVE',N'LEASING_PACE',N'MEDIUM',0),
   (N'RULE-PRICE-002',N'A floor plan selling out very early',N'PLANS_SOLD_EARLY_ABOVE',N'LEASING_PACE',N'LOW',0),
   (N'RULE-PRICE-003',N'A concession over its cap',N'CONCESSION_OVER_CAP_ABOVE',N'FINANCIAL_VARIANCE',N'HIGH',0),
   (N'RULE-COL-003',N'Collection below 92 percent after two months',N'COLLECTION_RATE_BELOW',N'FINANCIAL_VARIANCE',N'HIGH',92),
   (N'RULE-COL-002',N'31 to 60 day balance up more than 10 percent',N'ROLL_TO_60_ABOVE',N'FINANCIAL_VARIANCE',N'MEDIUM',10),
   (N'RULE-TURN-002',N'A turn stuck in one stage',N'TURNS_STUCK_ABOVE',N'UNIT_TURN',N'MEDIUM',2),
   (N'RULE-TURN-003',N'More than 10 percent of turns failing inspection',N'TURN_FAILURES_ABOVE',N'UNIT_TURN',N'MEDIUM',10),
   (N'RULE-MNT-002',N'Units with repeat failures',N'REPEAT_FAILURES_ABOVE',N'UNIT_TURN',N'MEDIUM',0),
   (N'RULE-MNT-003',N'Urgent electrical work past target',N'URGENT_ELECTRICAL_ABOVE',N'UNIT_TURN',N'HIGH',0))v(RuleCode,RuleName,KindCode,TypeCode,SeverityCode,Threshold)
  WHERE NOT EXISTS(SELECT 1 FROM ops.ExceptionRule r WHERE r.RuleCode=v.RuleCode);

  PRINT 'Campus Insights people, risk and insurance seed (expansion plan R7) done.';
 END
 ELSE PRINT 'Campus Insights people, risk and insurance seed (expansion plan R7) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 08-people-risk.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
