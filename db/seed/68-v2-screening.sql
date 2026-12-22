/*
Campus Insights - screening and guarantors (industry expansion V2d, E1) (db/seed/68-v2-screening.sql)
Run after db/01-schema.sql and the earlier seeds. Application checks since June 2026 and the permissions to see and work them. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactApplication) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'SCREENING.READ')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description) VALUES
   (N'SCREENING.READ',N'Read screening',N'View application checks and guarantor status for permitted properties.'),
   (N'SCREENING.WORK',N'Work screening',N'Ask for documents, record a check result, escalate and ask for a guarantor exception.'),
   (N'SCREENING.APPROVE',N'Approve guarantor exceptions',N'Approve or reject a guarantor exception asked for by someone else.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
  SELECT N'EMPLOYEE',p.PermissionKey FROM app.Permission p WHERE p.PermissionCode IN(N'SCREENING.READ',N'SCREENING.WORK',N'SCREENING.APPROVE');
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
  WHERE (r.RoleCode IN(N'LEASING_MANAGER',N'PROPERTY_MANAGER',N'REGIONAL_MANAGER',N'LEGAL_RISK') AND p.PermissionCode=N'SCREENING.READ')
     OR (r.RoleCode IN(N'LEASING_MANAGER',N'PROPERTY_MANAGER') AND p.PermissionCode=N'SCREENING.WORK')
     OR (r.RoleCode IN(N'LEASING_MANAGER',N'REGIONAL_MANAGER') AND p.PermissionCode=N'SCREENING.APPROVE');
 END
 IF NOT EXISTS(SELECT 1 FROM dw.FactApplicationCheck)
 BEGIN
  /* Identity and income for every application, rental history for some, a guarantor for two in three. W-004 takes three times as long, which is where applicants are lost. */
  ;WITH T AS(SELECT v.Code,v.Seq FROM(VALUES(N'IDENTITY',1),(N'INCOME',2),(N'RENTAL_HISTORY',3),(N'GUARANTOR',4))v(Code,Seq)),
  A AS(SELECT a.ApplicationKey,a.PropertyKey,d.DateValue Created,p.PropertyCode FROM dw.FactApplication a
       JOIN dw.DimDate d ON d.DateKey=a.CreatedDateKey JOIN dw.DimProperty p ON p.PropertyKey=a.PropertyKey WHERE d.DateValue>='2026-06-01')
  INSERT INTO dw.FactApplicationCheck(ApplicationKey,PropertyKey,CheckTypeCode,RequestedDate,CompletedDate,ResultCode,FlagCode)
  SELECT A.ApplicationKey,A.PropertyKey,T.Code,A.Created,x.Done,
         CASE WHEN x.Done IS NULL THEN NULL WHEN x.H<4 THEN N'FLAGGED' WHEN x.H<9 THEN N'NEEDS_MORE' ELSE N'VERIFIED' END,
         CASE WHEN x.Done IS NOT NULL AND x.H<9 THEN CHOOSE(1+CONVERT(int,(A.ApplicationKey*7+T.Seq)%9),N'INCOMPLETE',N'INCOMPLETE',N'INCOMPLETE',N'EXPIRED_DOCUMENT',N'EXPIRED_DOCUMENT',N'UNREADABLE',N'UNREADABLE',N'NAME_MISMATCH',N'ALTERED_DOCUMENT') END
  FROM A CROSS JOIN T
  CROSS APPLY(SELECT (A.ApplicationKey*47+T.Seq*11)%100 H)h
  CROSS APPLY(SELECT h.H,CASE WHEN (A.ApplicationKey*61+T.Seq)%100<4 THEN NULL
                              ELSE DATEADD(DAY,(1+CONVERT(int,(A.ApplicationKey*19+T.Seq*5)%6))*CASE WHEN A.PropertyCode=N'W-004' THEN 3 ELSE 1 END,A.Created) END Done)x
  WHERE (T.Code IN(N'IDENTITY',N'INCOME')) OR (T.Code=N'RENTAL_HISTORY' AND A.ApplicationKey%3=0) OR (T.Code=N'GUARANTOR' AND A.ApplicationKey%3<>1);
 END
 COMMIT TRANSACTION;
 PRINT N'screening and guarantors (industry expansion V2d, E1) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
