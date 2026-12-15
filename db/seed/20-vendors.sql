/*
Campus Insights - Campus Crew vendor directory seed (CRW1) (db/seed/20-vendors.sql)
Run after db/01-schema.sql and seed 15 (it needs the demonstration vendor organization and its three accounts). Adds trade categories, approved properties, a roster and
compliance documents for the demonstration company (Brightwork Field Services: all in date, one worker suspended, one roster member with an ended clearance), and two more
fictional companies: one suspended by hand and one whose insurance has ended. Names are given names only; documents are a reference code and an end date, never the document.
One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.Organization WHERE OrganizationName=N'Brightwork Field Services') RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.VendorWorker)
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM app.Organization WHERE OrganizationName=N'Harbor Turn Crew')
   INSERT INTO app.Organization(OrganizationTypeCode,OrganizationName,StatusCode) VALUES(N'VENDOR',N'Harbor Turn Crew',N'SUSPENDED');
  IF NOT EXISTS(SELECT 1 FROM app.Organization WHERE OrganizationName=N'Summit Electric')
   INSERT INTO app.Organization(OrganizationTypeCode,OrganizationName,StatusCode) VALUES(N'VENDOR',N'Summit Electric',N'ACTIVE');
  DECLARE @Bw BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Brightwork Field Services');
  DECLARE @Hb BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Harbor Turn Crew');
  DECLARE @Se BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Summit Electric');

  INSERT INTO app.VendorCategory(OrganizationKey,CategoryCode)
  VALUES(@Bw,N'PLUMBING'),(@Bw,N'HVAC'),(@Bw,N'GENERAL_REPAIR'),(@Hb,N'TURN_CLEANING'),(@Hb,N'PAINTING'),(@Se,N'ELECTRICAL');

  /* Approved properties: the first four properties by key for the demonstration company (one approval has ended), two for each of the others. */
  ;WITH P AS(SELECT PropertyKey,ROW_NUMBER() OVER(ORDER BY PropertyKey) AS n FROM dw.DimProperty)
  INSERT INTO app.VendorCoverage(OrganizationKey,PropertyKey,ApprovedUntil)
  SELECT @Bw,PropertyKey,CASE WHEN n=4 THEN '2026-11-30' ELSE NULL END FROM P WHERE n<=4
  UNION ALL SELECT @Hb,PropertyKey,NULL FROM P WHERE n IN(5,6)
  UNION ALL SELECT @Se,PropertyKey,'2027-06-30' FROM P WHERE n IN(1,2);

  INSERT INTO app.VendorDocument(OrganizationKey,DocumentCode,ReferenceCode,ExpiryDate)
  VALUES(@Bw,N'INSURANCE',N'INS-BW-2026','2027-06-30'),(@Bw,N'LICENSE',N'LIC-BW-0417','2027-03-31'),(@Bw,N'SAFETY_TRAINING',N'SAF-BW-22','2027-01-10'),
        (@Hb,N'INSURANCE',N'INS-HB-2026','2027-05-31'),(@Hb,N'LICENSE',N'LIC-HB-0922','2027-05-31'),
        (@Se,N'INSURANCE',N'INS-SE-2025','2026-11-30'),(@Se,N'LICENSE',N'LIC-SE-0311','2027-08-31');

  /* The roster: the three demonstration accounts of Brightwork are linked to their relationships; the rest have no sign-in. */
  INSERT INTO app.VendorWorker(OrganizationKey,RelationshipKey,GivenName,RoleCode,StatusCode,ClearedUntil)
  SELECT @Bw,r.RelationshipKey,u.DisplayName,r.RelationshipCode,N'ACTIVE',NULL
  FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey WHERE r.ProductCode=N'crew' AND r.OrganizationKey=@Bw;
  INSERT INTO app.VendorWorker(OrganizationKey,RelationshipKey,GivenName,RoleCode,StatusCode,ClearedUntil)
  VALUES(@Bw,NULL,N'Jordan',N'TECHNICIAN',N'SUSPENDED',NULL),(@Bw,NULL,N'Riley',N'TECHNICIAN',N'ACTIVE','2026-12-01'),(@Bw,NULL,N'Sam',N'INVOICE_SUBMITTER',N'ACTIVE',NULL),
        (@Hb,NULL,N'Quinn',N'ADMIN',N'ACTIVE',NULL),(@Hb,NULL,N'Dana',N'SUPERVISOR',N'ACTIVE',NULL),
        (@Se,NULL,N'Parker',N'ADMIN',N'ACTIVE',NULL),(@Se,NULL,N'Reese',N'TECHNICIAN',N'ACTIVE',NULL);
  PRINT 'Campus Insights Campus Crew vendor directory seed (CRW1) done.';
 END
 ELSE PRINT 'Campus Insights Campus Crew vendor directory seed (CRW1) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 20-vendors.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
