/*
Campus Insights - Mycroft registries seed (Phase M1) (db/seed/13-mycroft.sql)
Run after db/01-schema.sql and seeds 01 to 12, before db/mycroft-capture-sim.sql (which reads the capture allow-list from here). All names and figures are fictional or untuned starting values.
Adds: the four Mycroft permissions and who holds them; the capture allow-list (nine source tables and every captured column, with its sensitivity and purpose, docs/mycroft-plan.md section 4.4); the metric
registry and the datasets each metric depends on (the data-trust gate reads these); the 28 monitors of the plan's Appendix A with their support status and the build part that delivers them;
the first version of the six monitors built first (LEAS-001, OPS-001, LEAS-004, FIN-001, DATA-001, DATA-003): all six are ACTIVE (M3 evaluates LEAS-001 and OPS-001, M6 the other four); what each depends on; and the runtime settings.
No finding, event or notification is created here: the seed state is the baseline (docs/mycroft-plan.md section 6.6).
One atomic transaction. It skips itself when already loaded, so it can be added to an existing database without a reset (a database made before M1 needs the new db/01-schema.sql first).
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'DATA_ADMIN') RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM mycroft.Source)
 BEGIN
  /* Permissions. MYCROFT.READ: see the findings addressed to you (still limited to your own scope). MYCROFT.ADMIN: change what Mycroft watches and how. MYCROFT.SIMULATE: apply a demonstration data change.
     ADMIN.DEMO: reset the demonstration data. The last three belong to the platform administrator domain only. */
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'MYCROFT.READ',N'Read Mycroft findings',N'See the findings Mycroft has addressed to you, with their evidence, inside your own scope.'),
   (N'MYCROFT.ADMIN',N'Administer Mycroft',N'Change what Mycroft watches, its rules, settings and delivery, and pause or resume capture. Platform administrators only.'),
   (N'MYCROFT.SIMULATE',N'Run demonstration data changes',N'Apply one of the simulator''s data changes so the effect can be watched end to end. Platform administrators only.'),
   (N'ADMIN.DEMO',N'Reset the demonstration data',N'Rebuild the demonstration data from inside the application. Platform administrators only.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT v.DomainCode,p.PermissionKey FROM(VALUES(N'EMPLOYEE',N'MYCROFT.READ'),(N'PLATFORM_ADMIN',N'MYCROFT.READ'),(N'PLATFORM_ADMIN',N'MYCROFT.ADMIN'),(N'PLATFORM_ADMIN',N'MYCROFT.SIMULATE'),(N'PLATFORM_ADMIN',N'ADMIN.DEMO'))v(DomainCode,PermissionCode)
  JOIN app.Permission p ON p.PermissionCode=v.PermissionCode;
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'EXECUTIVE',N'COO',N'FINANCE',N'ASSET_MANAGER',N'REGIONAL_MANAGER',N'PROPERTY_MANAGER',N'LEASING_MANAGER',N'ANALYST',N'MARKETING',N'FACILITIES',N'PROCUREMENT',N'DEVELOPMENT',N'LEGAL_RISK') AND p.PermissionCode=N'MYCROFT.READ')
     OR (r.RoleCode=N'DATA_ADMIN' AND p.PermissionCode IN(N'MYCROFT.READ',N'MYCROFT.ADMIN',N'MYCROFT.SIMULATE',N'ADMIN.DEMO'));

  /* The capture allow-list. The simulated capture script (db/mycroft-capture-sim.sql) enables exactly these instances and exactly these columns. A column that can hold free text is refused there. */
  INSERT INTO mycroft.Source(SourceCode,SchemaName,TableName,CaptureInstance,EntityType,EntityCodeColumn,PropertyColumn,Purpose)
  SELECT v.SourceCode,v.SchemaName,v.TableName,v.CaptureInstance,v.EntityType,v.EntityCodeColumn,v.PropertyColumn,v.Purpose FROM(VALUES
  (N'FactApplication',N'dw',N'FactApplication',N'mycroft_FactApplication',N'Application',N'ApplicationCode',N'PropertyKey',N'Application stage and status changes: the stage ageing monitor and its recovery.'),
  (N'ApplicationStageEvent',N'dw',N'FactApplicationStageEvent',N'mycroft_FactApplicationStageEvent',N'Application',NULL,N'PropertyKey',N'Each time an application enters a stage: the clock the stage ageing monitor reads.'),
  (N'LeasingPaceSnapshot',N'dw',N'FactLeasingPaceSnapshot',N'mycroft_FactLeasingPaceSnapshot',N'LeasingPace',NULL,N'PropertyKey',N'Daily leasing pace by property and term: the pace shortfall monitor.'),
  (N'WorkOrder',N'dw',N'FactWorkOrder',N'mycroft_FactWorkOrder',N'WorkOrder',N'PublicId',N'PropertyKey',N'Work order priority and status changes: the critical work order ageing monitor. The free-text summary is never captured.'),
  (N'FinancialTransaction',N'dw',N'FactFinancialTransaction',N'mycroft_FactFinancialTransaction',N'LedgerLine',NULL,N'PropertyKey',N'Ledger lines: actual against budget. The free-text description is never captured.'),
  (N'BudgetLine',N'dw',N'FactBudgetLine',N'mycroft_FactBudgetLine',N'BudgetLine',NULL,N'PropertyKey',N'Approved budget by account and month: the baseline actuals are compared with.'),
  (N'DatasetRefresh',N'ops',N'DatasetRefresh',N'mycroft_DatasetRefresh',N'Dataset',N'DatasetCode',NULL,N'When each dataset last refreshed and whether it is current: freshness and the data-trust gate.'),
  (N'PipelineRun',N'ops',N'PipelineRun',N'mycroft_PipelineRun',N'PipelineRun',N'PipelineCode',NULL,N'Pipeline runs: a finished run says a batch is complete, so cross-table rules wait for it.'),
  (N'DataQualityResult',N'ops',N'DataQualityResult',N'mycroft_DataQualityResult',N'DataQualityResult',NULL,NULL,N'Data-quality rule results: failures qualify the findings that depend on the dataset.')
  )v(SourceCode,SchemaName,TableName,CaptureInstance,EntityType,EntityCodeColumn,PropertyColumn,Purpose);
  INSERT INTO mycroft.SourceColumn(SourceKey,ColumnName,OrdinalPosition,SensitivityCode,PurposeText,DependentRules)
  SELECT s.SourceKey,v.ColumnName,v.OrdinalPosition,v.SensitivityCode,v.PurposeText,v.DependentRules FROM(VALUES
  (N'FactApplication',N'ApplicationCode',1,N'IDENTIFIER',N'Business code that addresses the application outside the server (never the row key).',N'LEAS-001'),
  (N'FactApplication',N'PropertyKey',2,N'IDENTIFIER',N'Internal scope key, resolved to a property for the audience and never sent out.',N'LEAS-001'),
  (N'FactApplication',N'CurrentStageCode',3,N'OPERATIONAL',N'The stage the application is in now.',N'LEAS-001'),
  (N'FactApplication',N'ApplicationStatusCode',4,N'OPERATIONAL',N'Open, decided or withdrawn: a decided application stops ageing.',N'LEAS-001'),
  (N'FactApplication',N'DecisionDateKey',5,N'TIMING',N'When the decision was made.',N'LEAS-001'),
  (N'ApplicationStageEvent',N'ApplicationKey',1,N'IDENTIFIER',N'Internal key of the application, resolved to its business code by the normaliser and never sent out.',N'LEAS-001'),
  (N'ApplicationStageEvent',N'PropertyKey',2,N'IDENTIFIER',N'Internal scope key, resolved to a property for the audience and never sent out.',N'LEAS-001'),
  (N'ApplicationStageEvent',N'LeaseStageKey',3,N'OPERATIONAL',N'The stage entered.',N'LEAS-001'),
  (N'ApplicationStageEvent',N'EventAtUtc',4,N'TIMING',N'When the stage was entered: the start of the stage age.',N'LEAS-001'),
  (N'ApplicationStageEvent',N'OutcomeCode',5,N'OPERATIONAL',N'Outcome recorded with the stage, if any.',N'LEAS-001'),
  (N'LeasingPaceSnapshot',N'PropertyKey',1,N'IDENTIFIER',N'Internal scope key, resolved to a property for the audience and never sent out.',N'LEAS-004'),
  (N'LeasingPaceSnapshot',N'AcademicTermKey',2,N'IDENTIFIER',N'Internal key of the term the pace is for.',N'LEAS-004'),
  (N'LeasingPaceSnapshot',N'SnapshotDateKey',3,N'TIMING',N'The day of the snapshot.',N'LEAS-004'),
  (N'LeasingPaceSnapshot',N'TargetBeds',4,N'OPERATIONAL',N'Beds the property aims to lease.',N'LEAS-004'),
  (N'LeasingPaceSnapshot',N'GrossLeasedBeds',5,N'OPERATIONAL',N'Beds leased before cancellations.',N'LEAS-004'),
  (N'LeasingPaceSnapshot',N'CancelledBeds',6,N'OPERATIONAL',N'Beds cancelled.',N'LEAS-004'),
  (N'LeasingPaceSnapshot',N'NetLeasedBeds',7,N'OPERATIONAL',N'Beds leased after cancellations.',N'LEAS-004'),
  (N'WorkOrder',N'PublicId',1,N'IDENTIFIER',N'Public id that addresses the work order outside the server.',N'OPS-001'),
  (N'WorkOrder',N'PropertyKey',2,N'IDENTIFIER',N'Internal scope key, resolved to a property for the audience and never sent out.',N'OPS-001'),
  (N'WorkOrder',N'PriorityCode',3,N'OPERATIONAL',N'How urgent the work order is.',N'OPS-001'),
  (N'WorkOrder',N'StatusCode',4,N'OPERATIONAL',N'Open, in progress, on hold, completed or cancelled.',N'OPS-001'),
  (N'WorkOrder',N'OpenedDateKey',5,N'TIMING',N'The day it was opened: the start of its age.',N'OPS-001'),
  (N'WorkOrder',N'CompletedDateKey',6,N'TIMING',N'The day it was completed.',N'OPS-001'),
  (N'WorkOrder',N'CategoryCode',7,N'OPERATIONAL',N'The kind of work, for grouping.',N'OPS-001'),
  (N'FinancialTransaction',N'PropertyKey',1,N'IDENTIFIER',N'Internal scope key, resolved to a property for the audience and never sent out.',N'FIN-001'),
  (N'FinancialTransaction',N'AccountKey',2,N'IDENTIFIER',N'Internal key of the ledger account.',N'FIN-001'),
  (N'FinancialTransaction',N'AccountingDateKey',3,N'TIMING',N'The accounting day: which month the line belongs to.',N'FIN-001'),
  (N'FinancialTransaction',N'Amount',4,N'FINANCIAL',N'The line amount.',N'FIN-001'),
  (N'FinancialTransaction',N'CurrencyId',5,N'IDENTIFIER',N'Internal key of the currency.',N'FIN-001'),
  (N'BudgetLine',N'PropertyKey',1,N'IDENTIFIER',N'Internal scope key, resolved to a property for the audience and never sent out.',N'FIN-001'),
  (N'BudgetLine',N'AccountKey',2,N'IDENTIFIER',N'Internal key of the ledger account.',N'FIN-001'),
  (N'BudgetLine',N'PeriodDateKey',3,N'TIMING',N'The month the budget is for.',N'FIN-001'),
  (N'BudgetLine',N'BudgetAmount',4,N'FINANCIAL',N'The budgeted amount.',N'FIN-001'),
  (N'DatasetRefresh',N'DatasetCode',1,N'IDENTIFIER',N'Business code of the dataset.',N'DATA-001'),
  (N'DatasetRefresh',N'LastRefreshAtUtc',2,N'TIMING',N'When the dataset last refreshed.',N'DATA-001'),
  (N'DatasetRefresh',N'NextExpectedAtUtc',3,N'TIMING',N'When the next refresh is due.',N'DATA-001'),
  (N'DatasetRefresh',N'DataStatusCode',4,N'OPERATIONAL',N'Current, stale, partial, uncertified or unavailable.',N'DATA-001'),
  (N'PipelineRun',N'PipelineCode',1,N'IDENTIFIER',N'Business code of the pipeline.',N'FIN-001'),
  (N'PipelineRun',N'StatusCode',2,N'OPERATIONAL',N'Running, succeeded, partial or failed.',N'FIN-001'),
  (N'PipelineRun',N'CompletedAtUtc',3,N'TIMING',N'When the run finished.',N'FIN-001'),
  (N'DataQualityResult',N'DataQualityRuleKey',1,N'IDENTIFIER',N'Internal key of the data-quality rule.',N'DATA-001'),
  (N'DataQualityResult',N'StatusCode',2,N'OPERATIONAL',N'Whether the rule passed.',N'DATA-001'),
  (N'DataQualityResult',N'FailedRecordCount',3,N'OPERATIONAL',N'How many records failed.',N'DATA-001'),
  (N'DataQualityResult',N'EvaluatedAtUtc',4,N'TIMING',N'When the rule was evaluated.',N'DATA-001')
  )v(SourceCode,ColumnName,OrdinalPosition,SensitivityCode,PurposeText,DependentRules)
  JOIN mycroft.Source s ON s.SourceCode=v.SourceCode;

  /* Metrics and the datasets they depend on. */
  INSERT INTO mycroft.Metric(MetricCode,MetricName,DomainCode,UnitCode,OwnerRoleCode,DefinitionText,GuardrailText)
  VALUES
  (N'APPLICATION_STAGE_AGE_HOURS',N'Application stage age',N'LEASING',N'HOURS',N'LEASING_MANAGER',N'Now minus the time the application entered its current stage.',N'Exclude terminal and paused stages.'),
  (N'LEASING_PACE_ATTAINMENT',N'Leasing pace attainment',N'LEASING',N'RATIO',N'LEASING_MANAGER',N'Net leased beds divided by target beds.',N'Target must be positive; compare equal days before term.'),
  (N'LEASING_PACE_GAP_BEDS',N'Leasing pace gap',N'LEASING',N'BEDS',N'LEASING_MANAGER',N'Expected cumulative beds on the target curve less net leased beds.',N'A full time-phased curve may need to be added.'),
  (N'LEASING_STAGE_CONVERSION',N'Leasing stage conversion',N'LEASING',N'RATIO',N'LEASING_MANAGER',N'Cases that reached the next funnel stage within its window over cases whose window has elapsed, as a ratio of sums.',N'Compared with the other properties in the scope, not with an approved range.'),
  (N'TURN_NOT_ON_TRACK_SHARE',N'Turns late or at risk',N'OPERATIONS',N'RATIO',N'FACILITIES',N'Turns on the board that are late (move-in has passed and not ready) or at risk (the remaining stages need more days than are left) over all turns on the board, as a ratio of sums.',N'Compared with the other properties in the scope, not with an approved range; the turn board is a separate record from the readiness rate.'),
  (N'OLD_BACKLOG_SHARE',N'Open work orders over 30 days old',N'OPERATIONS',N'RATIO',N'FACILITIES',N'Open work orders in the oldest age band (more than 30 days open) over all open work orders, as a ratio of sums.',N'Compared with the other properties in the scope, not with an approved range; age is in whole days.'),
  (N'CREW_REWORK_SHARE',N'Campus Crew jobs sent back for rework',N'OPERATIONS',N'RATIO',N'FACILITIES',N'Reviewed Campus Crew jobs the property sent back for rework at least once over reviewed jobs, in the last 90 days, as a ratio of sums.',N'Compared with the other properties in the scope, not with an approved range; counts only, no company or worker is named and it says nothing about whose work was at fault.'),
  (N'CREW_MEASURE_GAP',N'Campus Crew measure against the scope',N'OPERATIONS',N'POINTS',N'FACILITIES',N'A property''s value of one Campus Crew measure (acceptance time, decline rate, first-time fix, late finish, evidence completeness, document expiry) less the same ratio of sums across the properties in the scope, in points (hours for acceptance time).',N'Compared with the other properties in the scope, not with an approved range; counts and hours only, no company or worker is named and it says nothing about whose work was at fault.'),
  (N'WORK_ORDER_OPEN_AGE_DAYS',N'Work order open age',N'OPERATIONS',N'DAYS',N'FACILITIES',N'As-of date minus the opened date, for work orders not finished.',N'Date grain until the data holds a time.'),
  (N'BUDGET_VARIANCE',N'Budget variance',N'FINANCE',N'CURRENCY',N'FINANCE',N'Actual minus approved budget, by account, property and month.',N'Favourable or not depends on the account class.'),
  (N'PEER_LEASED_GAP_POINTS',N'Leased occupancy below similar properties',N'OCCUPANCY',N'POINTS',N'ASSET_MANAGER',N'Leased beds over rentable beds of a property less the same ratio summed across the other properties in its region and rentable-bed band, in points.',N'Similar means the same region and bed-count band only (untuned bands); at least two peers with a snapshot.'),
  (N'NOI_BUDGET_VARIANCE_PCT',N'NOI shortfall against budget',N'FINANCE',N'RATIO',N'FINANCE',N'Budget NOI less actual NOI for the month over budget NOI, as a ratio of sums, on the approved account mapping.',N'Last complete month; provisional until it is closed.'),
  (N'BUDGET_VARIANCE_PCT',N'Budget variance percent',N'FINANCE',N'PERCENT',N'FINANCE',N'Variance divided by the absolute budget.',N'Guard a zero or immaterial budget.'),
  (N'DATASET_FRESHNESS_AGE',N'Dataset freshness age',N'DATA',N'HOURS',N'DATA_ADMIN',N'Now minus the last successful refresh.',N'Each dataset has its own schedule.'),
  (N'DATA_QUALITY_FAILURE_COUNT',N'Data-quality failures',N'DATA',N'COUNT',N'DATA_ADMIN',N'Failed records and failed rules per dataset and run.',N'Rules and records are counted apart.'),
  (N'CDC_CAPTURE_LAG_SECONDS',N'Capture lag',N'PLATFORM',N'SECONDS',N'DATA_ADMIN',N'Time the oldest unread change has waited, from the capture provider.',N'Read with the agent state.'),
  (N'MYCROFT_EVENT_BACKLOG_AGE',N'Event backlog age',N'PLATFORM',N'SECONDS',N'DATA_ADMIN',N'Now minus the oldest accepted event not yet processed.',N'Split by source.');
  INSERT INTO mycroft.MetricDataset(MetricKey,DatasetCode)
  SELECT m.MetricKey,v.DatasetCode FROM(VALUES
  (N'APPLICATION_STAGE_AGE_HOURS',N'LEASING_FUNNEL'),
  (N'LEASING_PACE_ATTAINMENT',N'LEASING'),
  (N'LEASING_PACE_GAP_BEDS',N'LEASING'),
  (N'LEASING_STAGE_CONVERSION',N'LEASING_FUNNEL'),
  (N'WORK_ORDER_OPEN_AGE_DAYS',N'FACILITIES'),
  (N'OLD_BACKLOG_SHARE',N'FACILITIES'),
  (N'BUDGET_VARIANCE',N'FINANCIAL_ACTUALS'),
  (N'BUDGET_VARIANCE',N'BUDGET_FORECAST'),
  (N'BUDGET_VARIANCE_PCT',N'FINANCIAL_ACTUALS'),
  (N'BUDGET_VARIANCE_PCT',N'BUDGET_FORECAST'),
  (N'NOI_BUDGET_VARIANCE_PCT',N'FINANCIAL_ACTUALS'),
  (N'NOI_BUDGET_VARIANCE_PCT',N'BUDGET_FORECAST'),
  (N'PEER_LEASED_GAP_POINTS',N'INVENTORY')
  )v(MetricCode,DatasetCode)
  JOIN mycroft.Metric m ON m.MetricCode=v.MetricCode;

  /* The 28 monitors. Rules marked PARTIAL say what they cannot see. Version 1 of the first six is a DRAFT with untuned starting values. */
  INSERT INTO mycroft.MonitorRule(RuleCode,RuleName,FamilyCode,MonitorStatusCode,OwnerRoleCode,BuildPart,Limitation)
  VALUES
  (N'LEAS-001',N'Application stage aging',N'LEASING',N'SUPPORTED',N'LEASING_MANAGER',N'M3',N'The stage service levels are new configuration (untuned).'),
  (N'LEAS-002',N'Stage loop and rework',N'LEASING',N'SUPPORTED',N'LEASING_MANAGER',N'M11',NULL),
  (N'LEAS-003',N'Approved application to lease hand-off delay',N'LEASING',N'PARTIAL',N'LEASING_MANAGER',N'M11',N'Needs the link from application to prospect to lease.'),
  (N'LEAS-004',N'Leasing pace shortfall',N'LEASING',N'SUPPORTED',N'LEASING_MANAGER',N'M6',NULL),
  (N'LEAS-005',N'Cancellation spike',N'LEASING',N'SUPPORTED',N'LEASING_MANAGER',N'M11',NULL),
  (N'LEAS-006',N'Renewal offer coverage',N'LEASING',N'SUPPORTED',N'LEASING_MANAGER',N'M11',N'Aggregate counts only.'),
  (N'LEAS-007',N'Concession pressure',N'LEASING',N'SUPPORTED',N'LEASING_MANAGER',N'M11',NULL),
  (N'LEAS-008',N'Lead to application conversion behind peers',N'LEASING',N'SUPPORTED',N'LEASING_MANAGER',N'C8a',N'Compared with the other properties in the scope, not with an approved range (untuned).'),
  (N'LEAS-009',N'Application to lease conversion behind peers',N'LEASING',N'SUPPORTED',N'LEASING_MANAGER',N'C8a',N'Compared with the other properties in the scope, not with an approved range (untuned).'),
  (N'FIN-001',N'Actual versus budget variance',N'FINANCE',N'SUPPORTED',N'FINANCE',N'M6',NULL),
  (N'FIN-002',N'Expense run rate',N'FINANCE',N'SUPPORTED',N'FINANCE',N'M11',N'Provisional until the month is closed.'),
  (N'FIN-003',N'NOI behind budget',N'FINANCE',N'SUPPORTED',N'FINANCE',N'C8d',N'Last complete month against the approved budget, property by property (untuned); provisional until the month is closed.'),
  (N'FIN-004',N'Forecast drift and bias',N'FINANCE',N'SUPPORTED',N'FINANCE',N'M11',NULL),
  (N'FIN-005',N'Receivables aging',N'FINANCE',N'SUPPORTED',N'FINANCE',N'M11',NULL),
  (N'FIN-006',N'Cash application backlog',N'FINANCE',N'PARTIAL',N'FINANCE',N'M14',N'Only applied cash is recorded, so the backlog is inferred.'),
  (N'OPS-001',N'Critical work order aging',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'M3',N'Work order age is by day: the data has no opened-at time.'),
  (N'OPS-002',N'Repeat work order recurrence',N'OPERATIONS',N'PARTIAL',N'FACILITIES',N'M11',N'Category and unit are a proxy for the same fault, and the finding says so.'),
  (N'OPS-003',N'Unit turn readiness',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'C8b',N'Compared with the other properties in the scope, not with an approved range (untuned); reads the turn board, which is not a captured source.'),
  (N'OCC-006',N'Leased occupancy below similar properties',N'OCCUPANCY',N'SUPPORTED',N'ASSET_MANAGER',N'C8g',N'Compared with the other properties in the same region and rentable-bed band, not with an approved range (untuned); a property needs at least two similar properties with a snapshot.'),
  (N'OPS-005',N'Maintenance backlog older than peers',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'C8c',N'Compared with the other properties in the scope, not with an approved range (untuned); age is in whole days because the data holds no opened-at time.'),
  (N'OPS-006',N'Campus Crew rework above peers',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'CRW6b',N'Compared with the other properties in the scope, not with an approved range (untuned); reads the crew review records, which are not a captured source; counts only.'),
  (N'OPS-007',N'Campus Crew acceptance slower than peers',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'CRW6c',N'Compared with the other properties in the scope, not with an approved range (untuned); reads the crew job, review and document records, which are not a captured source; counts and hours only.'),
  (N'OPS-008',N'Campus Crew declines above peers',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'CRW6c',N'Compared with the other properties in the scope, not with an approved range (untuned); reads the crew job, review and document records, which are not a captured source; counts and hours only.'),
  (N'OPS-009',N'Campus Crew first-time fix below peers',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'CRW6c',N'Compared with the other properties in the scope, not with an approved range (untuned); reads the crew job, review and document records, which are not a captured source; counts and hours only.'),
  (N'OPS-010',N'Campus Crew late finishes above peers',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'CRW6c',N'Compared with the other properties in the scope, not with an approved range (untuned); reads the crew job, review and document records, which are not a captured source; counts and hours only.'),
  (N'OPS-011',N'Campus Crew evidence completeness below peers',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'CRW6c',N'Compared with the other properties in the scope, not with an approved range (untuned); reads the crew job, review and document records, which are not a captured source; counts and hours only.'),
  (N'OPS-012',N'Campus Crew document expiry above peers',N'OPERATIONS',N'SUPPORTED',N'FACILITIES',N'CRW6c',N'Compared with the other properties in the scope, not with an approved range (untuned); reads the crew job, review and document records, which are not a captured source; counts and hours only.'),
  (N'OPS-004',N'Ready inventory against demand',N'OPERATIONS',N'PARTIAL',N'FACILITIES',N'M11',N'Demand is the pace, not named applicants.'),
  (N'CAP-001',N'Project milestone slippage',N'CAPITAL',N'SUPPORTED',N'DEVELOPMENT',N'M14',NULL),
  (N'CAP-002',N'Capital cost exposure',N'CAPITAL',N'PARTIAL',N'DEVELOPMENT',N'M14',N'Cost statuses only.'),
  (N'MKT-001',N'Marketing spend to funnel',N'MARKETING',N'PARTIAL',N'MARKETING',N'M14',N'First-source attribution.'),
  (N'VEND-001',N'Vendor concentration',N'VENDOR',N'PARTIAL',N'PROCUREMENT',N'M14',N'Spend is the actual cost of completed work orders.'),
  (N'PART-001',N'Partnership obligation due and evidence',N'PARTNERSHIP',N'SUPPORTED',N'UNIVERSITY_PARTNERSHIP',N'M14',NULL),
  (N'EXEC-001',N'Cross-domain risk concentration',N'EXECUTIVE',N'SUPPORTED',N'COO',N'M11',N'Derived from findings.'),
  (N'ACT-001',N'Important action overdue',N'ACTIONS',N'SUPPORTED',N'COO',N'M11',N'Overlaps the existing overdue-action escalation; the two are coordinated.'),
  (N'DATA-001',N'Dataset freshness',N'DATA',N'SUPPORTED',N'DATA_ADMIN',N'M6',NULL),
  (N'DATA-002',N'Critical data-quality failure',N'DATA',N'SUPPORTED',N'DATA_ADMIN',N'M11',NULL),
  (N'DATA-003',N'Capture lag or stall',N'DATA',N'SUPPORTED',N'DATA_ADMIN',N'M6',N'Read from the capture provider health.'),
  (N'DATA-004',N'Checkpoint or retention gap',N'DATA',N'SUPPORTED',N'DATA_ADMIN',N'M14',N'Retention is simulated.'),
  (N'AUTH-001',N'Unexpected role or scope expansion',N'ACCESS',N'SUPPORTED',N'DATA_ADMIN',N'M14',N'Read from roles, grants and the audit trail.');
  INSERT INTO mycroft.MonitorRuleVersion(MonitorRuleKey,VersionNumber,EvaluatorCode,EvaluationModeCode,TrustPolicyCode,ParametersJson,AudiencePolicyJson)
  SELECT r.MonitorRuleKey,1,v.EvaluatorCode,v.EvaluationModeCode,v.TrustPolicyCode,v.ParametersJson,v.AudiencePolicyJson FROM(VALUES
  (N'LEAS-001',N'LEAS001_STAGE_AGING',N'MICRO_BATCH',N'QUALIFY',N'{"untuned":true,"stageSlaHours":{"APPLICATION_STARTED":72,"APPLICATION_SUBMITTED":48,"APPROVED":48,"LEASE_OFFERED":72},"severityAtMultipleOfSla":{"MODERATE":1,"HIGH":2,"CRITICAL":4},"recoveryObservations":2,"terminalStages":["EXECUTED","WITHDRAWN"],"closedStatuses":["WITHDRAWN","DECLINED","DENIED","CANCELLED","EXECUTED"]}',N'{"policies":[{"roles":["PROPERTY_MANAGER","LEASING_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-001',N'OPS001_CRITICAL_WORK_ORDER',N'MICRO_BATCH',N'QUALIFY',N'{"untuned":true,"priorities":["CRITICAL","HIGH"],"openAgeDays":{"CRITICAL":{"MODERATE":1,"HIGH":2,"CRITICAL":4},"HIGH":{"MODERATE":3,"HIGH":6,"CRITICAL":10}},"openStatuses":["OPEN","IN_PROGRESS","ON_HOLD"],"recoveryObservations":1}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'LEAS-004',N'LEAS004_PACE_SHORTFALL',N'MICRO_BATCH',N'QUALIFY',N'{"untuned":true,"gapBeds":{"MODERATE":10,"HIGH":25,"CRITICAL":50},"minimumTargetBeds":20,"recoveryObservations":2,"compare":"EQUAL_DAYS_BEFORE_TERM"}',N'{"policies":[{"roles":["LEASING_MANAGER","PROPERTY_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER","ASSET_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO","EXECUTIVE"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'LEAS-008',N'LEAS008_STAGE_CONVERSION',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"stage":"LEAD_TO_APPLICATION","pointsBehind":{"MODERATE":10,"HIGH":20,"CRITICAL":30},"minimumEligible":30,"recoveryObservations":2}',N'{"policies":[{"roles":["LEASING_MANAGER","PROPERTY_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-003',N'OPS003_TURN_READINESS',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"pointsAbove":{"MODERATE":15,"HIGH":25,"CRITICAL":40},"minimumTurns":10,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OCC-006',N'OCC006_PEER_OUTLIER',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"pointsBelow":{"MODERATE":5,"HIGH":10,"CRITICAL":15},"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","REGIONAL_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["ASSET_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-005',N'OPS005_BACKLOG_AGE',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"pointsAbove":{"MODERATE":10,"HIGH":20,"CRITICAL":30},"minimumOpen":20,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-006',N'OPS006_CREW_REWORK',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"pointsAbove":{"MODERATE":15,"HIGH":25,"CRITICAL":40},"minimumReviewed":8,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-007',N'OPS007_CREW_MEASURE',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"gap":{"MODERATE":6,"HIGH":12,"CRITICAL":24},"minimum":8,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-008',N'OPS007_CREW_MEASURE',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"gap":{"MODERATE":15,"HIGH":25,"CRITICAL":40},"minimum":10,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-009',N'OPS007_CREW_MEASURE',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"gap":{"MODERATE":15,"HIGH":25,"CRITICAL":40},"minimum":8,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-010',N'OPS007_CREW_MEASURE',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"gap":{"MODERATE":15,"HIGH":25,"CRITICAL":40},"minimum":8,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-011',N'OPS007_CREW_MEASURE',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"gap":{"MODERATE":15,"HIGH":25,"CRITICAL":40},"minimum":8,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'OPS-012',N'OPS007_CREW_MEASURE',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"gap":{"MODERATE":15,"HIGH":25,"CRITICAL":40},"minimum":6,"recoveryObservations":2}',N'{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'LEAS-009',N'LEAS008_STAGE_CONVERSION',N'SCHEDULED',N'QUALIFY',N'{"untuned":true,"stage":"APPLICATION_TO_LEASE","pointsBehind":{"MODERATE":10,"HIGH":20,"CRITICAL":30},"minimumEligible":30,"recoveryObservations":2}',N'{"policies":[{"roles":["LEASING_MANAGER","PROPERTY_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'FIN-001',N'FIN001_BUDGET_VARIANCE',N'BATCH_COMPLETE',N'QUALIFY',N'{"untuned":true,"variancePct":{"MODERATE":0.05,"HIGH":0.1,"CRITICAL":0.2},"materialityAmount":25000,"minimumBudget":50000,"evaluateAt":"BATCH_COMPLETE","closedPeriodRequired":false,"recoveryObservations":2}',N'{"policies":[{"roles":["FINANCE","ASSET_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"FINANCE_VARIANCE"},{"roles":["REGIONAL_MANAGER","PROPERTY_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"PROPERTY_ACTION"},{"roles":["EXECUTIVE"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'FIN-003',N'FIN003_NOI_BEHIND_BUDGET',N'BATCH_COMPLETE',N'QUALIFY',N'{"untuned":true,"shortfallPct":{"MODERATE":0.05,"HIGH":0.1,"CRITICAL":0.2},"materialityAmount":25000,"minimumBudgetNoi":50000,"recoveryObservations":2}',N'{"policies":[{"roles":["FINANCE","ASSET_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"FINANCE_VARIANCE"},{"roles":["REGIONAL_MANAGER","PROPERTY_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"PROPERTY_ACTION"},{"roles":["EXECUTIVE"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}'),
  (N'DATA-001',N'DATA001_FRESHNESS',N'SCHEDULED',N'SUPPRESS',N'{"untuned":true,"hoursPastExpected":{"LOW":0,"MODERATE":6,"HIGH":24,"CRITICAL":72},"recoveryObservations":1}',N'{"policies":[{"roles":["DATA_ADMIN"],"class":"OWNER","minimumSeverity":"LOW","view":"DATA_OWNER"},{"roles":["ANALYST","FINANCE"],"class":"INFORM","minimumSeverity":"MODERATE","view":"DATA_TRUST"}]}'),
  (N'DATA-003',N'DATA003_CAPTURE_LAG',N'SCHEDULED',N'SUPPRESS',N'{"untuned":true,"lagSeconds":{"LOW":10,"MODERATE":30,"HIGH":120,"CRITICAL":600},"stallSeconds":300,"recoveryObservations":2}',N'{"policies":[{"roles":["DATA_ADMIN"],"class":"OWNER","minimumSeverity":"LOW","view":"DATA_OWNER"}]}')
  )v(RuleCode,EvaluatorCode,EvaluationModeCode,TrustPolicyCode,ParametersJson,AudiencePolicyJson)
  JOIN mycroft.MonitorRule r ON r.RuleCode=v.RuleCode;
  UPDATE mycroft.MonitorRule SET CurrentVersionNumber=1 WHERE RuleCode IN(N'LEAS-001',N'OPS-001',N'LEAS-004',N'LEAS-008',N'LEAS-009',N'OPS-003',N'OPS-005',N'OPS-006',N'OPS-007',N'OPS-008',N'OPS-009',N'OPS-010',N'OPS-011',N'OPS-012',N'OCC-006',N'FIN-001',N'FIN-003',N'DATA-001',N'DATA-003');
  /* M3 and M6: the six rules the engine evaluates are active (LEAS-001, OPS-001 in M3; LEAS-004, FIN-001, DATA-001, DATA-003 in M6). A rule is evaluated only when the rule and its current version are both ACTIVE (DapperMycroftRuleStore.ActiveVersionsAsync). */
  UPDATE mycroft.MonitorRule SET StateCode=N'ACTIVE' WHERE RuleCode IN(N'LEAS-001',N'OPS-001',N'LEAS-004',N'LEAS-008',N'LEAS-009',N'OPS-003',N'OPS-005',N'OPS-006',N'OPS-007',N'OPS-008',N'OPS-009',N'OPS-010',N'OPS-011',N'OPS-012',N'OCC-006',N'FIN-001',N'FIN-003',N'DATA-001',N'DATA-003');
  UPDATE v SET StateCode=N'ACTIVE' FROM mycroft.MonitorRuleVersion v JOIN mycroft.MonitorRule r ON r.MonitorRuleKey=v.MonitorRuleKey WHERE r.RuleCode IN(N'LEAS-001',N'OPS-001',N'LEAS-004',N'LEAS-008',N'LEAS-009',N'OPS-003',N'OPS-005',N'OPS-006',N'OPS-007',N'OPS-008',N'OPS-009',N'OPS-010',N'OPS-011',N'OPS-012',N'OCC-006',N'FIN-001',N'FIN-003',N'DATA-001',N'DATA-003') AND v.VersionNumber=1;
  INSERT INTO mycroft.MonitorRuleDependency(MonitorRuleKey,SourceKey,ColumnName,ModeCode)
  SELECT r.MonitorRuleKey,s.SourceKey,v.ColumnName,v.ModeCode FROM(VALUES
  (N'LEAS-001',N'FactApplication',N'CurrentStageCode',N'IMMEDIATE'),
  (N'LEAS-001',N'FactApplication',N'ApplicationStatusCode',N'IMMEDIATE'),
  (N'LEAS-001',N'ApplicationStageEvent',NULL,N'MICRO_BATCH'),
  (N'OPS-001',N'WorkOrder',N'PriorityCode',N'MICRO_BATCH'),
  (N'OPS-001',N'WorkOrder',N'StatusCode',N'MICRO_BATCH'),
  (N'OPS-001',N'WorkOrder',N'CompletedDateKey',N'MICRO_BATCH'),
  (N'OPS-005',N'WorkOrder',N'StatusCode',N'MICRO_BATCH'),
  (N'OPS-005',N'WorkOrder',N'CompletedDateKey',N'MICRO_BATCH'),
  (N'LEAS-004',N'LeasingPaceSnapshot',NULL,N'MICRO_BATCH'),
  (N'LEAS-008',N'FactApplication',N'CurrentStageCode',N'MICRO_BATCH'),
  (N'LEAS-009',N'FactApplication',N'CurrentStageCode',N'MICRO_BATCH'),
  (N'FIN-001',N'FinancialTransaction',NULL,N'BATCH_COMPLETE'),
  (N'FIN-001',N'BudgetLine',NULL,N'BATCH_COMPLETE'),
  (N'FIN-001',N'PipelineRun',N'StatusCode',N'BATCH_COMPLETE'),
  (N'FIN-003',N'FinancialTransaction',NULL,N'BATCH_COMPLETE'),
  (N'FIN-003',N'BudgetLine',NULL,N'BATCH_COMPLETE'),
  (N'DATA-001',N'DatasetRefresh',NULL,N'IMMEDIATE'),
  (N'DATA-001',N'DataQualityResult',NULL,N'MICRO_BATCH')
  )v(RuleCode,SourceCode,ColumnName,ModeCode)
  JOIN mycroft.MonitorRule r ON r.RuleCode=v.RuleCode JOIN mycroft.Source s ON s.SourceCode=v.SourceCode;

  /* Phase 27 C4: the leasing pace chart (LEA-012) shows the findings of the pace shortfall monitor (LEAS-004). Add a row only when the chart and the monitor measure the same thing. */
  INSERT INTO mycroft.ChartFindingLink(MetricCode,MonitorRuleKey)
  SELECT v.MetricCode,r.MonitorRuleKey FROM(VALUES (N'LEA-012',N'LEAS-004'),(N'LEA-004',N'LEAS-008'),(N'LEA-005',N'LEAS-009'),(N'OCC-010',N'OPS-003'),(N'MNT-002',N'OPS-005'),(N'CRW-004',N'OPS-006'),(N'OCC-004',N'OCC-006'),(N'FIN-007',N'FIN-003'))v(MetricCode,RuleCode) JOIN mycroft.MonitorRule r ON r.RuleCode=v.RuleCode;

  INSERT INTO mycroft.Setting(SettingCode,ValueText,ValueTypeCode,DescriptionText)
  VALUES
  (N'Mycroft.Enabled',N'true',N'BOOL',N'Master switch for the Mycroft workers.'),
  (N'Capture.PollMs',N'2000',N'MS',N'How often the capture worker reads the provider (the demonstration value; production is 5 to 15 seconds).'),
  (N'Capture.AgentTickMs',N'1500',N'MS',N'How often the simulated capture agent advances its watermark.'),
  (N'Capture.RetentionMinutes',N'4320',N'MINUTES',N'How long captured changes are kept before the cleanup job removes them.'),
  (N'Planner.CoalesceMs',N'2000',N'MS',N'How long the planner waits to merge changes to the same rule and entity into one evaluation.'),
  (N'Scheduler.AgingScanMinutes',N'0.5',N'MINUTES',N'How often ageing monitors are evaluated without a change (production is 15 minutes).'),
  (N'Finding.RecurrenceWindowHours',N'72',N'INT',N'A breach this soon after recovery reopens the finding instead of opening a new one.'),
  (N'Ai.Enabled',N'true',N'BOOL',N'Whether Winston may write finding narratives; off means template text.'),
  (N'Ai.DailyTokens',N'400000',N'INT',N'Daily token ceiling for Mycroft, separate from Winston.'),
  (N'Janitor.EventRetentionDays',N'14',N'INT',N'How long processed events are kept.');
 END

 PRINT 'Campus Insights Mycroft registries seed (M1) done.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 13-mycroft.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
