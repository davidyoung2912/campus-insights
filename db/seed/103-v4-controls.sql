/*
Campus Insights - controls and internal audit (industry expansion V4j, E30) (db/seed/103-v4-controls.sql)
Run after db/01-schema.sql and the earlier seeds. Eight invented controls, quarterly tests by property and their findings, with the controls permissions. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'CONTROLS.READ')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'CONTROLS.READ',N'Read controls',N'View control tests and findings.'),
   (N'CONTROLS.WORK',N'Work controls',N'Run a test, raise a finding, agree a fix and retest.'),
   (N'CONTROLS.SIGN',N'Sign off controls',N'Sign off a fix made by someone else.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode IN(N'CONTROLS.READ',N'CONTROLS.WORK',N'CONTROLS.SIGN');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'EXECUTIVE',N'COO',N'FINANCE',N'LEGAL_RISK') AND p.PermissionCode=N'CONTROLS.READ')
     OR (r.RoleCode IN(N'FINANCE') AND p.PermissionCode=N'CONTROLS.WORK')
     OR (r.RoleCode IN(N'LEGAL_RISK',N'COO') AND p.PermissionCode=N'CONTROLS.SIGN');
 END

 IF NOT EXISTS(SELECT 1 FROM dw.FactControl)
 BEGIN
  INSERT INTO dw.FactControl(ControlCode,ControlName,RiskLevel,LikelihoodLevel) VALUES
   (N'CT-01',N'Two people approve a payment over the limit',3,1),(N'CT-02',N'Bank details changed only with a callback',3,2),(N'CT-03',N'Deposits reconciled monthly',2,2),
   (N'CT-04',N'Concessions approved before they apply',2,3),(N'CT-05',N'Leaver access removed within two days',3,2),(N'CT-06',N'Purchase orders raised before invoices',1,3),
   (N'CT-07',N'Manual journals reviewed by a second person',2,1),(N'CT-08',N'Cash handled at site banked within a day',1,2);

  /* Quarterly tests. Controls CT-04 and CT-05 fail more, mostly at E-004 and S-004; CT-08 has not been tested this quarter at three properties. */
  INSERT INTO dw.FactControlTest(ControlKey,PropertyKey,TestedDate,SampleSize,ExceptionCount)
  SELECT c.ControlKey,p.PropertyKey,DATEADD(DAY,CONVERT(int,(p.PropertyKey+c.ControlKey)%20),d.Quarter),25,
         CONVERT(int,CASE WHEN c.ControlCode IN(N'CT-04',N'CT-05') AND p.PropertyCode IN(N'E-004',N'S-004') THEN 3 WHEN (p.PropertyKey*7+c.ControlKey*11+MONTH(d.Quarter))%13=0 THEN 1 ELSE 0 END)
  FROM dw.FactControl c CROSS JOIN dw.DimProperty p CROSS JOIN(VALUES(CONVERT(date,'20260105')),(CONVERT(date,'20260406')),(CONVERT(date,'20260706')),(CONVERT(date,'20261005')),(CONVERT(date,'20270105')),(CONVERT(date,'20270405')),(CONVERT(date,'20270705')))d(Quarter)
  WHERE NOT(c.ControlCode=N'CT-08' AND p.PropertyCode IN(N'W-002',N'C-004',N'S-001') AND d.Quarter=CONVERT(date,'20261005'));

  INSERT INTO dw.FactControlFinding(FindingCode,ControlKey,PropertyKey,RaisedDate,DueDate,ClosedDate)
  SELECT N'CF-'+CONVERT(nvarchar(20),t.ControlTestKey),t.ControlKey,t.PropertyKey,DATEADD(DAY,2,t.TestedDate),DATEADD(DAY,45,t.TestedDate),
         CASE WHEN t.ExceptionCount>1 AND t.TestedDate>=CONVERT(date,'20260701') THEN NULL ELSE DATEADD(DAY,20+CONVERT(int,t.ControlTestKey%30),t.TestedDate) END
  FROM dw.FactControlTest t WHERE t.ExceptionCount>0;
 END
 COMMIT TRANSACTION;
 PRINT N'controls and internal audit (industry expansion V4j, E30) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
