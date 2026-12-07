/*
Campus Insights - P3-001 SQL fixture check (db/fixtures/partnerships-fixture.sql)

Phase 12. Proves that sem.fnPartnershipObligations returns the hand-calculated counts in docs/kpi-fixtures.md section 17 (an obligation is complete only with its evidence), and that
app.fnAllowedAgreement only reaches an agreement through a grant of its OWN scope type (a region grant, which does reach the property, does not reach the agreement). Run it AFTER
db/01-schema.sql and db/seed/01-synthetic-seed.sql (it needs the USD currency), inside the CampusInsights database.

What it does: inserts one fictional property (code FX-P), a university, three agreements with eight obligations, two fictional users (one with a PARTNERSHIP grant on one agreement, one with a REGION
grant on the fixture region); compares what the function returns with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing it inserts is kept. It changes no demo data.
Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

As-of 2026-12-06, period 2026-09-07 to 2026-12-06, due-soon horizon 30 days. Expect: every Result column says PASS (a final summary row says how many FAIL).
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO
IF DB_NAME() <> N'CampusInsights'
BEGIN
 RAISERROR(N'Run this script in the CampusInsights database (sqlcmd -d CampusInsights, or select it in SSMS). Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
IF OBJECT_ID(N'app.fnAllowedAgreement',N'IF') IS NULL
BEGIN
 RAISERROR(N'app.fnAllowedAgreement does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06',@From DATE='2026-09-07',@To DATE='2026-12-06',@Now DATETIME2(3)='2026-12-06T12:00:00';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-P') RAISERROR(N'FX-P fixture property already exists; remove it first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 IF @cur IS NULL RAISERROR(N'Seed the database first (ref.Currency is empty).',16,1);
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FXP-REG',N'Fixture Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimMarket(MarketCode,MarketName,RegionKey) VALUES(N'FXP-MKT',N'Fixture Market',@reg);
 DECLARE @mkt BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FXP-UNI',N'Fixture University');
 DECLARE @uni BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimCampus(CampusCode,CampusName,UniversityKey,MarketKey,CalendarProfileCode) VALUES(N'FXP-CAM',N'Fixture Campus',@uni,@mkt,N'SEMESTER');
 DECLARE @cam BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimProperty(PropertyCode,PropertyName,RegionKey,MarketKey,PrimaryCampusKey,CurrencyId,PropertyTypeCode,ArchetypeCode,OperatingStageCode,PropertyTimeZone,TotalBedCapacity,TargetRentableBeds)
 VALUES(N'FX-P',N'FX-P fixture',@reg,@mkt,@cam,@cur,N'MID_RISE',N'FIXTURE',N'STABILISED',N'Eastern Standard Time',9,9);
 DECLARE @p BIGINT=SCOPE_IDENTITY();
 INSERT INTO dw.DimUniversity(UniversityCode,UniversityName) VALUES(N'FXP-U1',N'Juniper University'),(N'FXP-U2',N'Cedar University'),(N'FXP-U3',N'Quiet University');
 INSERT INTO dw.FactPartnershipAgreement(AgreementCode,UniversityKey,PropertyKey,AgreementTypeCode,AgreementStatusCode,EffectiveStartDate)
 SELECT v.Code,u.UniversityKey,@p,v.Type,N'ACTIVE','2020-01-01' FROM(VALUES(N'FXP-JUN',N'FXP-U1',N'P3'),(N'FXP-CED',N'FXP-U2',N'JV'),(N'FXP-QUI',N'FXP-U3',N'P3'))v(Code,Uni,Type) JOIN dw.DimUniversity u ON u.UniversityCode=v.Uni;
 DECLARE @aj BIGINT=(SELECT PartnershipAgreementKey FROM dw.FactPartnershipAgreement WHERE AgreementCode=N'FXP-JUN'),@ac BIGINT=(SELECT PartnershipAgreementKey FROM dw.FactPartnershipAgreement WHERE AgreementCode=N'FXP-CED'),@aq BIGINT=(SELECT PartnershipAgreementKey FROM dw.FactPartnershipAgreement WHERE AgreementCode=N'FXP-QUI');
 INSERT INTO dw.FactPartnershipObligation(PartnershipAgreementKey,ObligationCode,ObligationName,DueDate,ObligationStatusCode,EvidenceStatusCode,InternalOwnerRoleCode) VALUES
  (@aj,N'J-1',N'Q1 report','2026-09-30',N'COMPLETE',N'COMPLETE',N'UNIVERSITY_PARTNERSHIP'),(@aj,N'J-2',N'Q2 report','2026-10-15',N'ACCEPTED',N'ACCEPTED',N'UNIVERSITY_PARTNERSHIP'),
  (@aj,N'J-3',N'Q3 report','2026-11-20',N'IN_PROGRESS',N'INCOMPLETE',N'UNIVERSITY_PARTNERSHIP'),(@aj,N'J-4',N'Insurance certificate','2026-12-16',N'OPEN',N'NOT_STARTED',N'FINANCE'),
  (@aj,N'J-5',N'Annual audit','2027-03-31',N'OPEN',N'NOT_STARTED',N'FINANCE'),
  (@ac,N'C-1',N'Q3 report','2026-10-31',N'COMPLETE',N'INCOMPLETE',N'UNIVERSITY_PARTNERSHIP'),(@ac,N'C-2',N'Capital evidence','2026-11-30',N'IN_PROGRESS',N'NOT_STARTED',N'DEVELOPMENT'),
  (@aq,N'Q-1',N'Annual audit','2027-03-31',N'OPEN',N'NOT_STARTED',N'FINANCE');

 DECLARE @c TABLE(Code NVARCHAR(50),DueIn INT,Done INT,Opn INT,Overdue INT,Soon INT,Evid INT);
 INSERT INTO @c SELECT a.AgreementCode,x.DueInPeriod,x.CompletedInPeriod,x.OpenCount,x.OverdueCount,x.DueSoonCount,x.EvidenceIncompleteCount FROM sem.fnPartnershipObligations(@From,@To,@AsOf,30) x JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=x.PartnershipAgreementKey WHERE a.AgreementCode LIKE N'FXP-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Juniper due in period (J-1, J-2, J-3; J-4 and J-5 fall after the as-of date)',3,DueIn,N'' FROM @c WHERE Code=N'FXP-JUN';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Juniper completed in period (COMPLETE and ACCEPTED with evidence)',2,Done,N'' FROM @c WHERE Code=N'FXP-JUN';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Juniper open (J-3, J-4, J-5)',3,Opn,N'' FROM @c WHERE Code=N'FXP-JUN';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Juniper overdue (J-3)',1,Overdue,N'' FROM @c WHERE Code=N'FXP-JUN';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Juniper due soon (J-4, due in 10 days)',1,Soon,N'' FROM @c WHERE Code=N'FXP-JUN';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Cedar completed in period: work done without evidence does not count',0,Done,N'' FROM @c WHERE Code=N'FXP-CED';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Cedar overdue (both)',2,Overdue,N'' FROM @c WHERE Code=N'FXP-CED';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Cedar evidence incomplete (both)',2,Evid,N'' FROM @c WHERE Code=N'FXP-CED';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Quiet has nothing due in the period (no rate, not 0 of 0)',0,DueIn,N'' FROM @c WHERE Code=N'FXP-QUI';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'P3-001 overall: 2 of 5 (a ratio of sums, not the mean of 0 and 2/3)',0.4,CAST(SUM(Done)*1.0/NULLIF(SUM(DueIn),0) AS DECIMAL(19,6)),N'' FROM @c;

 /* Restricted scope: a PARTNERSHIP grant reaches only that agreement; a REGION grant on the fixture region reaches none. */
 INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic) VALUES(N'fx.partner.user',N'Fixture Partner User',N'fx.partner@campusinsights.local',1),(N'fx.region.user2',N'Fixture Region User',N'fx.region2@campusinsights.local',1);
 DECLARE @up BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'fx.partner.user'),@ur BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'fx.region.user2');
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PartnershipAgreementKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject) VALUES(@up,N'PARTNERSHIP',@aj,N'ALLOW','2026-01-01',N'fixture');
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,RegionKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject) VALUES(@ur,N'REGION',@reg,N'ALLOW','2026-01-01',N'fixture');
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'PARTNERSHIP grant reaches exactly one agreement',1,COUNT(*),N'' FROM app.fnAllowedAgreement(@up,@Now);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'... and it is Juniper',1,COUNT(*),N'' FROM app.fnAllowedAgreement(@up,@Now) WHERE PartnershipAgreementKey=@aj;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'REGION grant reaches none of the agreements',0,COUNT(*),N'' FROM app.fnAllowedAgreement(@ur,@Now);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'... although it does reach the property (ordinary analytics)',1,COUNT(*),N'' FROM app.fnAllowedProperty(@ur,@Now) WHERE PropertyKey=@p;
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,PropertyKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject) VALUES(@up,N'PROPERTY',@p,N'DENY','2026-01-01',N'fixture');
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'A DENY on the agreement''s property removes the agreement',0,COUNT(*),N'' FROM app.fnAllowedAgreement(@up,@Now);

 ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 INSERT INTO @R(CheckName,Expected,Actual,Result) VALUES(N'SCRIPT ERROR: '+ERROR_MESSAGE(),0,1,N'FAIL');
END CATCH;

UPDATE @R SET Result=CASE WHEN Result=N'FAIL' THEN N'FAIL' WHEN (Expected IS NULL AND Actual IS NULL) OR Expected=Actual THEN N'PASS' ELSE N'FAIL' END;
SELECT Seq,CheckName,Expected,Actual,Result FROM @R ORDER BY Seq;
SELECT N'SUMMARY' CheckName,COUNT(*) Checks,SUM(CASE WHEN Result=N'PASS' THEN 1 ELSE 0 END) Passed,SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END) Failed,
 CASE WHEN SUM(CASE WHEN Result=N'FAIL' THEN 1 ELSE 0 END)=0 THEN N'PASS' ELSE N'FAIL' END Result FROM @R;
IF EXISTS(SELECT 1 FROM dw.DimProperty WHERE PropertyCode=N'FX-P') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
