/*
Campus Insights - Campus Connect links and relayed notices seed (CON5) (db/seed/32-connect-relay.sql)
Run after db/01-schema.sql (which adds app.ConnectLink and app.ConnectEmergencyNotice) and seeds 09, 15 and 29. The demonstration residents and family live at property E-001, which no
earlier partner agreement covers, so this adds one partnership agreement P3-EASTGATE at E-001 (with the first report obligation only), a Campus Connect agreement for it that permits
resource links and emergency notices, and gives the people who already reach P3-JUNIPER the same grant on it. It then loads three approved links, one waiting for approval and two relayed
emergency notices (one relayed a few hours ago, one the day before). Illustrative data only; the addresses use the reserved example domain. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.ConnectAgreement) RAISERROR(N'Load the Campus Connect agreements seed first (seed 29).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.ConnectLink) AND NOT EXISTS(SELECT 1 FROM app.ConnectEmergencyNotice)
 BEGIN
  DECLARE @Org BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Valley University Housing Office');
  DECLARE @Today DATE=CAST(SYSUTCDATETIME() AS DATE);
  DECLARE @Staff1 BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.partner');
  DECLARE @Staff2 BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.legal');
  IF @Org IS NULL OR @Staff1 IS NULL OR @Staff2 IS NULL RAISERROR(N'The demonstration university or the demonstration staff accounts demo.partner and demo.legal were not found.',16,1);

  IF NOT EXISTS(SELECT 1 FROM dw.FactPartnershipAgreement WHERE AgreementCode=N'P3-EASTGATE')
  BEGIN
   INSERT INTO dw.FactPartnershipAgreement(AgreementCode,UniversityKey,PropertyKey,AgreementTypeCode,AgreementStatusCode,EffectiveStartDate,IsConfidential)
   SELECT N'P3-EASTGATE',u.UniversityKey,p.PropertyKey,N'P3',N'ACTIVE','2020-01-01',1
   FROM dw.DimUniversity u CROSS JOIN dw.DimProperty p WHERE u.UniversityCode=N'UNI-E02' AND p.PropertyCode=N'E-001';
   INSERT INTO dw.FactPartnershipObligation(PartnershipAgreementKey,ObligationCode,ObligationName,DueDate,ObligationStatusCode,EvidenceStatusCode,InternalOwnerRoleCode)
   SELECT PartnershipAgreementKey,AgreementCode+N'-RPT',N'Quarterly operating and financial report','2027-01-31',N'IN_PROGRESS',N'INCOMPLETE',N'UNIVERSITY_PARTNERSHIP'
   FROM dw.FactPartnershipAgreement WHERE AgreementCode=N'P3-EASTGATE';
  END
  DECLARE @PaKey BIGINT=(SELECT PartnershipAgreementKey FROM dw.FactPartnershipAgreement WHERE AgreementCode=N'P3-EASTGATE');
  IF @PaKey IS NULL RAISERROR(N'The agreement P3-EASTGATE could not be created (university UNI-E02 or property E-001 missing).',16,1);

  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PartnershipAgreementKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT g.AppUserKey,N'PARTNERSHIP',@PaKey,N'ALLOW',g.EffectiveStartUtc,N'demo.seed'
  FROM app.UserScopeGrant g JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=g.PartnershipAgreementKey AND a.AgreementCode=N'P3-JUNIPER'
  WHERE g.ScopeTypeCode=N'PARTNERSHIP' AND g.GrantTypeCode=N'ALLOW'
    AND NOT EXISTS(SELECT 1 FROM app.UserScopeGrant x WHERE x.AppUserKey=g.AppUserKey AND x.PartnershipAgreementKey=@PaKey);

  INSERT INTO app.ConnectAgreement(OrganizationKey,PartnershipAgreementKey,StatusCode,AggregationLevelCode,EntitlementEndDate,NextReviewDate)
  VALUES(@Org,@PaKey,N'ACTIVE',N'PROPERTY',NULL,DATEADD(DAY,150,@Today));
  DECLARE @Ag BIGINT=(SELECT ConnectAgreementKey FROM app.ConnectAgreement WHERE PartnershipAgreementKey=@PaKey);
  INSERT INTO app.ConnectEntitlement(ConnectAgreementKey,DataProductCode,ActionCode) VALUES(@Ag,N'RESOURCE_LINKS',N'VIEW'),(@Ag,N'EMERGENCY_RELAY',N'VIEW');

  INSERT INTO app.ConnectLink(ConnectAgreementKey,KindCode,Title,LinkUrl,StatusCode,CreatedByUserKey,CreatedAtUtc,ApprovedByUserKey,ApprovedAtUtc)
  VALUES(@Ag,N'RESOURCE',N'Housing office hours and contacts',CONCAT(N'https://',N'housing.valley.example.edu',N'/contact'),N'APPROVED',@Staff1,DATEADD(DAY,-30,SYSUTCDATETIME()),@Staff2,DATEADD(DAY,-29,SYSUTCDATETIME())),
        (@Ag,N'RESOURCE',N'Dining and meal plans',CONCAT(N'https://',N'dining.valley.example.edu',N'/plans'),N'APPROVED',@Staff1,DATEADD(DAY,-30,SYSUTCDATETIME()),@Staff2,DATEADD(DAY,-29,SYSUTCDATETIME())),
        (@Ag,N'CALENDAR',N'Move-in and term dates',CONCAT(N'https://',N'registrar.valley.example.edu',N'/calendar'),N'APPROVED',@Staff2,DATEADD(DAY,-28,SYSUTCDATETIME()),@Staff1,DATEADD(DAY,-27,SYSUTCDATETIME()));
  INSERT INTO app.ConnectLink(ConnectAgreementKey,KindCode,Title,LinkUrl,StatusCode,CreatedByUserKey,CreatedAtUtc)
  VALUES(@Ag,N'RESOURCE',N'Campus shuttle timetable',CONCAT(N'https://',N'transport.valley.example.edu',N'/shuttle'),N'DRAFT',@Staff1,DATEADD(DAY,-1,SYSUTCDATETIME()));

  INSERT INTO app.ConnectEmergencyNotice(ConnectAgreementKey,CategoryCode,SourceCode,NoteText,IssuedAtUtc,RelayedAtUtc,EndsAtUtc,StatusCode,RelayedByUserKey)
  VALUES(@Ag,N'WEATHER',N'UNIVERSITY_ALERT',N'Winter storm warning. Classes after 14:00 are moved online. Stay off icy paths and follow instructions from campus safety.',
         DATEADD(HOUR,-3,SYSUTCDATETIME()),DATEADD(HOUR,-2,SYSUTCDATETIME()),DATEADD(HOUR,45,SYSUTCDATETIME()),N'ACTIVE',@Staff1),
        (@Ag,N'OUTAGE',N'PROPERTY_OPS',N'Hot water is off in the east wing until the repair is done. A crew is on site.',
         DATEADD(HOUR,-26,SYSUTCDATETIME()),DATEADD(HOUR,-25,SYSUTCDATETIME()),DATEADD(HOUR,22,SYSUTCDATETIME()),N'ACTIVE',@Staff2);
 END
 PRINT 'Campus Insights Campus Connect links and relayed notices seed (CON5) done.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 32-connect-relay.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
