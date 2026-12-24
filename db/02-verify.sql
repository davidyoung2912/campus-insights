/*
Campus Insights - post-provisioning verification (db/02-verify.sql)
Read-only. Run after db/seed/01-synthetic-seed.sql, inside the CampusInsights database.
Expect: PropertyCount, BedCount and CampusCount PASS; every property row's Reconciliation PASS; region bed totals 2760 / 2820 / 2460 / 2960;
the two PK/FK convention queries return no rows; the sample view queries return fictional data.
*/
SET NOCOUNT ON;
GO
/* Safety guard: run this script inside the CampusInsights database. In the wrong database it prints an error and skips everything after it
   (SET NOEXEC ON stays on until the last line of the script turns it off). */
IF DB_NAME() <> N'CampusInsights' AND NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'CampusInsightsDatabase')
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS; a hosted database is marked by reset-db.ps1 -Remote). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
SET NOCOUNT ON;
GO
/* POST-PROVISIONING SMOKE TESTS AND UX SAMPLE QUERIES */
SELECT N'PropertyCount' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,16) ExpectedValue,CASE WHEN COUNT_BIG(*)=16 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.DimProperty;
SELECT N'BedCount' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,11000) ExpectedValue,CASE WHEN COUNT_BIG(*)=11000 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.DimBed;
SELECT N'CampusCount' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,9) ExpectedValue,CASE WHEN COUNT_BIG(*)=9 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.DimCampus;
SELECT r.RegionCode,r.RegionName,SUM(p.TotalBedCapacity) BedCapacity FROM dw.DimProperty p JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey GROUP BY r.RegionCode,r.RegionName ORDER BY r.RegionCode;
SELECT p.PropertyCode,p.PropertyName,p.TotalBedCapacity,COUNT_BIG(b.BedKey) GeneratedBedRows,
 CASE WHEN p.TotalBedCapacity=COUNT_BIG(b.BedKey) THEN N'PASS' ELSE N'FAIL' END Reconciliation
FROM dw.DimProperty p LEFT JOIN dw.DimBed b ON b.PropertyKey=p.PropertyKey GROUP BY p.PropertyCode,p.PropertyName,p.TotalBedCapacity ORDER BY p.PropertyCode;
SELECT N'AcademicTerms' CheckName,COUNT_BIG(*) ActualValue FROM dw.DimAcademicTerm;
SELECT N'Prospects' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactProspect;
SELECT N'Applications' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactApplication;
SELECT N'ApplicationStageEvents' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactApplicationStageEvent;
SELECT N'LeaseChargeSchedule' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactLeaseChargeSchedule;
SELECT N'ReceivableSnapshots' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactReceivableSnapshot;
SELECT N'CashApplications' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactCashApplication;
SELECT N'DashboardLayouts' CheckName,COUNT_BIG(*) ActualValue FROM app.DashboardLayout;
SELECT N'Notifications' CheckName,COUNT_BIG(*) ActualValue FROM app.AppNotification;
SELECT N'LeaseAgreements' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactLeaseAgreement;
SELECT N'LeasingPaceSnapshots' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactLeasingPaceSnapshot;
SELECT N'OperatingSnapshots' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactPropertyOperatingSnapshot;
SELECT N'FinancialTransactions' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactFinancialTransaction;
SELECT N'WorkOrders' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactWorkOrder;
SELECT N'DemoUsers' CheckName,COUNT_BIG(*) ActualValue FROM app.AppUser;
SELECT N'UnitTurns' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactUnitTurn;
SELECT N'LeadEvents' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactLeadEvent;
SELECT N'RenewalCohorts' CheckName,COUNT_BIG(*) ActualValue FROM dw.FactRenewalEvent;
/* The richer seed (property profiles): each of these counts must be 0 (an inventory row that does not reconcile, a renewal cohort whose offers do not equal accepted + declined + pending,
   a pace row where net exceeds gross, a work order completed before it opened or completed with no completion date, a turn ready before its move-out, a lease-up property with a snapshot before it opened). */
SELECT N'OperatingInventoryMismatch' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.FactPropertyOperatingSnapshot WHERE RentableBeds+OfflineBeds<>TotalBedCapacity OR AvailableBeds<>RentableBeds-LeasedBeds;
SELECT N'RenewalCohortMismatch' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.FactRenewalEvent WHERE AcceptedBeds+DeclinedBeds+PendingBeds<>OffersSentBeds;
SELECT N'PaceNetAboveGross' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.FactLeasingPaceSnapshot WHERE NetLeasedBeds>GrossLeasedBeds;
SELECT N'WorkOrderDateProblems' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.FactWorkOrder w WHERE (w.StatusCode=N'COMPLETED' AND w.CompletedDateKey IS NULL) OR (w.StatusCode<>N'COMPLETED' AND w.CompletedDateKey IS NOT NULL) OR w.CompletedDateKey<w.OpenedDateKey;
SELECT N'UnitTurnDateProblems' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.FactUnitTurn t WHERE t.ReadyDateKey<t.MoveOutDateKey OR (t.TurnStatusCode=N'READY' AND t.ReadyDateKey IS NULL);
SELECT N'SnapshotBeforeOpening' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.FactPropertyOperatingSnapshot s JOIN dw.DimProperty p ON p.PropertyKey=s.PropertyKey JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey WHERE p.StabilizedDate IS NULL AND d.DateValue<p.OpenedDate;
/* One row per property: the story each should tell (see the scenario catalogue). Look, do not assert. */
SELECT p.PropertyCode,p.PropertyName,
       CONVERT(decimal(6,3),1.0*s.LeasedBeds/NULLIF(s.RentableBeds,0)) LeasedShareDec2026,
       (SELECT COUNT_BIG(*) FROM dw.FactWorkOrder w WHERE w.PropertyKey=p.PropertyKey AND w.StatusCode<>N'COMPLETED') OpenWorkOrders,
       (SELECT AVG(1.0*DATEDIFF(DAY,mo.DateValue,rd.DateValue)) FROM dw.FactUnitTurn t JOIN dw.DimDate mo ON mo.DateKey=t.MoveOutDateKey JOIN dw.DimDate rd ON rd.DateKey=t.ReadyDateKey WHERE t.PropertyKey=p.PropertyKey) AvgTurnDays
FROM dw.DimProperty p JOIN dw.DimDate d ON d.DateValue='2026-12-31'
LEFT JOIN dw.FactPropertyOperatingSnapshot s ON s.PropertyKey=p.PropertyKey AND s.SnapshotDateKey=d.DateKey AND s.AcademicTermKey IS NULL ORDER BY p.PropertyCode;
/* IAM-005: a user holds only roles from their own access domain, so this count must be 0 (the trigger on app.UserRole enforces it). */
SELECT N'RoleDomainMismatches' CheckName,COUNT_BIG(*) ActualValue FROM app.UserRole ur JOIN app.AppUser u ON u.AppUserKey=ur.AppUserKey JOIN app.Role r ON r.RoleKey=ur.RoleKey WHERE u.AccessDomainCode<>r.AccessDomainCode;

/* Any row returned by either query is a PK/FK convention violation. */
SELECT sch.name SchemaName,t.name TableName,c.name ForeignKeyColumn,ty.name SqlType
FROM sys.foreign_key_columns fkc JOIN sys.tables t ON t.object_id=fkc.parent_object_id
JOIN sys.schemas sch ON sch.schema_id=t.schema_id JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=fkc.parent_column_id
JOIN sys.types ty ON ty.user_type_id=c.user_type_id WHERE ty.name<>N'bigint';
SELECT sch.name SchemaName,t.name TableName,c.name PrimaryKeyColumn,ty.name SqlType
FROM sys.key_constraints kc JOIN sys.tables t ON t.object_id=kc.parent_object_id AND kc.type='PK'
JOIN sys.schemas sch ON sch.schema_id=t.schema_id JOIN sys.index_columns ic ON ic.object_id=t.object_id AND ic.index_id=kc.unique_index_id AND ic.key_ordinal>0
JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=ic.column_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id
WHERE ty.name<>N'bigint';

/* User-visible property, occupancy and leasing views project GUIDs, never BIGINT keys. */
SELECT TOP(16) * FROM sem.vwPropertyDirectory ORDER BY PropertyCode;
SELECT TOP(16) * FROM sem.vwLatestPropertyOccupancy ORDER BY PropertyCode;
SELECT TOP(60) * FROM sem.vwLeasingPace WHERE AcademicTermCode IN(N'2026-27-FALL',N'2027-28-FALL') ORDER BY PropertyCode,DaysBeforeTermStart DESC;
SELECT TOP(12) * FROM sem.vwPortfolioPnlMonthly ORDER BY MonthStartDate DESC;
SELECT TOP(50) * FROM sem.vwOpenWorkOrders ORDER BY OpenedDate;
PRINT 'Campus Insights verification finished. Every Result column above should read PASS; the two convention queries should return no rows.';
GO
GO
/* SCOPE: how many properties each demo user can reach through app.fnAllowedProperty (the one scope definition). Expect PASS on every row of the first
   query. demo.partner reaches 5: four through its original agreements and E-001 through P3-EASTGATE (seed 32, Campus Connect). demo.legal holds every ownership vehicle grant (Phase 12 part 4), and a vehicle reaches the properties it owns, so it reaches all 16 (it holds no permission to read them).
   The second lists every user with their count for review (investor and development depend on the seeded vehicle and project). */
SELECT x.Subject DemoUser,x.ExpectedProperties,a.Cnt ActualProperties,CASE WHEN a.Cnt=x.ExpectedProperties THEN N'PASS' ELSE N'FAIL' END ScopeResult
FROM(VALUES(N'demo.analyst',16),(N'demo.coo',16),(N'demo.ceo',16),(N'demo.pm.e001',1),(N'demo.regional.east',4),(N'demo.asset.east',4),
           (N'demo.facilities',4),(N'demo.partner',5),(N'demo.legal',16))x(Subject,ExpectedProperties)
JOIN app.AppUser u ON u.ExternalSubject=x.Subject
CROSS APPLY(SELECT COUNT_BIG(*) Cnt FROM app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()))a
ORDER BY x.Subject;
SELECT u.ExternalSubject DemoUser,a.Cnt ReachableProperties FROM app.AppUser u
CROSS APPLY(SELECT COUNT_BIG(*) Cnt FROM app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()))a ORDER BY u.ExternalSubject;
/* 16 staff, investor, partner and administrator demo accounts (seed 01) plus 9 Campus Family, Crew, Leasing and Connect accounts (seed 15) 7 Campus Leasing personas (seed 39) and 1 marketing reviewer (seed 47) and 2 Campus Family personas (seed 54) and 4 Campus Living personas (seed 48); residents (seed 09) are counted apart. */
SELECT N'DemoUsersWithPassword' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,64) ExpectedValue,CASE WHEN COUNT_BIG(*)=64 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser WHERE PasswordHash IS NOT NULL AND AccessDomainCode<>N'RESIDENT';
/* RESPONSIBILITY (seed 60): every property has a manager and every open exception an owner. Run straight after the seed; a later rules run may add ownerless ones only where the map has a gap. */
SELECT N'PropertiesWithoutManager' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.DimProperty p
WHERE NOT EXISTS(SELECT 1 FROM app.fnDutyCandidates(p.PropertyKey,N'GENERAL',SYSUTCDATETIME()));
SELECT N'OpenExceptionsWithoutOwner' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM app.Exception e
WHERE e.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND NOT EXISTS(SELECT 1 FROM app.ExceptionAssignment a WHERE a.ExceptionKey=e.ExceptionKey AND a.EndedAtUtc IS NULL);
/* FINANCE: every approved ledger account has a mapping in effect, and every month of 2024-2026 has a period status. */
SELECT N'UnmappedLedgerAccounts' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.DimAccount a WHERE NOT EXISTS(SELECT 1 FROM dw.AccountMapping m WHERE m.AccountKey=a.AccountKey AND m.ApprovalStatusCode=N'APPROVED' AND m.EffectiveEndDate IS NULL);
SELECT N'FinancialPeriodStatusMonths' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,36) ExpectedValue,CASE WHEN COUNT_BIG(*)=36 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.FinancialPeriodStatus WHERE PeriodMonthStartDate BETWEEN '2024-01-01' AND '2026-12-01';
/* PHASE 16 RULES IN THE SEED: a gate is never approved without evidence or decided by its requester; a pack is never approved by its generator; an issue's state matches its resolution date. Each count must be 0. */
SELECT N'GatesApprovedWithoutEvidence' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ProjectStageGate g WHERE g.StatusCode=N'APPROVED' AND NOT EXISTS(SELECT 1 FROM app.ProjectGateEvidence e WHERE e.ProjectStageGateKey=g.ProjectStageGateKey);
SELECT N'GatesDecidedByRequester' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ProjectStageGate WHERE DecidedByUserKey=RequestedByUserKey;
SELECT N'GatesApprovedOutOfOrder' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ProjectStageGate g WHERE g.StatusCode IN(N'APPROVED',N'PENDING') AND EXISTS(SELECT 1 FROM(VALUES(N'FEASIBILITY',1),(N'DESIGN_APPROVAL',2),(N'CONSTRUCTION_START',3),(N'COMPLETION',4))c(Code,Ord)
  JOIN(VALUES(N'FEASIBILITY',1),(N'DESIGN_APPROVAL',2),(N'CONSTRUCTION_START',3),(N'COMPLETION',4))me(Code,Ord) ON me.Code=g.GateCode AND c.Ord<me.Ord
  WHERE NOT EXISTS(SELECT 1 FROM app.ProjectStageGate x WHERE x.ProjectKey=g.ProjectKey AND x.GateCode=c.Code AND x.StatusCode=N'APPROVED'));
SELECT N'PartnerPacksApprovedBySelf' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.PartnerPack WHERE ApprovedByUserKey=GeneratedByUserKey;
SELECT N'ReportRecipientsApprovedBySelf' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ReportRecipient WHERE ApprovedByUserKey IN(RequestedByUserKey,RecipientUserKey);
SELECT N'PartnerIssuesInconsistent' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.PartnerIssue WHERE (StatusCode=N'RESOLVED' AND (ResolvedAtUtc IS NULL OR ResolutionNote IS NULL)) OR (StatusCode=N'OPEN' AND ResolvedAtUtc IS NOT NULL);
/* ONE SET OF MONEY (expansion plan R0). Twelve months of ledger, 2025-12 to 2026-11, against the leases, the cash and the scenario catalogue's control totals
   (section 4.1: about $114.6M revenue and $46.2M NOI at $1,020 a bed a month). Every Result must read PASS. */
WITH L AS(SELECT SUM(CASE WHEN a.AccountCode=N'4000' THEN t.Amount ELSE 0 END) Rent,
                 SUM(CASE WHEN a.IsOperatingRevenue=1 THEN t.Amount WHEN a.IsContraRevenue=1 THEN -t.Amount ELSE 0 END) NetRevenue,
                 SUM(CASE WHEN a.IsOperatingExpense=1 THEN t.Amount ELSE 0 END) Expense
          FROM dw.FactFinancialTransaction t JOIN dw.DimAccount a ON a.AccountKey=t.AccountKey JOIN dw.DimDate d ON d.DateKey=t.AccountingDateKey
          WHERE d.DateValue BETWEEN '2025-12-01' AND '2026-11-30'),
R AS(SELECT SUM(l.ContractualMonthlyRent)/NULLIF(SUM(l.AllocatedBedCount),0) PerBed FROM dw.FactLeaseAgreement l JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey
     WHERE t.AcademicTermCode=N'2026-27-FALL' AND l.LeaseStatusCode<>N'CANCELLED'),
C AS(SELECT SUM(CASE WHEN c.ApplicationTypeCode=N'REVERSAL' THEN -c.AppliedAmount ELSE c.AppliedAmount END) Received FROM dw.FactCashApplication c JOIN dw.DimDate d ON d.DateKey=c.ApplicationDateKey
     WHERE d.DateValue BETWEEN '2025-12-01' AND '2026-11-30')
SELECT x.CheckName,CONVERT(decimal(19,3),x.ActualValue) ActualValue,x.Low,x.High,CASE WHEN x.ActualValue BETWEEN x.Low AND x.High THEN N'PASS' ELSE N'FAIL' END Result
FROM L CROSS JOIN R CROSS JOIN C CROSS APPLY(VALUES
  (N'NetRevenueMillions',L.NetRevenue/1000000.0,105.0,125.0),
  (N'NoiMargin',(L.NetRevenue-L.Expense)/NULLIF(L.NetRevenue,0),0.33,0.47),
  (N'LeaseRentPerBed',R.PerBed,970.0,1070.0),
  (N'LedgerRentToTenLeaseMonths',L.Rent/NULLIF(11000*R.PerBed*10,0),0.85,1.15),
  (N'CashToNetRevenue',C.Received/NULLIF(L.NetRevenue,0),0.95,1.00))x(CheckName,ActualValue,Low,High);
/* Receivables and cash sit with the property's owner in the ownership bridge. */
SELECT N'MoneyOnWrongLegalEntity' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT PropertyKey,LegalEntityKey FROM dw.FactReceivableSnapshot UNION ALL SELECT PropertyKey,LegalEntityKey FROM dw.FactCashApplication) m
WHERE NOT EXISTS(SELECT 1 FROM dw.BridgePropertyOwnership b WHERE b.PropertyKey=m.PropertyKey AND b.LegalEntityKey=m.LegalEntityKey AND b.EffectiveEndDate IS NULL);
/* A downside forecast earns less than the base case, and an upside more. */
WITH N AS(SELECT s.ScenarioCode,SUM(CASE WHEN a.IsOperatingRevenue=1 THEN f.ForecastAmount ELSE -f.ForecastAmount END) Noi
          FROM dw.FactForecastLine f JOIN dw.DimScenario s ON s.ScenarioKey=f.ScenarioKey JOIN dw.DimAccount a ON a.AccountKey=f.AccountKey GROUP BY s.ScenarioCode)
SELECT N'ForecastScenarioOrder' CheckName,CASE WHEN d.Noi<b.Noi AND b.Noi<u.Noi THEN N'PASS' ELSE N'FAIL' END Result
FROM N d JOIN N b ON b.ScenarioCode=N'BASE' JOIN N u ON u.ScenarioCode=N'UPSIDE' WHERE d.ScenarioCode=N'DOWNSIDE';
/* No application has a stage beyond the one it reached. */
SELECT N'StagesBeyondReached' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.FactApplicationStageEvent e JOIN dw.DimLeaseStage s ON s.LeaseStageKey=e.LeaseStageKey JOIN dw.FactApplication a ON a.ApplicationKey=e.ApplicationKey
JOIN dw.DimLeaseStage r ON r.StageCode=a.CurrentStageCode WHERE s.StageSequence>r.StageSequence;
/* EXPANSION BATCH 1 (db/seed/02 to 04). Every Result must read PASS. */
SELECT x.CheckName,x.ActualValue,CASE WHEN x.ActualValue>=x.AtLeast THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT N'BatchPermissions' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,5) AtLeast FROM app.Permission WHERE PermissionCode IN(N'PRICING.PROPOSE',N'PRICING.APPROVE',N'COLLECTIONS.WORK',N'COLLECTIONS.APPROVE',N'TURNS.WORK')
     UNION ALL SELECT N'RateCardRows',COUNT_BIG(*),64 FROM dw.FactRateCard
     UNION ALL SELECT N'MarketCompRows',COUNT_BIG(*),300 FROM dw.FactMarketComp
     UNION ALL SELECT N'ResidentAccounts',COUNT_BIG(*),1000 FROM dw.DimResidentAccount
     UNION ALL SELECT N'ResidentCharges',COUNT_BIG(*),5000 FROM app.ResidentCharge
     UNION ALL SELECT N'CollectionCases',COUNT_BIG(*),20 FROM app.CollectionCase
     UNION ALL SELECT N'PendingWriteOffs',COUNT_BIG(*),1 FROM app.WriteOffRequest WHERE StatusCode=N'PENDING'
     UNION ALL SELECT N'PendingRateChanges',COUNT_BIG(*),1 FROM app.RateChange WHERE StatusCode=N'PENDING'
     UNION ALL SELECT N'TurnBoardUnits',COUNT_BIG(*),100 FROM app.TurnBoardItem
     UNION ALL SELECT N'EquipmentItems',COUNT_BIG(*),150 FROM dw.DimEquipment
     UNION ALL SELECT N'PreventiveVisits',COUNT_BIG(*),300 FROM app.PreventiveTask) x;
SELECT N'ResidentPaymentsAfterSeedDate' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ResidentCharge WHERE PaidDate>'2026-12-01';
/* The finance receivables at 1 December 2026 equal the resident ledger, property by property (as seeded: a later write-off in the app changes the ledger, not that month's snapshot). */
SELECT N'ReceivablesDifferFromResidentLedger' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT (SELECT SUM(s.OpenBalance) FROM dw.FactReceivableSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey WHERE s.PropertyKey=p.PropertyKey AND d.DateValue='2026-12-01') Snapshot,
            (SELECT COALESCE(SUM(r.Amount-r.PaidAmount-r.WrittenOffAmount),0) FROM app.ResidentCharge r WHERE r.PropertyKey=p.PropertyKey AND r.DueDate<='2026-12-01') Ledger
     FROM dw.DimProperty p) x WHERE x.Snapshot IS NULL OR ABS(x.Snapshot-x.Ledger)>0.01;
/* EXPANSION BATCH 3 (db/seed/05 to 08). Every Result must read PASS. */
SELECT x.CheckName,x.ActualValue,CASE WHEN x.ActualValue>=x.AtLeast THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT N'ReviewPermissions' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,11) AtLeast FROM app.Permission WHERE PermissionCode IN(N'SUPPLY.WORK',N'SUPPLY.APPROVE',N'MARKET.WORK',N'MARKET.APPROVE',N'PLAN.WORK',N'PLAN.REVIEW',N'PLAN.APPROVE',N'WORKFORCE.WORK',N'WORKFORCE.APPROVE',N'RISK.READ',N'RISK.WORK')
     UNION ALL SELECT N'Vendors',COUNT_BIG(*),40 FROM dw.DimVendor
     UNION ALL SELECT N'VendorContracts',COUNT_BIG(*),96 FROM dw.FactVendorContract
     UNION ALL SELECT N'VendorInvoices',COUNT_BIG(*),800 FROM dw.FactVendorInvoice
     UNION ALL SELECT N'UtilityReadings',COUNT_BIG(*),1500 FROM dw.FactUtilityReading
     UNION ALL SELECT N'EnrolmentRows',COUNT_BIG(*),45 FROM dw.FactCampusEnrolment
     UNION ALL SELECT N'Campaigns',COUNT_BIG(*),64 FROM dw.FactCampaign
     UNION ALL SELECT N'SurveyMonths',COUNT_BIG(*),192 FROM dw.FactResidentSurvey
     UNION ALL SELECT N'Loans',COUNT_BIG(*),16 FROM dw.FactLoan
     UNION ALL SELECT N'CloseTasks',COUNT_BIG(*),160 FROM dw.FactCloseTask
     UNION ALL SELECT N'StaffPositions',COUNT_BIG(*),80 FROM dw.FactStaffPosition
     UNION ALL SELECT N'SafetyIncidents',COUNT_BIG(*),90 FROM dw.FactSafetyIncident
     UNION ALL SELECT N'RiskItems',COUNT_BIG(*),48 FROM dw.FactRiskItem
     UNION ALL SELECT N'PendingReviewRecords',COUNT_BIG(*),10 FROM app.ReviewRecord WHERE StatusCode=N'PENDING'
     UNION ALL SELECT N'CampaignMonths',COUNT_BIG(*),1 FROM dw.FactCampaignMonth
     UNION ALL SELECT N'CampaignEvents',COUNT_BIG(*),1 FROM dw.FactCampaignEvent
     UNION ALL SELECT N'UtilityTariffs',COUNT_BIG(*),1 FROM dw.FactUtilityTariff
     UNION ALL SELECT N'UtilityOverages',COUNT_BIG(*),1 FROM dw.FactUtilityOverage
     UNION ALL SELECT N'DrawRequests',COUNT_BIG(*),2 FROM app.ReviewRecord WHERE KindCode=N'DRAW_REQUEST'
     UNION ALL SELECT N'ExceptionRules',COUNT_BIG(*),29 FROM ops.ExceptionRule) x;
/* R8 (sharing and decisions): the tables people write to exist. They start empty. */
SELECT N'TeamworkTables' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=7 THEN N'PASS' ELSE N'FAIL' END Result
FROM sys.tables t WHERE SCHEMA_NAME(t.schema_id)=N'app' AND t.name IN(N'AnnotationReply',N'AnnotationResolution',N'SavedViewShare',N'ViewCollection',N'ViewCollectionItem',N'Decision',N'Follow');
/* Campus Living (CL2): six demonstration residents, each in the RESIDENT domain and holding only LIVING.*; no other domain holds LIVING.*; every profile's timeline is in order
   (a demonstration resident has offsets and no dates, so the check reads whichever is stored); each of the six lease phases has one resident. */
SELECT N'LivingResidents' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=6 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey WHERE u.AccessDomainCode=N'RESIDENT' AND rp.IsDemo=1 AND u.PasswordHash IS NOT NULL;
SELECT N'LivingPermissionOutsideResidentDomain' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AccessDomainPermission dp JOIN app.Permission pe ON pe.PermissionKey=dp.PermissionKey WHERE pe.PermissionCode LIKE N'LIVING.%' AND dp.AccessDomainCode<>N'RESIDENT';
SELECT N'ResidentDomainOtherPermissions' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AccessDomainPermission dp JOIN app.Permission pe ON pe.PermissionKey=dp.PermissionKey WHERE dp.AccessDomainCode=N'RESIDENT' AND pe.PermissionCode NOT LIKE N'LIVING.%';
SELECT N'ResidentTimelineOutOfOrder' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ResidentProfile WHERE COALESCE(LeaseEndOffsetDays,DATEDIFF(DAY,'20000101',LeaseEndDate))<=COALESCE(LeaseStartOffsetDays,DATEDIFF(DAY,'20000101',LeaseStartDate))
   OR COALESCE(MoveInOffsetDays,DATEDIFF(DAY,'20000101',MoveInDate))<COALESCE(LeaseStartOffsetDays,DATEDIFF(DAY,'20000101',LeaseStartDate));
SELECT N'ResidentStagesCovered' CheckName,COUNT_BIG(DISTINCT LastSeenStageCode) ActualValue,CASE WHEN COUNT_BIG(DISTINCT LastSeenStageCode)=6 THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentProfile WHERE IsDemo=1;
/* Campus Living (CL8): move-in. Every checklist item is a catalogue item; every required item is done for the five residents who finished; every slot belongs to a property with a demonstration resident;
   a resident holds at most one booking (the table enforces it); an inspection of a resident who submitted has all eight areas. */
SELECT N'LivingDailySeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=62 AND (SELECT COUNT(*) FROM app.Amenity)=4 THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentRequest
UNION ALL
SELECT N'LivingHouseholdsSeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=3 AND (SELECT COUNT(*) FROM app.HouseholdMember)=10 THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentHousehold
UNION ALL
SELECT N'LivingHouseholdSharesSeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=5 AND (SELECT COUNT(*) FROM app.HouseholdTask)=15 THEN N'PASS' ELSE N'FAIL' END Result FROM app.HouseholdShare
UNION ALL
SELECT N'LivingCommunityLifeSeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=6*(SELECT COUNT(DISTINCT a.PropertyKey) FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey)+(SELECT COUNT(*) FROM app.StaffAppointment)+66
 AND (SELECT COUNT(*) FROM app.Club)=5*(SELECT COUNT(DISTINCT a.PropertyKey) FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey)
 AND (SELECT COUNT(*) FROM app.HouseholdBill)=34 AND (SELECT COUNT(*) FROM app.HouseholdPackingClaim)=4 THEN N'PASS' ELSE N'FAIL' END Result FROM app.CommunityEvent WHERE OffsetDays IS NOT NULL
UNION ALL
SELECT N'MoveInSlotsSeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=28 THEN N'PASS' ELSE N'FAIL' END Result FROM app.MoveInSlot;
SELECT N'LivingResidentGapsSeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=1 AND NOT EXISTS(SELECT 1 FROM app.ResidentTouchpoint WHERE IssuerText IS NULL AND TemplateCode LIKE N'NOTICE_LAUNDRY%') THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentTouchpoint WHERE ReplacedByTouchpointKey IS NOT NULL;
SELECT N'LivingRenewalSeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=6 AND (SELECT COUNT(*) FROM app.HouseholdRenewalMark)=2
 AND EXISTS(SELECT 1 FROM app.ResidentRenewalDecision) THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentRenewalOffer;
SELECT N'LivingMoveOutSeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=6 AND (SELECT COUNT(*) FROM app.ResidentDepositLine)=2
 AND (SELECT COUNT(*) FROM app.ResidentMoveOutCheck)=7 THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentDeposit;
SELECT N'ChecklistItemUnknown' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ResidentChecklist WHERE ItemCode NOT IN(N'confirm-details',N'emergency-contact',N'read-handbook',N'lease-signature',N'payment-setup',N'student-status',N'renters-insurance',N'guarantor');
SELECT N'InspectionSubmittedWithoutAllAreas' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ResidentMilestone m WHERE m.MilestoneCode=N'INSPECTION_SUBMITTED' AND (SELECT COUNT(*) FROM app.ResidentInspection i WHERE i.ResidentProfileKey=m.ResidentProfileKey)<>8;
/* Campus Living (CL4): every demonstration resident has touchpoints; all five kinds and the statuses a resident can reach appear; every acknowledgement carries the version of its wording;
   every touchpoint has the created and delivered events; a pulse rating only on a pulse. */
SELECT N'TouchpointResidentsCovered' CheckName,COUNT_BIG(DISTINCT ResidentProfileKey) ActualValue,CASE WHEN COUNT_BIG(DISTINCT ResidentProfileKey)=6 THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentTouchpoint;
SELECT N'TouchpointKindsCovered' CheckName,COUNT_BIG(DISTINCT KindCode) ActualValue,CASE WHEN COUNT_BIG(DISTINCT KindCode)=5 THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentTouchpoint;
SELECT N'TouchpointStatusesCovered' CheckName,COUNT_BIG(DISTINCT StatusCode) ActualValue,CASE WHEN COUNT_BIG(DISTINCT StatusCode)>=11 THEN N'PASS' ELSE N'FAIL' END Result FROM app.ResidentTouchpoint;
SELECT N'AcknowledgementWithoutVersion' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ResidentTouchpoint WHERE KindCode=N'ACKNOWLEDGEMENT' AND (AckCode IS NULL OR AckVersion IS NULL);
SELECT N'TouchpointWithoutCreatedAndDelivered' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ResidentTouchpoint t WHERE (SELECT COUNT(DISTINCT e.EventCode) FROM app.ResidentTouchpointEvent e WHERE e.ResidentTouchpointKey=t.ResidentTouchpointKey AND e.EventCode IN(N'CREATED',N'DELIVERED'))<>2;
SELECT N'DisputeWithoutReason' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.ResidentTouchpoint WHERE StatusCode IN(N'DISPUTED',N'DECLINED') AND ResponseText IS NULL;
/* Mycroft (M1): the registries are loaded, the allow-list is exactly the nine tables and names no free-text column, no Mycroft or resident table, and the seed state notifies nobody (no finding, event or
   delivery from before the seed finished; rows the running API has written since are not counted, so this reads PASS whenever it is run). Every Result must read PASS. The capture itself is checked by db/fixtures/mycroft-capture-fixture.sql after db/mycroft-capture-sim.sql has run. */
SELECT x.CheckName,x.ActualValue,CASE WHEN x.ActualValue=x.Expected THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT N'MycroftSources' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,9) Expected FROM mycroft.Source
     UNION ALL SELECT N'MycroftCapturedColumns',COUNT_BIG(*),44 FROM mycroft.SourceColumn
     UNION ALL SELECT N'MycroftMonitors',COUNT_BIG(*),40 FROM mycroft.MonitorRule
     UNION ALL SELECT N'MycroftFirstVersions',COUNT_BIG(*),19 FROM mycroft.MonitorRuleVersion
     UNION ALL SELECT N'MycroftMetrics',COUNT_BIG(*),17 FROM mycroft.Metric
     UNION ALL SELECT N'MycroftPermissions',COUNT_BIG(*),4 FROM app.Permission WHERE PermissionCode IN(N'MYCROFT.READ',N'MYCROFT.ADMIN',N'MYCROFT.SIMULATE',N'ADMIN.DEMO')
     UNION ALL SELECT N'MycroftSeedFindingsEventsDeliveries',(SELECT COUNT_BIG(*) FROM mycroft.Finding f WHERE f.OpenedAtUtc<=s.SeededAtUtc)+(SELECT COUNT_BIG(*) FROM mycroft.EventInbox e WHERE e.IngestedAtUtc<=s.SeededAtUtc)+(SELECT COUNT_BIG(*) FROM mycroft.NotificationDelivery d WHERE d.CreatedAtUtc<=s.SeededAtUtc),0 FROM(SELECT MAX(RegisteredAtUtc) SeededAtUtc FROM mycroft.Source) s
     UNION ALL SELECT N'MycroftSourceOfItsOwn',COUNT_BIG(*),0 FROM mycroft.Source WHERE SchemaName IN(N'mycroft',N'cdcsim',N'audit') OR (SchemaName=N'app' AND TableName LIKE N'Resident%')
     UNION ALL SELECT N'MycroftDemoPermissionsOutsidePlatformAdmin',COUNT_BIG(*),0 FROM app.AccessDomainPermission dp JOIN app.Permission pe ON pe.PermissionKey=dp.PermissionKey
       WHERE pe.PermissionCode IN(N'MYCROFT.ADMIN',N'MYCROFT.SIMULATE',N'ADMIN.DEMO') AND dp.AccessDomainCode<>N'PLATFORM_ADMIN') x;
/* The captured columns exist on their source tables and none can hold free text (a character column of more than 100 characters, or MAX). */
SELECT N'MycroftCapturedColumnMissingOrFreeText' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM mycroft.SourceColumn sc JOIN mycroft.Source s ON s.SourceKey=sc.SourceKey
LEFT JOIN sys.columns c ON c.object_id=OBJECT_ID(QUOTENAME(s.SchemaName)+N'.'+QUOTENAME(s.TableName)) AND c.name=sc.ColumnName
LEFT JOIN sys.types ty ON ty.user_type_id=c.user_type_id
WHERE c.column_id IS NULL OR ty.name IN(N'text',N'ntext',N'image',N'xml') OR (ty.name IN(N'nvarchar',N'varchar',N'nchar',N'char') AND (c.max_length=-1 OR (CASE WHEN ty.name IN(N'nvarchar',N'nchar') THEN c.max_length/2 ELSE c.max_length END)>100));
/* Living simulation: every reset put the data back, and no simulated ledger line is left once no season is held. */
SELECT N'SeasonResetFailed' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM app.SimRun WHERE CheckResult=N'FAIL';
SELECT N'SeasonRowsLeftBehind' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.FactFinancialTransaction t WHERE t.TransactionCode LIKE N'SIM-[0-9]%-%-%' AND t.Description LIKE N'Simulated:%' AND NOT EXISTS(SELECT 1 FROM app.SimRun r WHERE r.ActiveSlot=1);
/* DataScope DS0D (seed 126): each planted story. Every Result must read PASS. */
SELECT N'DsStoryUtilitiesS003' CheckName,x.Ratio ActualValue,CASE WHEN x.Ratio>=1.4 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT CONVERT(decimal(9,3),SUM(CASE WHEN d.DateValue>='20260601' THEN t.Amount END)/NULLIF(SUM(CASE WHEN d.DateValue<'20260101' THEN t.Amount END),0)) Ratio
     FROM dw.FactFinancialTransaction t JOIN dw.DimAccount a ON a.AccountKey=t.AccountKey AND a.AccountCode=N'5100' JOIN dw.DimProperty p ON p.PropertyKey=t.PropertyKey AND p.PropertyCode=N'S-003'
     JOIN dw.DimDate d ON d.DateKey=t.AccountingDateKey WHERE d.DateValue BETWEEN '20250601' AND '20251130' OR d.DateValue BETWEEN '20260601' AND '20261130') x;
/* Slow only on plumbing at C-002 and S-004; unremarkable as a vendor overall. */
SELECT N'DsStorySlowVendor' CheckName,x.StoryDays ActualValue,CASE WHEN x.StoryDays>=1.5*x.PeerDays AND x.VendorDays<=1.3*x.AllDays THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT AVG(CASE WHEN s.Story=1 AND v.VendorCode=N'VEN-041' THEN s.Days END) StoryDays,AVG(CASE WHEN s.Story=1 AND v.VendorCode<>N'VEN-041' THEN s.Days END) PeerDays,
            AVG(CASE WHEN v.VendorCode=N'VEN-041' THEN s.Days END) VendorDays,AVG(s.Days) AllDays
     FROM(SELECT w.VendorKey,1.0*DATEDIFF(DAY,o.DateValue,c.DateValue) Days,CASE WHEN w.CategoryCode=N'PLUMBING' AND p.PropertyCode IN(N'C-002',N'S-004') THEN 1 ELSE 0 END Story
          FROM dw.FactWorkOrder w JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey JOIN dw.DimDate o ON o.DateKey=w.OpenedDateKey JOIN dw.DimDate c ON c.DateKey=w.CompletedDateKey
          WHERE w.StatusCode=N'COMPLETED' AND w.WorkOrderCode NOT LIKE N'WO-DSA-%') s JOIN dw.DimVendor v ON v.VendorKey=s.VendorKey) x;
SELECT N'DsStoryListingGarden' CheckName,x.ListingShare ActualValue,CASE WHEN x.ListingShare>=0.15 AND x.ListingWon<0.5*x.OtherWon THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT CONVERT(decimal(9,4),AVG(1.0*s.Listing)) ListingShare,AVG(CASE WHEN s.Listing=1 THEN 1.0*s.Won END) ListingWon,AVG(CASE WHEN s.Listing=0 THEN 1.0*s.Won END) OtherWon
     FROM(SELECT CASE WHEN ls.LeadSourceCode=N'LISTING' THEN 1 ELSE 0 END Listing,
            CASE WHEN EXISTS(SELECT 1 FROM dw.FactLeaseAgreement l WHERE l.ProspectKey=fp.ProspectKey) OR EXISTS(SELECT 1 FROM dw.FactApplication a WHERE a.ProspectKey=fp.ProspectKey AND a.ApplicationStatusCode=N'APPROVED') THEN 1 ELSE 0 END Won
          FROM dw.FactProspect fp JOIN dw.DimProperty p ON p.PropertyKey=fp.PropertyKey AND p.PropertyTypeCode=N'GARDEN' JOIN dw.DimLeadSource ls ON ls.LeadSourceKey=fp.LeadSourceKey) s) x;
SELECT N'DsStoryLateTurnsFp4' CheckName,x.Fp4Share ActualValue,CASE WHEN x.Fp4Share>=0.42 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT CONVERT(decimal(9,4),AVG(CASE WHEN f.FloorPlanCode=N'FP-4' THEN 1.0 ELSE 0.0 END)) Fp4Share
     FROM dw.FactUnitTurn t JOIN dw.DimDate r ON r.DateKey=t.ReadyDateKey JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey JOIN dw.DimFloorPlan f ON f.FloorPlanKey=u.FloorPlanKey
     WHERE r.DateValue>t.RequiredReadyDate AND t.TurnCode NOT LIKE N'TURN-DSA-%') x;
SELECT N'DsStoryWeakerCohortS002' CheckName,x.Latest ActualValue,CASE WHEN x.Latest<x.Prior AND x.Prior<x.Oldest THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT MAX(CASE WHEN r.RenewalCohortCode=N'RENEWAL-2026-FALL' THEN 1.0*r.AcceptedBeds/NULLIF(r.EligibleBeds,0) END) Latest,
            MAX(CASE WHEN r.RenewalCohortCode=N'RENEWAL-2025-FALL' THEN 1.0*r.AcceptedBeds/NULLIF(r.EligibleBeds,0) END) Prior,
            MAX(CASE WHEN r.RenewalCohortCode=N'RENEWAL-2024-FALL' THEN 1.0*r.AcceptedBeds/NULLIF(r.EligibleBeds,0) END) Oldest
     FROM dw.FactRenewalEvent r JOIN dw.DimProperty p ON p.PropertyKey=r.PropertyKey WHERE p.PropertyCode=N'S-002') x;
SELECT N'DsVarietyPriority' CheckName,x.Plumbing ActualValue,CASE WHEN x.Plumbing>=3*x.Painting THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT AVG(CASE WHEN CategoryCode=N'PLUMBING' THEN CASE WHEN PriorityCode IN(N'HIGH',N'CRITICAL') THEN 1.0 ELSE 0.0 END END) Plumbing,
            AVG(CASE WHEN CategoryCode=N'PAINTING' THEN CASE WHEN PriorityCode IN(N'HIGH',N'CRITICAL') THEN 1.0 ELSE 0.0 END END) Painting
     FROM dw.FactWorkOrder WHERE StatusCode=N'COMPLETED' AND WorkOrderCode NOT LIKE N'WO-DSA-%') x;
/* DataScope DS4c (seed 128): the added fields are filled and their patterns show. */
SELECT N'DsDetailDelayFp4' CheckName,x.Share ActualValue,CASE WHEN x.Share>=0.5 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT CONVERT(decimal(9,4),AVG(CASE WHEN t.DelayReasonCode=N'PARTS_WAIT' THEN 1.0 ELSE 0.0 END)) Share
     FROM dw.FactUnitTurn t JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey JOIN dw.DimFloorPlan f ON f.FloorPlanKey=u.FloorPlanKey AND f.FloorPlanCode=N'FP-4' WHERE t.DelayReasonCode IS NOT NULL) x;
SELECT N'DsDetailTurnStages' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.FactUnitTurn t JOIN dw.DimDate s ON s.DateKey=t.TurnStartDateKey JOIN dw.DimDate r ON r.DateKey=t.ReadyDateKey
WHERE r.DateValue>=s.DateValue AND (t.InspectedDate IS NULL OR t.RepairedDate IS NULL OR t.InspectedDate>t.RepairedDate OR t.RepairedDate>r.DateValue);
SELECT N'DsDetailRepeatVisits' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)>=50 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.FactWorkOrder WHERE RepeatOfWorkOrderKey IS NOT NULL;
SELECT N'DsRateCardThisYear' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT DISTINCT u.PropertyKey,u.FloorPlanKey FROM dw.DimUnit u JOIN dw.DimProperty p ON p.PropertyKey=u.PropertyKey AND p.IsActive=1 WHERE u.IsRentable=1) fp
WHERE NOT EXISTS(SELECT 1 FROM dw.FactRateCard rc JOIN dw.DimAcademicYear y ON y.AcademicYearKey=rc.AcademicYearKey WHERE rc.FloorPlanKey=fp.FloorPlanKey AND y.AcademicYearCode=N'2026-27');
SELECT N'DsCancellationsSeeded' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)>0 THEN N'PASS' ELSE N'FAIL' END Result FROM dw.FactLeaseEvent WHERE EventTypeCode=N'LEASE_CANCELLED';
SELECT N'DsDetailTours' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM dw.FactLeadEvent WHERE EventTypeCode=N'TOUR_COMPLETED' AND (TourFormatCode IS NULL OR TourOutcomeCode IS NULL);
/* DataScope volume (frag-dsa). Read only; every Result must read PASS. Three lease-up properties are left out of the depth tests. */
SELECT N'DsaReceivableHistory' CheckName,CASE WHEN (SELECT COUNT(*) FROM dw.DimProperty p WHERE p.PropertyCode NOT IN(N'E-004',N'C-004',N'W-003') AND (SELECT COUNT(DISTINCT d.DateValue) FROM dw.FactReceivableSnapshot s JOIN dw.DimDate d ON d.DateKey=s.SnapshotDateKey WHERE s.PropertyKey=p.PropertyKey)<36)=0 THEN N'PASS' ELSE N'FAIL' END Result;
SELECT N'DsaSurveyHistory' CheckName,CASE WHEN (SELECT COUNT(*) FROM dw.DimProperty p WHERE p.PropertyCode NOT IN(N'E-004',N'C-004',N'W-003') AND (SELECT COUNT(*) FROM dw.FactResidentSurvey s WHERE s.PropertyKey=p.PropertyKey)<35)=0 THEN N'PASS' ELSE N'FAIL' END Result;
/* Every property-month of requests from 2024 to October 2026 clears the minimum group size of 5. */
SELECT N'DsaRequestMonthsBelowFive' CheckName,COUNT_BIG(*) ActualValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT r.PropertyKey,YEAR(r.OpenedAtUtc) Y,MONTH(r.OpenedAtUtc) M FROM dw.FactServiceRequest r JOIN dw.DimProperty p ON p.PropertyKey=r.PropertyKey
     WHERE p.PropertyCode NOT IN(N'E-004',N'C-004',N'W-003') AND r.OpenedAtUtc<'20261101' GROUP BY r.PropertyKey,YEAR(r.OpenedAtUtc),MONTH(r.OpenedAtUtc) HAVING COUNT(*)<5) x;
SELECT N'DsaStaffWeeks' CheckName,CASE WHEN (SELECT COUNT(*) FROM dw.DimProperty p WHERE p.PropertyCode NOT IN(N'E-004',N'C-004',N'W-003') AND (SELECT COUNT(DISTINCT s.WeekStartDate) FROM dw.FactStaffWeek s WHERE s.PropertyKey=p.PropertyKey)<78)=0 THEN N'PASS' ELSE N'FAIL' END Result;
SELECT N'DsaSafetyHistory' CheckName,CASE WHEN (SELECT COUNT(*) FROM dw.DimProperty p WHERE p.PropertyCode NOT IN(N'E-004',N'C-004',N'W-003') AND (SELECT COUNT(*) FROM dw.FactSafetyInspection s WHERE s.PropertyKey=p.PropertyKey AND s.InspectionCode LIKE N'INSP-DSA-%')<24)=0 AND (SELECT COUNT(*) FROM dw.FactSafetyIncident WHERE IncidentCode LIKE N'INC-DSA-%' AND IncidentDate>='20251201')=0 THEN N'PASS' ELSE N'FAIL' END Result;
SELECT N'DsaTurnMonths2024' CheckName,CASE WHEN (SELECT COUNT(*) FROM dw.DimProperty p WHERE p.PropertyCode NOT IN(N'E-004',N'C-004',N'W-003') AND (SELECT COUNT(DISTINCT d.MonthNumber) FROM dw.FactUnitTurn t JOIN dw.DimDate d ON d.DateKey=t.MoveOutDateKey WHERE t.PropertyKey=p.PropertyKey AND d.CalendarYear=2024)<11)=0 THEN N'PASS' ELSE N'FAIL' END Result;
SELECT N'DsaWorkOrdersEarly2024' CheckName,CASE WHEN (SELECT COUNT(*) FROM dw.DimProperty p WHERE p.PropertyCode NOT IN(N'E-004',N'C-004',N'W-003') AND (SELECT COUNT(*) FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey=w.OpenedDateKey WHERE w.PropertyKey=p.PropertyKey AND d.DateValue<'20240601')<25)=0 THEN N'PASS' ELSE N'FAIL' END Result;
SELECT N'DsaCommunityEvents' CheckName,CASE WHEN COUNT(*)>=500 AND COUNT(DISTINCT PropertyKey)=16 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.CommunityEvent WHERE EventDate IS NOT NULL;
SELECT N'DsaCrewHistory' CheckName,CASE WHEN COUNT(*)>=60 AND COUNT(DISTINCT j.OrganizationKey)=3 AND COUNT(*)=COUNT(r.CrewJobKey) THEN N'PASS' ELSE N'FAIL' END Result
FROM app.CrewJob j JOIN app.Organization o ON o.OrganizationKey=j.OrganizationKey
LEFT JOIN (SELECT DISTINCT CrewJobKey FROM app.CrewJobReview WHERE DecisionCode=N'ACCEPTED') r ON r.CrewJobKey=j.CrewJobKey
WHERE o.OrganizationName IN(N'Cedar Peak Mechanical',N'Northline Painting Co',N'Gridway Electrical');
SELECT N'DsaProjects' CheckName,CASE WHEN (SELECT COUNT(*) FROM dw.DimProject WHERE ProjectCode LIKE N'PRJ-DSA-%')=10 AND (SELECT COUNT(DISTINCT PropertyKey) FROM dw.DimProject)=16 THEN N'PASS' ELSE N'FAIL' END Result;
/* DataScope access (seed 127, DS0). Only the employee domain may hold the permissions, and the Analyst reads finance. */
SELECT N'DsAccessPermissions' CheckName,CASE WHEN (SELECT COUNT(*) FROM app.Permission WHERE PermissionCode IN(N'DATASCOPE.USE',N'DATASCOPE.PUBLISH'))=2
 AND (SELECT COUNT(*) FROM app.RolePermission rp JOIN app.Permission p ON p.PermissionKey=rp.PermissionKey WHERE p.PermissionCode=N'DATASCOPE.USE')=13
 AND EXISTS(SELECT 1 FROM app.RolePermission rp JOIN app.Permission p ON p.PermissionKey=rp.PermissionKey JOIN app.Role r ON r.RoleKey=rp.RoleKey WHERE p.PermissionCode=N'FINANCE.READ' AND r.RoleCode=N'ANALYST')
 AND NOT EXISTS(SELECT 1 FROM app.AccessDomainPermission d JOIN app.Permission p ON p.PermissionKey=d.PermissionKey WHERE p.PermissionCode LIKE N'DATASCOPE.%' AND d.AccessDomainCode<>N'EMPLOYEE') THEN N'PASS' ELSE N'FAIL' END Result;
SELECT N'DsaCommitmentYears' CheckName,CASE WHEN (SELECT COUNT(DISTINCT YEAR(DueDate)) FROM dw.FactPartnershipCommitment)>=6 AND (SELECT COUNT(*) FROM dw.FactPartnershipCommitment)>=56 THEN N'PASS' ELSE N'FAIL' END Result;
/* DataScope DS2: the operating results dataset agrees with the finance functions it is built on, the funnel counts every prospect in scope once, and the
   S-003 walk-through leads to Utilities. Read only. */
SELECT N'DsResultsAgreesWithFinance' CheckName,CASE WHEN x.Actual=y.Actual AND x.Actual>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT SUM(f.ActualAmount) Actual FROM app.AppUser u CROSS APPLY sem.fnDsResults(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst') x
CROSS JOIN(SELECT SUM(f.Amount) Actual FROM app.AppUser u CROSS APPLY app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()) a
           JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey AND p.IsActive=1 JOIN sem.fnFinanceActuals('2000-01-01','2026-11-01') f ON f.PropertyKey=p.PropertyKey
           WHERE u.ExternalSubject=N'demo.analyst' AND f.NoiClassCode IN(N'REVENUE',N'CONTRA_REVENUE',N'OPERATING_EXPENSE')) y;
SELECT N'DsFunnelOneRowPerProspect' CheckName,CASE WHEN (SELECT COUNT(*) FROM app.AppUser u CROSS APPLY sem.fnDsFunnel(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst')
 =(SELECT COUNT(*) FROM app.AppUser u CROSS APPLY app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()) a JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey AND p.IsActive=1
   JOIN dw.FactProspect pr ON pr.PropertyKey=p.PropertyKey JOIN dw.DimDate d ON d.DateKey=pr.FirstInquiryDateKey AND d.DateValue<='2026-12-06' WHERE u.ExternalSubject=N'demo.analyst') THEN N'PASS' ELSE N'FAIL' END Result;
SELECT N'DsExplainS003Utilities' CheckName,CASE WHEN (SELECT TOP(1) f.CategoryCode FROM app.AppUser u CROSS APPLY sem.fnDsResults(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f
   JOIN dw.DimProperty p ON p.PublicId=f.PropertyId
   WHERE u.ExternalSubject=N'demo.analyst' AND p.PropertyCode=N'S-003' AND f.NoiClassCode=N'OPERATING_EXPENSE' AND f.MonthDate BETWEEN '2026-06-01' AND '2026-11-01'
   GROUP BY f.CategoryCode ORDER BY SUM(COALESCE(f.ActualAmount,0))-SUM(COALESCE(f.BudgetAmount,0)) DESC)=N'UTILITIES' THEN N'PASS' ELSE N'FAIL' END Result;
/* DataScope DS4a: each new dataset agrees with what it is built on, for the Analyst's scope. Read only. */
SELECT N'DsTurnsOneRowPerTurn' CheckName,CASE WHEN x.n=y.n AND x.n>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT COUNT(*) n FROM app.AppUser u CROSS APPLY sem.fnDsTurns(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst') x
CROSS JOIN(SELECT COUNT(*) n FROM app.AppUser u CROSS APPLY app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()) a JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey AND p.IsActive=1 JOIN dw.FactUnitTurn t ON t.PropertyKey=p.PropertyKey JOIN dw.DimDate d ON d.DateKey=t.TurnStartDateKey AND d.DateValue<='2026-12-06' WHERE u.ExternalSubject=N'demo.analyst') y;
SELECT N'DsOccupancyAgreesWithInventory' CheckName,CASE WHEN x.n=y.n AND x.n>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT SUM(q.OccupiedBeds) n FROM(SELECT f.OccupiedBeds,f.SnapshotDate,MAX(f.SnapshotDate) OVER(PARTITION BY f.PropertyId) Latest FROM app.AppUser u CROSS APPLY sem.fnDsOccupancy(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst') q WHERE q.SnapshotDate=q.Latest) x
CROSS JOIN(SELECT SUM(i.PhysicalOccupiedBeds) n FROM app.AppUser u CROSS APPLY app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()) a JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey AND p.IsActive=1 JOIN sem.fnOccupancyInventoryAsOf('2026-12-06') i ON i.PropertyKey=p.PropertyKey WHERE u.ExternalSubject=N'demo.analyst') y;
SELECT N'DsReceivablesAgreesWithAging' CheckName,CASE WHEN x.n=y.n AND x.n>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT SUM(q.OpenBalance) n FROM(SELECT f.OpenBalance,f.SnapshotDate,MAX(f.SnapshotDate) OVER(PARTITION BY f.PropertyId) Latest FROM app.AppUser u CROSS APPLY sem.fnDsReceivables(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst') q WHERE q.SnapshotDate=q.Latest) x
CROSS JOIN(SELECT SUM(i.OpenBalance) n FROM app.AppUser u CROSS APPLY app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()) a JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey AND p.IsActive=1 JOIN sem.fnReceivablesAsOf('2026-12-06') i ON i.PropertyKey=p.PropertyKey WHERE u.ExternalSubject=N'demo.analyst') y;
SELECT N'DsMarketingAgreesWithChannels' CheckName,CASE WHEN x.s=y.s AND x.p=y.p AND x.a=y.a AND x.l=y.l AND x.s>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT SUM(f.Spend) s,SUM(f.Prospects) p,SUM(f.Applications) a,SUM(f.Leases) l FROM app.AppUser u CROSS APPLY sem.fnDsMarketing(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst' AND f.ActivityDate>='2026-01-01') x
CROSS JOIN(SELECT SUM(i.Spend) s,SUM(i.Prospects) p,SUM(i.Applications) a,SUM(COALESCE(i.Leases,0)) l FROM app.AppUser u CROSS APPLY app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()) a JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey AND p.IsActive=1 JOIN sem.fnMarketingChannels('2026-01-01','2026-12-06','2026-12-06') i ON i.PropertyKey=p.PropertyKey WHERE u.ExternalSubject=N'demo.analyst') y;
SELECT N'DsLeasesSignedOnly' CheckName,CASE WHEN COUNT(*)>0 AND SUM(CASE WHEN f.ExecutedDate>'2026-12-06' THEN 1 ELSE 0 END)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsLeases(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst';
/* DataScope DS6c: each dataset holds every row in scope once, at a volume that fills property and topic. Read only. */
SELECT N'DsServiceOneRowPerRequest' CheckName,CASE WHEN x.n=y.n AND x.n>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT COUNT(*) n FROM app.AppUser u CROSS APPLY sem.fnDsService(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst') x
CROSS JOIN(SELECT COUNT(*) n FROM app.AppUser u CROSS APPLY app.fnAllowedProperty(u.AppUserKey,SYSUTCDATETIME()) a JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey AND p.IsActive=1
           JOIN dw.FactServiceRequest s ON s.PropertyKey=p.PropertyKey AND CONVERT(date,s.OpenedAtUtc)<='2026-12-06' WHERE u.ExternalSubject=N'demo.analyst') y;
SELECT N'DsServiceFillsTopics' CheckName,CASE WHEN COUNT(*)>0 AND SUM(CASE WHEN x.n>=5 THEN 1 ELSE 0 END)*10>=COUNT(*)*7 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT f.PropertyId,f.TopicCode,COUNT(*) n FROM app.AppUser u CROSS APPLY sem.fnDsService(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f
     WHERE u.ExternalSubject=N'demo.analyst' AND f.OpenedDate>'2025-12-06' GROUP BY f.PropertyId,f.TopicCode) x;
SELECT N'DsFeedbackHasResponses' CheckName,CASE WHEN COUNT(*)>0 AND SUM(f.ResponseCount)>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsFeedback(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst';
/* DataScope DS6b: one row per property and campaign, and a stage date for every stage reached. Read only. */
SELECT N'DsRenewalsOnePerCohort' CheckName,CASE WHEN COUNT(*)>0 AND COUNT(*)=COUNT(DISTINCT CONCAT(f.PropertyId,N'|',f.CohortCode)) THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsRenewals(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst';
SELECT N'DsFunnelStageDays' CheckName,CASE WHEN SUM(CASE WHEN f.IsLeased=1 AND f.LeaseDays IS NULL THEN 1 WHEN f.LeaseDays<0 THEN 1 ELSE 0 END)=0 AND SUM(f.IsLeased)>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsFunnel(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst';
/* DataScope DS10 (seed 129): the team functions keep to the person's properties, hold every row in scope once, and the planted patterns show. Read only. */
SELECT N'DsEventsTeamScope' CheckName,CASE WHEN COUNT(*)>0 AND COUNT(DISTINCT f.PropertyId)=4 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsEvents(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.living.manager';
SELECT N'DsAmenityEveningStudy' CheckName,CASE WHEN SUM(CASE WHEN f.TimeBandCode=N'EVENING' THEN f.SlotsBooked END)*100>=SUM(CASE WHEN f.TimeBandCode=N'EVENING' THEN f.SlotsOpen END)*75
  AND SUM(CASE WHEN f.TimeBandCode=N'MORNING' THEN f.SlotsBooked END)*100<=SUM(CASE WHEN f.TimeBandCode=N'MORNING' THEN f.SlotsOpen END)*40 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsAmenityUse(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.living.manager' AND f.AmenityCode=N'study-room';
SELECT N'DsEventsE003Study' CheckName,CASE WHEN SUM(f.Attended)*100<SUM(f.Going)*50 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsEvents(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f JOIN dw.DimProperty p ON p.PublicId=f.PropertyId AND p.PropertyCode=N'E-003'
WHERE u.ExternalSubject=N'demo.living.manager' AND f.KindCode=N'STUDY';
/* DataScope DS12: projects come only through the project grant, and the property functions hold the history. Read only. */
SELECT N'DsProjectsByProjectGrant' CheckName,CASE WHEN x.n=y.n AND x.n>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(SELECT COUNT(*) n FROM app.AppUser u CROSS APPLY sem.fnDsProjects(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.development') x
CROSS JOIN(SELECT COUNT(*) n FROM app.AppUser u CROSS APPLY app.fnAllowedProject(u.AppUserKey,SYSUTCDATETIME()) a JOIN dw.DimProject pr ON pr.ProjectKey=a.ProjectKey AND pr.BaselineStartDate<='2026-12-06'
           WHERE u.ExternalSubject=N'demo.development') y;
SELECT N'DsProjectsNeedAGrant' CheckName,CASE WHEN COUNT(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsMilestones(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.analyst';
SELECT N'DsStaffingHasHistory' CheckName,CASE WHEN COUNT(DISTINCT f.WeekDate)>=78 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsStaffing(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.ceo';
SELECT N'DsIncidentsInScope' CheckName,CASE WHEN COUNT(*)>0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsIncidents(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.ceo';
SELECT N'DsInspectionsAgree' CheckName,CASE WHEN COUNT(*)>0 AND SUM(f.IsPassed)<=SUM(f.IsCompleted) AND SUM(f.IsCompleted+f.IsOverdue)<=COUNT(*) THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS APPLY sem.fnDsInspections(u.AppUserKey,SYSUTCDATETIME(),'2026-12-06') f WHERE u.ExternalSubject=N'demo.ceo';
GO
SET NOEXEC OFF;
GO
