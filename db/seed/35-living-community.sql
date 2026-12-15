/*
Campus Insights - Campus Living household seed (Campus Living CL10) (db/seed/35-living-community.sql)
Run after db/01-schema.sql and seed 09 (it needs the six demonstration residents). All people and codes are fictional.
Adds two households. Maya (pre-arrival) shares a home with Ines, who has shared an intro and interests, and Tess, who has not. Mateo (community) shares with Noor, who has shared, and Kai, who has not;
Kai proposed version 1 of the agreement and Noor confirmed it, so Mateo's confirmation is still the one it waits for. No chore is marked done. The chore rota is worked out from the week, not stored.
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
 IF (SELECT COUNT(*) FROM app.ResidentProfile)<>6 RAISERROR(N'Load the six demonstration residents first (seed 09).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.ResidentHousehold)
 BEGIN
  INSERT INTO app.ResidentHousehold(PropertyKey,HouseholdLabel)
  SELECT a.PropertyKey,v.Label
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey
  JOIN(VALUES(N'demo.living.prearrival',N'Maya''s home'),(N'demo.living.community',N'Mateo''s home'))v(Subject,Label) ON v.Subject=u.ExternalSubject;

  INSERT INTO app.HouseholdMember(ResidentHouseholdKey,ResidentProfileKey,FirstName,Shared,IntroText,InterestCodes)
  SELECT h.ResidentHouseholdKey,rp.ResidentProfileKey,v.FirstName,v.Shared,v.IntroText,v.InterestCodes
  FROM(VALUES
   (N'Maya''s home',N'demo.living.prearrival',N'Maya',0,CAST(NULL AS NVARCHAR(200)),CAST(NULL AS NVARCHAR(100)),1),
   (N'Maya''s home',CAST(NULL AS NVARCHAR(100)),N'Ines',1,N'Second-year, studying biology. I cook a lot and do not mind sharing.',N'COOKING,FILM,EARLY_BIRD',2),
   (N'Maya''s home',CAST(NULL AS NVARCHAR(100)),N'Tess',0,CAST(NULL AS NVARCHAR(200)),CAST(NULL AS NVARCHAR(100)),3),
   (N'Mateo''s home',N'demo.living.community',N'Mateo',1,N'Engineering, mostly at the library. Happy to swap chores around exams.',N'STUDY_GROUP,SPORT',1),
   (N'Mateo''s home',CAST(NULL AS NVARCHAR(100)),N'Noor',1,N'Music student. I practise with headphones after ten.',N'MUSIC,NIGHT_OWL,QUIET_HOME',2),
   (N'Mateo''s home',CAST(NULL AS NVARCHAR(100)),N'Kai',0,CAST(NULL AS NVARCHAR(200)),CAST(NULL AS NVARCHAR(100)),3))v(Label,Subject,FirstName,Shared,IntroText,InterestCodes,Ord)
  JOIN app.ResidentHousehold h ON h.HouseholdLabel=v.Label
  LEFT JOIN app.AppUser u ON u.ExternalSubject=v.Subject
  LEFT JOIN app.ResidentProfile rp ON rp.AppUserKey=u.AppUserKey
  ORDER BY h.ResidentHouseholdKey,v.Ord;

  INSERT INTO app.HouseholdAgreementVersion(ResidentHouseholdKey,VersionNo,ChoicesText,ProposedByMemberKey)
  SELECT h.ResidentHouseholdKey,1,N'QUIET=22,GUESTS=1,CLEANING=ROTA,FOOD=LABEL',m.HouseholdMemberKey
  FROM app.ResidentHousehold h JOIN app.HouseholdMember m ON m.ResidentHouseholdKey=h.ResidentHouseholdKey AND m.FirstName=N'Kai' WHERE h.HouseholdLabel=N'Mateo''s home';

  INSERT INTO app.HouseholdAgreementConfirm(HouseholdAgreementVersionKey,HouseholdMemberKey)
  SELECT v.HouseholdAgreementVersionKey,m.HouseholdMemberKey
  FROM app.HouseholdAgreementVersion v JOIN app.HouseholdMember m ON m.ResidentHouseholdKey=v.ResidentHouseholdKey AND m.FirstName IN(N'Kai',N'Noor');
 END
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
