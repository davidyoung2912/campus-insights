/*
Campus Insights - Campus Leasing marketing seed (LSG16) (db/seed/47-leasing-marketing.sql)
Run after db/01-schema.sql and seeds 25, 39 and 40. Adds the permission LEASINGTEAM.MARKETING to the marketing manager role; a second marketing account (demo.leasing.reviewer) who approves what the first
writes; published versions of the East listings and one waiting for review; a few campaigns with simulated monthly spend, a landing page, an experiment, attributed leads (one with an unknown code) and
simulated review and survey themes. All fictional. One atomic transaction. It skips itself when already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.marketing') RAISERROR(N'Load seed 39 first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.MARKETING')
 BEGIN
  INSERT INTO app.Permission(PermissionCode,PermissionName,Description)
  VALUES(N'LEASINGTEAM.MARKETING',N'Run Campus Leasing marketing',N'Manage listing words, campaigns and landing pages of your assigned properties and read their counts. No lead contact details. Held by the Campus Leasing marketing role.');
  INSERT INTO app.AccessDomainPermission(AccessDomainCode,PermissionKey) SELECT N'LEASING_STAFF',PermissionKey FROM app.Permission WHERE PermissionCode=N'LEASINGTEAM.MARKETING';
  INSERT INTO app.RolePermission(RoleKey,PermissionKey)
  SELECT r.RoleKey,p.PermissionKey FROM app.Role r CROSS JOIN app.Permission p WHERE r.RoleCode=N'LSG_MARKETING' AND p.PermissionCode=N'LEASINGTEAM.MARKETING';

  /* The second person. Same password, role and region as the marketing manager. */
  INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic,AccessDomainCode,PasswordHash)
  SELECT N'demo.leasing.reviewer',N'Rowan',N'demo.leasing.reviewer@campusinsights.local',1,AccessDomainCode,PasswordHash FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.marketing';
  DECLARE @Reviewer BIGINT=SCOPE_IDENTITY();
  DECLARE @Author BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.marketing');
  INSERT INTO app.UserRole(AppUserKey,RoleKey,EffectiveStartUtc) SELECT @Reviewer,RoleKey,'2026-01-01' FROM app.Role WHERE RoleCode=N'LSG_MARKETING';
  INSERT INTO app.Relationship(AppUserKey,ProductCode,RelationshipCode,StartUtc,SourceCode) VALUES(@Reviewer,N'leasing',N'MARKETING_MANAGER','2026-01-01',N'STAFF_ASSIGNMENT');
  INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,RegionKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject)
  SELECT @Reviewer,N'REGION',RegionKey,N'ALLOW','2026-01-01',N'demo.seed' FROM dw.DimRegion WHERE RegionCode=N'EAST';

  DECLARE @Now DATETIME2(3)=SYSUTCDATETIME();
  DECLARE @Today DATE=CAST(@Now AS DATE);
  DECLARE @Month DATE=DATEFROMPARTS(YEAR(@Today),MONTH(@Today),1);
  DECLARE @E1 BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
  DECLARE @E2 BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-002');

  INSERT INTO app.LeasingContentVersion(PropertyKey,VersionNo,Headline,Summary,WalkNote,VerifiedOn,StatusCode,OwnerUserKey,ReviewerUserKey,CreatedAtUtc,DecidedAtUtc)
  SELECT l.PropertyKey,1,l.Headline,l.Summary,l.WalkNote,DATEADD(DAY,-30,@Today),N'PUBLISHED',@Author,@Reviewer,DATEADD(DAY,-60,@Now),DATEADD(DAY,-59,@Now)
  FROM app.LeasingListing l WHERE l.PropertyKey IN(SELECT p.PropertyKey FROM dw.DimProperty p JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey WHERE r.RegionCode=N'EAST');
  INSERT INTO app.LeasingContentVersion(PropertyKey,VersionNo,Headline,Summary,WalkNote,VerifiedOn,StatusCode,OwnerUserKey,CreatedAtUtc)
  SELECT PropertyKey,2,Headline,LEFT(Summary+N' Study rooms are open to residents.',600),WalkNote,@Today,N'IN_REVIEW',@Author,@Now FROM app.LeasingListing WHERE PropertyKey=@E1;

  INSERT INTO app.LeasingCampaign(CampaignCode,CampaignName,PropertyKey,ChannelCode,TermCode,StartDate,EndDate,PlannedBudget,CreatedByUserKey,CreatedAtUtc)
  VALUES(N'FALL-SEARCH-E1',N'Fall search ads',@E1,N'PAID',N'FALL_2027',DATEADD(MONTH,-2,@Month),DATEADD(MONTH,4,@Month),6000.0,@Author,DATEADD(DAY,-70,@Now)),
        (N'CAMPUS-FAIR-E1',N'Campus housing fair',@E1,N'UNIVERSITY',N'FALL_2027',DATEADD(MONTH,-1,@Month),DATEADD(MONTH,2,@Month),1500.0,@Author,DATEADD(DAY,-40,@Now)),
        (N'FRIENDS-E2',N'Resident referral',@E2,N'REFERRAL',NULL,DATEADD(MONTH,-1,@Month),DATEADD(MONTH,5,@Month),800.0,@Author,DATEADD(DAY,-35,@Now));
  DECLARE @Search BIGINT=(SELECT LeasingCampaignKey FROM app.LeasingCampaign WHERE CampaignCode=N'FALL-SEARCH-E1');
  INSERT INTO app.LeasingCampaignSpend(LeasingCampaignKey,MonthStartDate,SpendAmount,PlatformLeads)
  VALUES(@Search,DATEADD(MONTH,-2,@Month),1250.0,31),(@Search,DATEADD(MONTH,-1,@Month),1420.0,28);
  INSERT INTO app.LeasingCampaignSpend(LeasingCampaignKey,MonthStartDate,SpendAmount,PlatformLeads)
  SELECT LeasingCampaignKey,DATEADD(MONTH,-1,@Month),640.0,9 FROM app.LeasingCampaign WHERE CampaignCode=N'CAMPUS-FAIR-E1';

  INSERT INTO app.LeasingLandingPage(LeasingCampaignKey,VersionNo,HeroTitle,BlockCodes,StatusCode,OwnerUserKey,ReviewerUserKey,CreatedAtUtc,DecidedAtUtc)
  VALUES(@Search,1,N'Find your room for next fall',N'HIGHLIGHTS,AMENITIES,WALK,TOUR,ASK',N'PUBLISHED',@Author,@Reviewer,DATEADD(DAY,-65,@Now),DATEADD(DAY,-64,@Now));
  INSERT INTO app.LeasingExperiment(LeasingCampaignKey,Hypothesis,VariantTitle,StartDate,EndDate,MinimumViews,StatusCode,ViewsA,ViewsB,OwnerUserKey,ReviewerUserKey,CreatedAtUtc)
  VALUES(@Search,N'A title about living near campus brings more interest forms.',N'Live close to your classes',DATEADD(DAY,-20,@Today),DATEADD(DAY,20,@Today),200,N'RUNNING',84,79,@Author,@Reviewer,DATEADD(DAY,-21,@Now));

  INSERT INTO app.LeasingLead(PropertyKey,GivenName,Email,FollowUpCode,ConsentVersion,ConsentAtUtc,CreatedAtUtc,LastSeenAtUtc,StatusCode,ContactedAtUtc)
  SELECT CASE v.Code WHEN N'E-001' THEN @E1 ELSE @E2 END,v.Name,v.Mail,N'EMAIL',N'LSG-CONSENT-1',DATEADD(DAY,-v.Days,@Now),DATEADD(DAY,-v.Days,@Now),DATEADD(DAY,-v.Days,@Now),
         v.Status,CASE v.Status WHEN N'CONTACTED' THEN DATEADD(DAY,1-v.Days,@Now) END
  FROM(VALUES(N'E-001',N'Visitor Ivy',N'market.ivy@campusinsights.local',20,N'CONTACTED'),(N'E-001',N'Visitor Jo',N'market.jo@campusinsights.local',15,N'CONTACTED'),
             (N'E-001',N'Visitor Kit',N'market.kit@campusinsights.local',9,N'NEW'),(N'E-001',N'Visitor Lou',N'market.lou@campusinsights.local',5,N'NEW'),
             (N'E-002',N'Visitor Mo',N'market.mo@campusinsights.local',8,N'CONTACTED'))v(Code,Name,Mail,Days,Status);
  INSERT INTO app.LeasingLeadAttribution(LeasingLeadKey,CampaignCodeText,VariantCode,AtUtc)
  SELECT l.LeasingLeadKey,v.Code,v.Variant,l.CreatedAtUtc
  FROM(VALUES(N'market.ivy@campusinsights.local',N'FALL-SEARCH-E1',N'A'),(N'market.jo@campusinsights.local',N'FALL-SEARCH-E1',N'B'),(N'market.kit@campusinsights.local',N'CAMPUS-FAIR-E1',NULL),
             (N'market.lou@campusinsights.local',N'SPRNG-FLYER',NULL),(N'market.mo@campusinsights.local',N'FRIENDS-E2',NULL))v(Mail,Code,Variant)
  JOIN app.LeasingLead l ON l.Email=v.Mail;

  INSERT INTO app.LeasingFeedback(PropertyKey,SourceCode,ReceivedOn,Rating,ThemeCode,CommentText)
  VALUES(@E1,N'REVIEW',DATEADD(DAY,-12,@Today),2,N'RESPONSE',N'Fictional review: I waited most of a week for an answer about a tour.'),
        (@E1,N'SURVEY',DATEADD(DAY,-9,@Today),4,N'TOURS',N'Fictional survey: the tour host was clear and friendly.'),
        (@E1,N'SURVEY',DATEADD(DAY,-6,@Today),2,N'LISTING',N'Fictional survey: the page did not say which utilities are included.'),
        (@E2,N'REVIEW',DATEADD(DAY,-4,@Today),5,N'PROPERTY',N'Fictional review: quiet study space and a short walk to class.');
  PRINT 'Campus Insights Campus Leasing marketing seed (LSG16) done.';
 END
 ELSE PRINT 'Campus Insights Campus Leasing marketing seed (LSG16) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 47-leasing-marketing.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
