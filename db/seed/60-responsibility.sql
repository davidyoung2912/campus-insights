/*
Campus Insights - responsibility seed (collaboration C0) (db/seed/60-responsibility.sql)
Run after db/01-schema.sql and seed 01. Adds a property manager for every property, a regional, asset and facilities manager for every region, the responsibility map and
an owner for each open exception. Re-running rebuilds the map and leaves existing owners alone. Everyone is fictional. One atomic transaction.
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
 DECLARE @Hash NVARCHAR(400)=(SELECT PasswordHash FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001');
 IF @Hash IS NULL RAISERROR(N'Load seed 01 first.',16,1);

 /* People: (subject, name, role, property code or NULL, region code or NULL). */
 CREATE TABLE #People(Subject NVARCHAR(100) PRIMARY KEY, DisplayName NVARCHAR(160), RoleCode NVARCHAR(40), PropertyCode NVARCHAR(20), RegionCode NVARCHAR(20));
 INSERT INTO #People
 SELECT N'demo.pm.'+LOWER(REPLACE(PropertyCode,N'-',N'')), N'Demo '+PropertyName+N' Property Manager', N'PROPERTY_MANAGER', PropertyCode, NULL FROM dw.DimProperty WHERE PropertyCode<>N'E-001';
 INSERT INTO #People
 SELECT v.Prefix+LOWER(g.RegionCode), N'Demo '+g.RegionName+N' '+v.Title, v.RoleCode, NULL, g.RegionCode
 FROM dw.DimRegion g CROSS JOIN(VALUES(N'demo.regional.',N'Regional Manager',N'REGIONAL_MANAGER'),(N'demo.asset.',N'Asset Manager',N'ASSET_MANAGER'),(N'demo.facilities.',N'Facilities Lead',N'FACILITIES'))v(Prefix,Title,RoleCode)
 WHERE NOT (g.RegionCode=N'EAST' AND v.RoleCode<>N'FACILITIES');

 INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic)
 SELECT p.Subject,p.DisplayName,p.Subject+N'@campusinsights.local',1 FROM #People p WHERE NOT EXISTS(SELECT 1 FROM app.AppUser u WHERE u.ExternalSubject=p.Subject);
 UPDATE u SET PasswordHash=@Hash FROM app.AppUser u JOIN #People p ON p.Subject=u.ExternalSubject WHERE u.PasswordHash IS NULL;
 INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc)
 SELECT u.AppUserKey,r.RoleKey,'2026-01-01' FROM #People p JOIN app.AppUser u ON u.ExternalSubject=p.Subject JOIN app.Role r ON r.RoleCode=p.RoleCode
 WHERE NOT EXISTS(SELECT 1 FROM app.UserRole x WHERE x.AppUserKey=u.AppUserKey AND x.RoleKey=r.RoleKey);
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PropertyKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
 SELECT u.AppUserKey,N'PROPERTY',d.PropertyKey,N'ALLOW','2026-01-01',N'demo.seed' FROM #People p JOIN app.AppUser u ON u.ExternalSubject=p.Subject JOIN dw.DimProperty d ON d.PropertyCode=p.PropertyCode
 WHERE NOT EXISTS(SELECT 1 FROM app.UserScopeGrant x WHERE x.AppUserKey=u.AppUserKey AND x.PropertyKey=d.PropertyKey);
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,RegionKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
 SELECT u.AppUserKey,N'REGION',g.RegionKey,N'ALLOW','2026-01-01',N'demo.seed' FROM #People p JOIN app.AppUser u ON u.ExternalSubject=p.Subject JOIN dw.DimRegion g ON g.RegionCode=p.RegionCode
 WHERE NOT EXISTS(SELECT 1 FROM app.UserScopeGrant x WHERE x.AppUserKey=u.AppUserKey AND x.RegionKey=g.RegionKey);
 DROP TABLE #People;

 /* The map. Deliberate gaps for the coverage screen: nobody for projects anywhere, nobody for utilities in the West. */
 DELETE FROM app.Responsibility;
 CREATE TABLE #Map(DutyCode NVARCHAR(20), ScopeTypeCode NVARCHAR(12), PropertyKey BIGINT, RegionKey BIGINT, OrganizationKey BIGINT, PrimarySubject NVARCHAR(100), BackupSubject NVARCHAR(100));
 /* Per property. demo.facilities leads turns and maintenance at its own four; a regional facilities lead does elsewhere. */
 INSERT INTO #Map
 SELECT v.DutyCode,N'PROPERTY',d.PropertyKey,NULL,NULL,
   CASE v.PrimaryKind WHEN N'PM' THEN x.Pm WHEN N'FAC' THEN x.Fac END,
   CASE v.BackupKind WHEN N'PM' THEN x.Pm WHEN N'FAC' THEN x.Fac WHEN N'REG' THEN x.Reg WHEN N'LEASE' THEN N'demo.leasing' END
 FROM dw.DimProperty d JOIN dw.DimRegion g ON g.RegionKey=d.RegionKey
 CROSS APPLY(SELECT N'demo.pm.'+LOWER(REPLACE(d.PropertyCode,N'-',N'')) Pm,
   CASE WHEN d.PropertyCode IN(N'E-003',N'C-003',N'S-003',N'S-004') THEN N'demo.facilities' ELSE N'demo.facilities.'+LOWER(g.RegionCode) END Fac,
   N'demo.regional.'+LOWER(g.RegionCode) Reg)x
 CROSS JOIN(VALUES(N'MAINTENANCE',N'PM',N'FAC'),(N'TURNS',N'FAC',N'PM'),(N'LEASING',N'PM',N'LEASE'),(N'RENEWALS',N'PM',N'LEASE'),(N'COLLECTIONS',N'PM',N'REG'),
   (N'COMMUNITY',N'PM',N'REG'),(N'FRONT_DESK',N'PM',NULL),(N'SAFETY',N'PM',N'REG'),(N'GENERAL',N'PM',N'REG'))v(DutyCode,PrimaryKind,BackupKind);
 /* Per region. */
 INSERT INTO #Map
 SELECT N'UTILITIES',N'REGION',NULL,g.RegionKey,NULL,N'demo.facilities.'+LOWER(g.RegionCode),N'demo.regional.'+LOWER(g.RegionCode) FROM dw.DimRegion g WHERE g.RegionCode<>N'WEST';
 /* Across the organization. */
 INSERT INTO #Map
 SELECT v.DutyCode,N'ORGANIZATION',NULL,NULL,o.OrganizationKey,v.PrimarySubject,v.BackupSubject FROM dw.DimOrganization o
 CROSS JOIN(VALUES(N'DATA',N'demo.dataadmin',N'demo.analyst'),(N'CLOSE',N'demo.cfo',N'demo.analyst'),(N'VENDOR',N'demo.procurement',N'demo.coo'),(N'PARTNER',N'demo.partner',N'demo.coo'))v(DutyCode,PrimarySubject,BackupSubject)
 WHERE o.OrganizationCode=N'CI-MGMT';

 IF EXISTS(SELECT 1 FROM #Map m WHERE NOT EXISTS(SELECT 1 FROM app.AppUser u WHERE u.ExternalSubject=m.PrimarySubject)
     OR (m.BackupSubject IS NOT NULL AND NOT EXISTS(SELECT 1 FROM app.AppUser u WHERE u.ExternalSubject=m.BackupSubject)))
   RAISERROR(N'The responsibility map names a person who is not there.',16,1);
 INSERT INTO app.Responsibility(DutyCode,ScopeTypeCode,PropertyKey,RegionKey,OrganizationKey,PrimaryUserKey,BackupUserKey,EffectiveStartUtc)
 SELECT m.DutyCode,m.ScopeTypeCode,m.PropertyKey,m.RegionKey,m.OrganizationKey,p.AppUserKey,b.AppUserKey,'2026-01-01'
 FROM #Map m JOIN app.AppUser p ON p.ExternalSubject=m.PrimarySubject LEFT JOIN app.AppUser b ON b.ExternalSubject=m.BackupSubject;
 DROP TABLE #Map;

 /* Owners for open exceptions that have none. The duty follows ResponsibilityRules.DutyFor, by exception type (the seeded exceptions carry no rule). */
 INSERT INTO app.ExceptionAssignment(ExceptionKey,OwnerUserKey,DutyCode,SourceCode,AssignedAtUtc)
 SELECT e.ExceptionKey,c.AppUserKey,d.DutyCode,N'ROUTED','2026-12-01T09:00:00'
 FROM app.Exception e
 CROSS APPLY(SELECT CASE e.ExceptionTypeCode WHEN N'LEASING_PACE' THEN N'LEASING' WHEN N'FINANCIAL_VARIANCE' THEN N'CLOSE' WHEN N'RENEWAL' THEN N'RENEWALS'
   WHEN N'UNIT_TURN' THEN N'TURNS' WHEN N'UTILITY_ANOMALY' THEN N'UTILITIES' WHEN N'DATA_QUALITY' THEN N'DATA' ELSE N'GENERAL' END DutyCode)d
 CROSS APPLY(SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(e.PropertyKey,d.DutyCode,SYSUTCDATETIME()) ORDER BY CandidateRank) c
 WHERE e.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND NOT EXISTS(SELECT 1 FROM app.ExceptionAssignment a WHERE a.ExceptionKey=e.ExceptionKey AND a.EndedAtUtc IS NULL);
 INSERT INTO app.AppNotification(AppUserKey,NotificationTypeCode,Title,Summary,TargetRoute,RelatedEntityPublicId,CreatedAtUtc)
 SELECT a.OwnerUserKey,N'EXCEPTION_OWNER',N'You own an exception',e.Title,N'/work/exceptions/'+CONVERT(NVARCHAR(36),e.PublicId),e.PublicId,a.AssignedAtUtc
 FROM app.ExceptionAssignment a JOIN app.Exception e ON e.ExceptionKey=a.ExceptionKey
 WHERE a.EndedAtUtc IS NULL AND NOT EXISTS(SELECT 1 FROM app.AppNotification n WHERE n.AppUserKey=a.OwnerUserKey AND n.NotificationTypeCode=N'EXCEPTION_OWNER' AND n.RelatedEntityPublicId=e.PublicId);

 /* The permission to keep the map (RSP-01). The data administrator's domain must allow it too. */
 INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
 SELECT N'RESPONSIBILITY.MANAGE',N'Manage responsibilities',N'Name who answers for a duty at a property, region or across the organization.'
 WHERE NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'RESPONSIBILITY.MANAGE');
 INSERT INTO app.RolePermission(RoleKey,PermissionKey)
 SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p
 WHERE r.RoleCode IN(N'COO',N'REGIONAL_MANAGER',N'DATA_ADMIN') AND p.PermissionCode=N'RESPONSIBILITY.MANAGE'
   AND NOT EXISTS(SELECT 1 FROM app.RolePermission x WHERE x.RoleKey=r.RoleKey AND x.PermissionKey=p.PermissionKey);
 INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey)
 SELECT v.DomainCode,p.PermissionKey FROM(VALUES(N'EMPLOYEE'),(N'PLATFORM_ADMIN'))v(DomainCode) CROSS JOIN app.Permission p
 WHERE p.PermissionCode=N'RESPONSIBILITY.MANAGE' AND NOT EXISTS(SELECT 1 FROM app.AccessDomainPermission x WHERE x.AccessDomainCode=v.DomainCode AND x.PermissionKey=p.PermissionKey);
 COMMIT TRANSACTION;
 PRINT 'Campus Insights responsibility seed (C0) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 60-responsibility.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
