/*
Campus Insights - Campus Leasing applicant workspace seed (LSG10) (db/seed/41-leasing-applications.sql)
Run after db/01-schema.sql, the main seed, seed 25 (listings) and seed 39 (the applicant account). Adds the application requirement list and one application for the demonstration applicant at E-001:
identity verified, details saved, one document accepted and one asked for again, not yet sent. Also gives any other open hand-off its application. All fictional; a document is only a sample code and a
reference. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.applicant') RAISERROR(N'Load seed 39 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.LeasingListing) RAISERROR(N'Load seed 25 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.LeasingRequirement)
 BEGIN
  INSERT INTO app.LeasingRequirement(PropertyKey,ApplicantTypeCode,RequirementCode,KindCode,TitleText,ExplainText,SourceText,OwnerCode,DueDays,SortOrder)
  SELECT NULL,v.ApplicantType,v.Code,v.Kind,v.Title,v.Explain,v.Source,v.OwnerCode,v.DueDays,v.SortOrder
  FROM(VALUES
   (CAST(NULL AS NVARCHAR(15)),N'DETAILS',N'DETAILS',N'Your details',N'What best describes you, when you want to move in and the room and lease you want.',N'Campus Leasing',N'APPLICANT',3,10),
   (NULL,N'IDENTITY',N'IDENTITY',N'Check who you are',N'An identity service checks you before any private part of the application is shown.',N'Identity service (simulated)',N'PROVIDER',3,20),
   (N'STUDENT',N'ENROLMENT',N'DOCUMENT',N'Proof of enrolment',N'Shows you are enrolled or admitted for the term you chose.',N'Property application rules',N'APPLICANT',7,30),
   (N'INTERNATIONAL',N'ENROLMENT',N'DOCUMENT',N'Proof of enrolment',N'Shows you are enrolled or admitted for the term you chose.',N'Property application rules',N'APPLICANT',7,30),
   (N'WORKING',N'INCOME',N'DOCUMENT',N'Proof of income',N'Shows the income the property asks for.',N'Property application rules',N'APPLICANT',7,30),
   (N'INTERNATIONAL',N'STUDY_PERMISSION',N'DOCUMENT',N'Permission to study',N'Shows you may study here for the lease you want.',N'Property application rules',N'APPLICANT',7,35),
   (NULL,N'HOUSING_REF',N'DOCUMENT',N'Previous housing reference',N'From where you lived before. Not needed if this is your first time renting.',N'Property application rules',N'APPLICANT',10,40),
   (NULL,N'SUBMIT',N'SUBMIT',N'Send your application',N'Sending it is separate from starting it. The property cannot decide before it is sent.',N'Campus Leasing',N'APPLICANT',14,50),
   (N'STUDENT',N'GUARANTOR',N'GUARANTOR',N'Guarantor',N'A guarantor agrees to pay if the resident does not.',N'Property application rules',N'GUARANTOR',21,60),
   (N'INTERNATIONAL',N'GUARANTOR',N'GUARANTOR',N'Guarantor',N'A guarantor agrees to pay if the resident does not.',N'Property application rules',N'GUARANTOR',21,60),
   (NULL,N'SCREENING',N'SCREENING',N'Screening',N'A check by another service. Campus Leasing does not see its detail.',N'Screening service (simulated)',N'PROVIDER',NULL,70),
   (NULL,N'FEE',N'FEE',N'Application fee',N'The property publishes the amount. Paying it is not built yet.',N'Property application rules',N'APPLICANT',NULL,80),
   (NULL,N'SIGNATURE',N'SIGNATURE',N'Sign the lease',N'Signing happens in a signature service after the lease is prepared.',N'Application system (simulated)',N'APPLICANT',NULL,90)
  ) v(ApplicantType,Code,Kind,Title,Explain,Source,OwnerCode,DueDays,SortOrder);

  INSERT INTO app.LeasingRequirement(PropertyKey,ApplicantTypeCode,RequirementCode,KindCode,TitleText,ExplainText,SourceText,OwnerCode,DueDays,SortOrder)
  SELECT p.PropertyKey,NULL,N'CONDUCT',N'DOCUMENT',N'Community agreement',N'This property asks every applicant to acknowledge its community agreement.',N'This property',N'APPLICANT',14,45
  FROM dw.DimProperty p WHERE p.PropertyCode=N'E-001';
 END

 IF NOT EXISTS(SELECT 1 FROM app.LeasingApplication a JOIN app.AppUser u ON u.AppUserKey=a.AppUserKey WHERE u.ExternalSubject=N'demo.leasing.applicant')
 BEGIN
  DECLARE @User BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.applicant');
  DECLARE @Property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');

  IF NOT EXISTS(SELECT 1 FROM app.LeasingProspectProfile WHERE AppUserKey=@User)
   INSERT INTO app.LeasingProspectProfile(AppUserKey,EmailVerifiedAtUtc,FollowUpCode,ConsentVersion,ConsentAtUtc,UpdatedAtUtc)
   VALUES(@User,'2026-11-18',N'EMAIL',N'LSG-CONSENT-1','2026-11-18','2026-11-18');

  IF NOT EXISTS(SELECT 1 FROM app.LeasingHandoff WHERE AppUserKey=@User AND StatusCode IN(N'HANDED_OFF',N'IN_REVIEW'))
   INSERT INTO app.LeasingHandoff(AppUserKey,PropertyKey,SourceCode,ReferenceCode,ConsentVersion,StatusCode,CreatedAtUtc,UpdatedAtUtc)
   VALUES(@User,@Property,N'DIRECT',N'SIM-APP-DEMO0001',N'LSG-CONSENT-1',N'HANDED_OFF','2026-11-20','2026-11-20');
 END

 /* Every open hand-off has an application, including ones made before this phase. */
 INSERT INTO app.LeasingApplication(LeasingHandoffKey,AppUserKey,PropertyKey,CreatedAtUtc,UpdatedAtUtc)
 SELECT h.LeasingHandoffKey,h.AppUserKey,h.PropertyKey,h.CreatedAtUtc,h.CreatedAtUtc FROM app.LeasingHandoff h
 WHERE h.StatusCode IN(N'HANDED_OFF',N'IN_REVIEW') AND NOT EXISTS(SELECT 1 FROM app.LeasingApplication a WHERE a.LeasingHandoffKey=h.LeasingHandoffKey);

 INSERT INTO app.LeasingApplicationEvent(LeasingApplicationKey,StatusCode,SourceStatusText,SourceText,ObservedAtUtc)
 SELECT a.LeasingApplicationKey,N'STARTED',N'Application started',N'Campus Leasing',a.CreatedAtUtc FROM app.LeasingApplication a
 WHERE NOT EXISTS(SELECT 1 FROM app.LeasingApplicationEvent e WHERE e.LeasingApplicationKey=a.LeasingApplicationKey);

 DECLARE @App BIGINT=(SELECT TOP(1) a.LeasingApplicationKey FROM app.LeasingApplication a JOIN app.AppUser u ON u.AppUserKey=a.AppUserKey
                      WHERE u.ExternalSubject=N'demo.leasing.applicant' ORDER BY a.CreatedAtUtc DESC);
 IF @App IS NOT NULL AND NOT EXISTS(SELECT 1 FROM app.LeasingDocument WHERE LeasingApplicationKey=@App) AND EXISTS(SELECT 1 FROM app.LeasingApplication WHERE LeasingApplicationKey=@App AND ApplicantTypeCode IS NULL)
 BEGIN
  UPDATE app.LeasingApplication SET ApplicantTypeCode=N'STUDENT',TermCode=N'FALL_2027',RoomPreferenceCode=N'PRIVATE',LeaseMonths=12,IdentityStateCode=N'VERIFIED',IdentityAtUtc='2026-11-21',UpdatedAtUtc='2026-11-21'
  WHERE LeasingApplicationKey=@App;
  INSERT INTO app.LeasingDocument(LeasingApplicationKey,RequirementCode,VersionNumber,SampleCode,ReferenceCode,StatusCode,ReasonCode,SubmittedAtUtc,ReviewedAtUtc) VALUES
   (@App,N'CONDUCT',1,N'CLEAR_SCAN',N'SIM-DOC-DEMO0001',N'ACCEPTED',NULL,'2026-11-22','2026-11-24'),
   (@App,N'ENROLMENT',1,N'BLURRY_SCAN',N'SIM-DOC-DEMO0002',N'REPLACE_REQUESTED',N'UNREADABLE','2026-11-22','2026-11-24');
  INSERT INTO app.LeasingApplicationMessage(LeasingApplicationKey,KindCode,FromText,TitleText,BodyText,CreatedAtUtc) VALUES
   (@App,N'REQUEST',N'Property leasing team (simulated)',N'Please replace: Proof of enrolment',N'The copy could not be read. Send a clear copy with all the text readable.','2026-11-24'),
   (@App,N'REMINDER',N'Campus Leasing (automatic reminder)',N'Your application is not sent yet',N'This is a reminder, not a decision. Finish your checklist and send it.','2026-11-28');
 END
 COMMIT TRANSACTION;
 PRINT 'Campus Insights Campus Leasing applicant workspace seed (LSG10) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 41-leasing-applications.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
