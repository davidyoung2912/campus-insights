/*
Campus Insights - Campus Living renewal seed (Campus Living CL11) (db/seed/37-living-renewal.sql)
Run after db/01-schema.sql and seeds 09 and 35. All people, codes and figures are fictional.
Gives each of the six demonstration residents an offer worked out from their lease's monthly rent (early 2% more, standard 4.5%, another home 3%, a larger room 14%; early rate for 14 days,
offer open 45; 12 months), so anyone walked into the renewal phase has one. Sam has already answered that they are moving out. Chloe shares a home with three fictional roommates, two of whom
have answered. One atomic transaction. It skips each part that is already loaded.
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
 IF NOT EXISTS(SELECT 1 FROM app.ResidentRenewalOffer)
 BEGIN
  INSERT INTO app.ResidentRenewalOffer(ResidentProfileKey,CurrentRent,EarlyRent,StandardRent,TransferRent,UpgradeRent,EarlyDays,OpenDays,TermMonths)
  SELECT rp.ResidentProfileKey,x.Rent,ROUND(x.Rent*1.02,0),ROUND(x.Rent*1.045,0),ROUND(x.Rent*1.03,0),ROUND(x.Rent*1.14,0),14,45,12
  FROM app.ResidentProfile rp
  JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey
  JOIN dw.FactLeaseAgreement l ON l.LeaseKey=a.LeaseKey
  CROSS APPLY(SELECT CONVERT(DECIMAL(9,2),l.ContractualMonthlyRent) AS Rent)x;

  /* Sam said twenty days after the offer that they are moving out to finish their studies. */
  INSERT INTO app.ResidentRenewalDecision(ResidentProfileKey,AnswerCode,ReasonCode,WordingVersion,DecidedDaysAfterOffer)
  SELECT rp.ResidentProfileKey,N'LEAVE',N'GRADUATING',N'1',20
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey WHERE u.ExternalSubject=N'demo.living.moveout';
 END

 IF NOT EXISTS(SELECT 1 FROM app.ResidentHousehold WHERE HouseholdLabel=N'Chloe''s home')
 BEGIN
  INSERT INTO app.ResidentHousehold(PropertyKey,HouseholdLabel)
  SELECT a.PropertyKey,N'Chloe''s home'
  FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey
  WHERE u.ExternalSubject=N'demo.living.renewal';

  INSERT INTO app.HouseholdMember(ResidentHouseholdKey,ResidentProfileKey,FirstName,Shared,IntroText,InterestCodes)
  SELECT h.ResidentHouseholdKey,rp.ResidentProfileKey,v.FirstName,v.Shared,CAST(NULL AS NVARCHAR(200)),CAST(NULL AS NVARCHAR(100))
  FROM(VALUES(N'demo.living.renewal',N'Chloe',0,1),(CAST(NULL AS NVARCHAR(100)),N'Ari',1,2),(CAST(NULL AS NVARCHAR(100)),N'Devi',1,3),(CAST(NULL AS NVARCHAR(100)),N'Lou',0,4))v(Subject,FirstName,Shared,Ord)
  JOIN app.ResidentHousehold h ON h.HouseholdLabel=N'Chloe''s home'
  LEFT JOIN app.AppUser u ON u.ExternalSubject=v.Subject
  LEFT JOIN app.ResidentProfile rp ON rp.AppUserKey=u.AppUserKey
  ORDER BY v.Ord;

  INSERT INTO app.HouseholdRenewalMark(HouseholdMemberKey)
  SELECT m.HouseholdMemberKey FROM app.HouseholdMember m JOIN app.ResidentHousehold h ON h.ResidentHouseholdKey=m.ResidentHouseholdKey
  WHERE h.HouseholdLabel=N'Chloe''s home' AND m.FirstName IN(N'Ari',N'Devi');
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
