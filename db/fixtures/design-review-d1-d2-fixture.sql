/*
Campus Insights - fixture for the SQL design review parts D1 and D2 (docs/sql-design-review.md; docs/kpi-fixtures.md section 67).
Read only: it changes nothing. Run it inside the CampusInsights database after db/01-schema.sql and the seed. Every row should say PASS.
It holds a copy of the logic these functions had BEFORE the change and compares it with the functions as they are now:
  - app.fnAllowedProperty for every user at three moments (now, mid-2026, and the start of 2026), in both directions, and for duplicate rows;
  - sem.fnFinanceActuals over the whole range and over a range that starts and ends mid-month;
  - sem.fnWorkOrderBacklog at three as-of dates.
Last, it checks the database-side rules added in the same review (five CHECK constraints) and that the API login has no schema-wide EXECUTE on mycroft.
A FAIL means the rewrite changed a result: do not use the new function until the difference is explained.
*/
SET NOCOUNT ON;
GO
DECLARE @Moments TABLE(AsOfUtc DATETIME2(3) NOT NULL);
INSERT INTO @Moments VALUES(SYSUTCDATETIME()),('2026-06-15T12:00:00'),('2026-01-01T00:00:00');

/* ---- app.fnAllowedProperty: old logic, one query per user and moment ---- */
SELECT N'ScopeFunction.'+u.ExternalSubject+N'.'+CONVERT(NVARCHAR(10),mo.AsOfUtc,23) CheckName,
       CONVERT(bigint,x.Missing+x.Extra+x.Dupes) ActualValue,CONVERT(bigint,0) ExpectedValue,
       CASE WHEN x.Missing+x.Extra+x.Dupes=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM app.AppUser u CROSS JOIN @Moments mo
CROSS APPLY(SELECT
 (SELECT COUNT(*) FROM(
    SELECT p.PropertyKey FROM dw.DimProperty p WHERE EXISTS(
      SELECT 1 FROM app.UserScopeGrant g
      WHERE g.AppUserKey=u.AppUserKey AND g.GrantTypeCode=N'ALLOW' AND g.EffectiveStartUtc<=mo.AsOfUtc AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc>mo.AsOfUtc)
        AND (g.RegionKey=p.RegionKey OR g.PropertyKey=p.PropertyKey
          OR EXISTS(SELECT 1 FROM dw.BridgePropertyManagement m WHERE m.PropertyKey=p.PropertyKey AND m.OrganizationKey=g.OrganizationKey
                    AND m.EffectiveStartDate<=CAST(mo.AsOfUtc AS DATE) AND (m.EffectiveEndDate IS NULL OR m.EffectiveEndDate>CAST(mo.AsOfUtc AS DATE)))
          OR EXISTS(SELECT 1 FROM dw.BridgePropertyOwnership o WHERE o.PropertyKey=p.PropertyKey AND o.OwnershipVehicleKey=g.OwnershipVehicleKey
                    AND o.EffectiveStartDate<=CAST(mo.AsOfUtc AS DATE) AND (o.EffectiveEndDate IS NULL OR o.EffectiveEndDate>CAST(mo.AsOfUtc AS DATE)))
          OR EXISTS(SELECT 1 FROM dw.DimProject pr WHERE pr.PropertyKey=p.PropertyKey AND pr.ProjectKey=g.ProjectKey)
          OR EXISTS(SELECT 1 FROM dw.FactPartnershipAgreement a WHERE a.PropertyKey=p.PropertyKey AND a.PartnershipAgreementKey=g.PartnershipAgreementKey)))
      AND NOT EXISTS(SELECT 1 FROM app.UserScopeGrant d
        WHERE d.AppUserKey=u.AppUserKey AND d.GrantTypeCode=N'DENY' AND d.EffectiveStartUtc<=mo.AsOfUtc AND (d.EffectiveEndUtc IS NULL OR d.EffectiveEndUtc>mo.AsOfUtc)
          AND (d.RegionKey=p.RegionKey OR d.PropertyKey=p.PropertyKey))
    EXCEPT SELECT PropertyKey FROM app.fnAllowedProperty(u.AppUserKey,mo.AsOfUtc))q) Missing,
 (SELECT COUNT(*) FROM(
    SELECT PropertyKey FROM app.fnAllowedProperty(u.AppUserKey,mo.AsOfUtc)
    EXCEPT
    SELECT p.PropertyKey FROM dw.DimProperty p WHERE EXISTS(
      SELECT 1 FROM app.UserScopeGrant g
      WHERE g.AppUserKey=u.AppUserKey AND g.GrantTypeCode=N'ALLOW' AND g.EffectiveStartUtc<=mo.AsOfUtc AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc>mo.AsOfUtc)
        AND (g.RegionKey=p.RegionKey OR g.PropertyKey=p.PropertyKey
          OR EXISTS(SELECT 1 FROM dw.BridgePropertyManagement m WHERE m.PropertyKey=p.PropertyKey AND m.OrganizationKey=g.OrganizationKey
                    AND m.EffectiveStartDate<=CAST(mo.AsOfUtc AS DATE) AND (m.EffectiveEndDate IS NULL OR m.EffectiveEndDate>CAST(mo.AsOfUtc AS DATE)))
          OR EXISTS(SELECT 1 FROM dw.BridgePropertyOwnership o WHERE o.PropertyKey=p.PropertyKey AND o.OwnershipVehicleKey=g.OwnershipVehicleKey
                    AND o.EffectiveStartDate<=CAST(mo.AsOfUtc AS DATE) AND (o.EffectiveEndDate IS NULL OR o.EffectiveEndDate>CAST(mo.AsOfUtc AS DATE)))
          OR EXISTS(SELECT 1 FROM dw.DimProject pr WHERE pr.PropertyKey=p.PropertyKey AND pr.ProjectKey=g.ProjectKey)
          OR EXISTS(SELECT 1 FROM dw.FactPartnershipAgreement a WHERE a.PropertyKey=p.PropertyKey AND a.PartnershipAgreementKey=g.PartnershipAgreementKey)))
      AND NOT EXISTS(SELECT 1 FROM app.UserScopeGrant d
        WHERE d.AppUserKey=u.AppUserKey AND d.GrantTypeCode=N'DENY' AND d.EffectiveStartUtc<=mo.AsOfUtc AND (d.EffectiveEndUtc IS NULL OR d.EffectiveEndUtc>mo.AsOfUtc)
          AND (d.RegionKey=p.RegionKey OR d.PropertyKey=p.PropertyKey)))q) Extra,
 (SELECT COUNT(*)-COUNT(DISTINCT PropertyKey) FROM app.fnAllowedProperty(u.AppUserKey,mo.AsOfUtc)) Dupes)x
ORDER BY u.ExternalSubject,mo.AsOfUtc;
GO

/* ---- sem.fnFinanceActuals: old logic against the function, two ranges ---- */
DECLARE @R TABLE(F DATE,T DATE);
INSERT INTO @R VALUES('2024-01-01','2026-12-01'),('2025-03-15','2025-09-20');
SELECT N'FinanceActuals.'+CONVERT(NVARCHAR(10),r.F,23)+N'..'+CONVERT(NVARCHAR(10),r.T,23) CheckName,
       CONVERT(bigint,x.Missing+x.Extra) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN x.Missing+x.Extra=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM @R r
CROSS APPLY(SELECT
 (SELECT COUNT(*) FROM(
   SELECT ft.PropertyKey,d.MonthStartDate,a.AccountCode,a.AccountName,COALESCE(m.NoiClassCode,N'UNMAPPED') NoiClassCode,COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode) CategoryCode,
          COALESCE(m.IsControllable,a.IsControllable) IsControllable,cur.CurrencyCode,SUM(ft.Amount) Amount
   FROM dw.FactFinancialTransaction ft JOIN dw.DimDate d ON d.DateKey=ft.AccountingDateKey JOIN dw.DimAccount a ON a.AccountKey=ft.AccountKey JOIN ref.Currency cur ON cur.CurrencyId=ft.CurrencyId
   OUTER APPLY(SELECT TOP(1) am.NoiClassCode,am.ReportingCategoryCode,am.IsControllable FROM dw.AccountMapping am
               WHERE am.AccountKey=ft.AccountKey AND am.ApprovalStatusCode=N'APPROVED' AND am.EffectiveStartDate<=d.MonthStartDate
                 AND (am.EffectiveEndDate IS NULL OR am.EffectiveEndDate>=d.MonthStartDate) ORDER BY am.EffectiveStartDate DESC)m
   WHERE d.MonthStartDate BETWEEN r.F AND r.T
   GROUP BY ft.PropertyKey,d.MonthStartDate,a.AccountCode,a.AccountName,COALESCE(m.NoiClassCode,N'UNMAPPED'),COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode),COALESCE(m.IsControllable,a.IsControllable),cur.CurrencyCode
   EXCEPT SELECT PropertyKey,MonthStartDate,AccountCode,AccountName,NoiClassCode,CategoryCode,IsControllable,CurrencyCode,Amount FROM sem.fnFinanceActuals(r.F,r.T))q) Missing,
 (SELECT COUNT(*) FROM(
   SELECT PropertyKey,MonthStartDate,AccountCode,AccountName,NoiClassCode,CategoryCode,IsControllable,CurrencyCode,Amount FROM sem.fnFinanceActuals(r.F,r.T)
   EXCEPT
   SELECT ft.PropertyKey,d.MonthStartDate,a.AccountCode,a.AccountName,COALESCE(m.NoiClassCode,N'UNMAPPED'),COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode),
          COALESCE(m.IsControllable,a.IsControllable),cur.CurrencyCode,SUM(ft.Amount)
   FROM dw.FactFinancialTransaction ft JOIN dw.DimDate d ON d.DateKey=ft.AccountingDateKey JOIN dw.DimAccount a ON a.AccountKey=ft.AccountKey JOIN ref.Currency cur ON cur.CurrencyId=ft.CurrencyId
   OUTER APPLY(SELECT TOP(1) am.NoiClassCode,am.ReportingCategoryCode,am.IsControllable FROM dw.AccountMapping am
               WHERE am.AccountKey=ft.AccountKey AND am.ApprovalStatusCode=N'APPROVED' AND am.EffectiveStartDate<=d.MonthStartDate
                 AND (am.EffectiveEndDate IS NULL OR am.EffectiveEndDate>=d.MonthStartDate) ORDER BY am.EffectiveStartDate DESC)m
   WHERE d.MonthStartDate BETWEEN r.F AND r.T
   GROUP BY ft.PropertyKey,d.MonthStartDate,a.AccountCode,a.AccountName,COALESCE(m.NoiClassCode,N'UNMAPPED'),COALESCE(m.ReportingCategoryCode,a.AccountCategoryCode),COALESCE(m.IsControllable,a.IsControllable),cur.CurrencyCode)q) Extra)x;
GO

/* ---- sem.fnWorkOrderBacklog: old logic against the function, three as-of dates ---- */
DECLARE @D TABLE(AsOf DATE);
INSERT INTO @D VALUES('2026-12-15'),('2026-06-30'),('2025-12-31');
SELECT N'WorkOrderBacklog.'+CONVERT(NVARCHAR(10),dd.AsOf,23) CheckName,
       CONVERT(bigint,x.Missing+x.Extra) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN x.Missing+x.Extra=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM @D dd
CROSS APPLY(SELECT
 (SELECT COUNT(*) FROM(
   SELECT w.PropertyKey,w.PriorityCode,COUNT(*) OpenCount,SUM(a.AgeDays) TotalAgeDays,
          SUM(CASE WHEN a.AgeDays>CASE w.PriorityCode WHEN N'CRITICAL' THEN 3 WHEN N'HIGH' THEN 7 WHEN N'MEDIUM' THEN 14 ELSE 30 END THEN 1 ELSE 0 END) OverdueCount,
          SUM(CASE WHEN a.AgeDays<=7 THEN 1 ELSE 0 END) Age0To7,SUM(CASE WHEN a.AgeDays BETWEEN 8 AND 14 THEN 1 ELSE 0 END) Age8To14,
          SUM(CASE WHEN a.AgeDays BETWEEN 15 AND 30 THEN 1 ELSE 0 END) Age15To30,SUM(CASE WHEN a.AgeDays>30 THEN 1 ELSE 0 END) Age31Plus,
          SUM(CASE WHEN w.StatusCode=N'ON_HOLD' THEN 1 ELSE 0 END) OnHoldCount
   FROM dw.FactWorkOrder w JOIN dw.DimDate od ON od.DateKey=w.OpenedDateKey LEFT JOIN dw.DimDate cd ON cd.DateKey=w.CompletedDateKey
   CROSS APPLY(SELECT DATEDIFF(DAY,od.DateValue,dd.AsOf) AgeDays)a
   WHERE od.DateValue<=dd.AsOf AND w.StatusCode<>N'CANCELLED' AND (cd.DateValue IS NULL OR cd.DateValue>dd.AsOf)
   GROUP BY w.PropertyKey,w.PriorityCode
   EXCEPT SELECT * FROM sem.fnWorkOrderBacklog(dd.AsOf,3,7,14,30))q) Missing,
 (SELECT COUNT(*) FROM(
   SELECT * FROM sem.fnWorkOrderBacklog(dd.AsOf,3,7,14,30)
   EXCEPT
   SELECT w.PropertyKey,w.PriorityCode,COUNT(*),SUM(a.AgeDays),
          SUM(CASE WHEN a.AgeDays>CASE w.PriorityCode WHEN N'CRITICAL' THEN 3 WHEN N'HIGH' THEN 7 WHEN N'MEDIUM' THEN 14 ELSE 30 END THEN 1 ELSE 0 END),
          SUM(CASE WHEN a.AgeDays<=7 THEN 1 ELSE 0 END),SUM(CASE WHEN a.AgeDays BETWEEN 8 AND 14 THEN 1 ELSE 0 END),
          SUM(CASE WHEN a.AgeDays BETWEEN 15 AND 30 THEN 1 ELSE 0 END),SUM(CASE WHEN a.AgeDays>30 THEN 1 ELSE 0 END),SUM(CASE WHEN w.StatusCode=N'ON_HOLD' THEN 1 ELSE 0 END)
   FROM dw.FactWorkOrder w JOIN dw.DimDate od ON od.DateKey=w.OpenedDateKey LEFT JOIN dw.DimDate cd ON cd.DateKey=w.CompletedDateKey
   CROSS APPLY(SELECT DATEDIFF(DAY,od.DateValue,dd.AsOf) AgeDays)a
   WHERE od.DateValue<=dd.AsOf AND w.StatusCode<>N'CANCELLED' AND (cd.DateValue IS NULL OR cd.DateValue>dd.AsOf)
   GROUP BY w.PropertyKey,w.PriorityCode)q) Extra)x;
GO

/* ---- constraints and grants added with the review ---- */
SELECT N'Constraint.'+v.Name CheckName,CONVERT(bigint,COUNT(c.object_id)) ActualValue,CONVERT(bigint,1) ExpectedValue,
       CASE WHEN COUNT(c.object_id)=1 AND MIN(CONVERT(INT,c.is_disabled))=0 AND MIN(CONVERT(INT,c.is_not_trusted))=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM(VALUES(N'CK_AccessDelegation_SecondPerson'),(N'CK_PropertyAnnualTarget_SecondPerson'),(N'CK_ProjectStageGate_SecondPerson'),(N'CK_ConnectPackage_SecondPerson'),(N'CK_PageSnapshot_Json'))v(Name)
LEFT JOIN sys.check_constraints c ON c.name=v.Name
GROUP BY v.Name;
IF DATABASE_PRINCIPAL_ID(N'ci_api') IS NOT NULL
SELECT N'ApiHasNoSchemaWideExecuteOnMycroft' CheckName,COUNT_BIG(*) ActualValue,CONVERT(bigint,0) ExpectedValue,CASE WHEN COUNT_BIG(*)=0 THEN N'PASS' ELSE N'FAIL' END Result
FROM sys.database_permissions p WHERE p.class=3 AND p.major_id=SCHEMA_ID(N'mycroft') AND p.permission_name=N'EXECUTE' AND p.state IN('G','W') AND p.grantee_principal_id=DATABASE_PRINCIPAL_ID(N'ci_api');
IF DATABASE_PRINCIPAL_ID(N'ci_api') IS NOT NULL
SELECT N'ApiCanRunEachSimulatorProcedure' CheckName,
       (SELECT COUNT_BIG(*) FROM sys.procedures pr WHERE pr.schema_id=SCHEMA_ID(N'mycroft') AND pr.name LIKE N'usp[_]Sim[_]%'
          AND EXISTS(SELECT 1 FROM sys.database_permissions p WHERE p.class=1 AND p.major_id=pr.object_id AND p.permission_name=N'EXECUTE' AND p.state IN('G','W') AND p.grantee_principal_id=DATABASE_PRINCIPAL_ID(N'ci_api'))) ActualValue,
       (SELECT COUNT_BIG(*) FROM sys.procedures pr WHERE pr.schema_id=SCHEMA_ID(N'mycroft') AND pr.name LIKE N'usp[_]Sim[_]%') ExpectedValue,
       CASE WHEN (SELECT COUNT_BIG(*) FROM sys.procedures pr WHERE pr.schema_id=SCHEMA_ID(N'mycroft') AND pr.name LIKE N'usp[_]Sim[_]%'
          AND EXISTS(SELECT 1 FROM sys.database_permissions p WHERE p.class=1 AND p.major_id=pr.object_id AND p.permission_name=N'EXECUTE' AND p.state IN('G','W') AND p.grantee_principal_id=DATABASE_PRINCIPAL_ID(N'ci_api')))
            =(SELECT COUNT_BIG(*) FROM sys.procedures pr WHERE pr.schema_id=SCHEMA_ID(N'mycroft') AND pr.name LIKE N'usp[_]Sim[_]%') THEN N'PASS' ELSE N'FAIL' END Result;
GO
