/*
Campus Insights - INV-002, INV-003 and LEG-001 SQL fixture check (db/fixtures/investor-legal-fixture.sql)

Phase 12 part 4. Proves that sem.fnOwnershipPosition and sem.fnLegalObligations return the hand-calculated figures in docs/kpi-fixtures.md section 18 (the latest commitment snapshot on or
before the as-of date applies, later snapshots and distributions are not read, and a legal obligation is complete only with its evidence), and that app.fnAllowedVehicle only reaches a
vehicle through a grant of its OWN scope type (a region grant does not reach it). Run it AFTER db/01-schema.sql and db/seed/01-synthetic-seed.sql (it needs the USD currency), inside the
CampusInsights database.

What it does: inserts four fictional ownership vehicles (codes FXV-*) with commitment snapshots, distributions and legal obligations, and two fictional users (one with an OWNERSHIP_VEHICLE grant
on one vehicle, one with a REGION grant); compares what the functions return with the expected values; prints one PASS / FAIL row per check; then ROLLS BACK, so nothing it inserts is kept. It
changes no demo data. Safe to run as often as you like. If it fails part way, the CATCH block rolls back too.

As-of 2026-12-06, due-soon horizon 30 days. Expect: every Result column says PASS (a final summary row says how many FAIL).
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
IF OBJECT_ID(N'sem.fnOwnershipPosition',N'IF') IS NULL OR OBJECT_ID(N'sem.fnLegalObligations',N'IF') IS NULL
BEGIN
 RAISERROR(N'sem.fnOwnershipPosition or sem.fnLegalObligations does not exist: run db/01-schema.sql first. Nothing was changed.',16,1);
 SET NOEXEC ON;
END
GO
DECLARE @R TABLE(Seq INT IDENTITY(1,1),CheckName NVARCHAR(160) NOT NULL,Expected DECIMAL(19,6) NULL,Actual DECIMAL(19,6) NULL,Result NVARCHAR(10) NOT NULL);
DECLARE @AsOf DATE='2026-12-06',@Now DATETIME2(3)='2026-12-06T12:00:00';
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM dw.DimOwnershipVehicle WHERE VehicleCode=N'FXV-FUND') RAISERROR(N'FXV fixture vehicles already exist; remove them first. Nothing was changed.',16,1);
 DECLARE @cur BIGINT=(SELECT CurrencyId FROM ref.Currency WHERE CurrencyCode=N'USD');
 IF @cur IS NULL RAISERROR(N'Seed the database first (ref.Currency is empty).',16,1);
 INSERT INTO dw.DimOwnershipVehicle(VehicleCode,VehicleName,VehicleTypeCode) VALUES(N'FXV-FUND',N'Fixture Fund',N'FUND'),(N'FXV-JV',N'Fixture JV',N'JOINT_VENTURE'),(N'FXV-P3',N'Fixture P3',N'P3'),(N'FXV-SGL',N'Fixture Single',N'SINGLE_ASSET');
 DECLARE @vf BIGINT=(SELECT OwnershipVehicleKey FROM dw.DimOwnershipVehicle WHERE VehicleCode=N'FXV-FUND'),@vj BIGINT=(SELECT OwnershipVehicleKey FROM dw.DimOwnershipVehicle WHERE VehicleCode=N'FXV-JV'),
         @v3 BIGINT=(SELECT OwnershipVehicleKey FROM dw.DimOwnershipVehicle WHERE VehicleCode=N'FXV-P3'),@vs BIGINT=(SELECT OwnershipVehicleKey FROM dw.DimOwnershipVehicle WHERE VehicleCode=N'FXV-SGL');
 /* Fund has two snapshots on or before the as-of date (the later applies) and one after it (never read). Single has no snapshot. */
 INSERT INTO dw.FactOwnershipCommitment(OwnershipVehicleKey,AsOfDate,CommittedAmount,ContributedAmount,CurrencyId) VALUES
  (@vf,'2026-06-30',250000000,150000000,@cur),(@vf,'2026-09-30',250000000,180000000,@cur),(@vf,'2027-03-31',250000000,200000000,@cur),
  (@vj,'2026-09-30',60000000,60000000,@cur),(@v3,'2026-09-30',90000000,45000000,@cur);
 /* Fund distributions: two income, one capital on or before the as-of date; one income dated after it (never read). */
 INSERT INTO dw.FactOwnershipDistribution(OwnershipVehicleKey,DistributionDate,DistributionTypeCode,DistributionAmount,CurrencyId) VALUES
  (@vf,'2026-03-31',N'INCOME',3500000,@cur),(@vf,'2026-06-30',N'INCOME',4000000,@cur),(@vf,'2026-09-30',N'CAPITAL',12000000,@cur),(@vf,'2026-12-31',N'INCOME',5000000,@cur),
  (@vj,'2026-09-30',N'INCOME',2400000,@cur);
 INSERT INTO dw.FactLegalObligation(OwnershipVehicleKey,ObligationCode,ObligationName,CategoryCode,DueDate,ObligationStatusCode,EvidenceStatusCode,OwnerRoleCode) VALUES
  (@vf,N'FXV-L1',N'Audited statements',N'REPORTING','2026-10-31',N'COMPLETE',N'COMPLETE',N'FINANCE'),(@vf,N'FXV-L2',N'Investor tax package',N'TAX','2026-11-15',N'COMPLETE',N'INCOMPLETE',N'INVESTOR_REPORTING'),
  (@vf,N'FXV-L3',N'Compliance certificate',N'COMPLIANCE','2026-12-20',N'OPEN',N'NOT_STARTED',N'LEGAL_RISK'),
  (@vj,N'FXV-L9',N'Prior covenant certificate',N'FINANCING','2026-10-15',N'COMPLETE',N'COMPLETE',N'FINANCE'),(@vj,N'FXV-L4',N'Covenant certificate',N'FINANCING','2026-11-30',N'IN_PROGRESS',N'NOT_STARTED',N'FINANCE'),
  (@vj,N'FXV-L5',N'Insurance renewal',N'INSURANCE','2027-02-28',N'OPEN',N'NOT_STARTED',N'LEGAL_RISK'),
  (@v3,N'FXV-L6',N'Ground lease estoppel',N'PROPERTY','2026-09-30',N'ACCEPTED',N'ACCEPTED',N'LEGAL_RISK'),(@v3,N'FXV-L7',N'Annual attestation',N'COMPLIANCE','2027-03-31',N'OPEN',N'NOT_STARTED',N'LEGAL_RISK'),
  (@vs,N'FXV-L8',N'Good standing',N'ENTITY','2027-06-30',N'OPEN',N'NOT_STARTED',N'LEGAL_RISK');

 DECLARE @p TABLE(Code NVARCHAR(40),Committed DECIMAL(19,4),Contributed DECIMAL(19,4),Income DECIMAL(19,4),Capital DECIMAL(19,4),Reported DATE);
 INSERT INTO @p SELECT v.VehicleCode,x.CommittedAmount,x.ContributedAmount,x.IncomeDistributed,x.CapitalDistributed,x.ReportedAsOf FROM sem.fnOwnershipPosition(@AsOf) x JOIN dw.DimOwnershipVehicle v ON v.OwnershipVehicleKey=x.OwnershipVehicleKey WHERE v.VehicleCode LIKE N'FXV-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund committed (latest snapshot on or before the as-of date)',250000000,Committed,N'' FROM @p WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund contributed is the 2026-09-30 snapshot (180M), not the 2026-06-30 (150M) or the future 2027-03-31 one (200M)',180000000,Contributed,N'' FROM @p WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund snapshot date',20260930,CAST(CONVERT(CHAR(8),Reported,112) AS INT),N'' FROM @p WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund income distributed (3.5M + 4.0M; the 2026-12-31 distribution is not read yet)',7500000,Income,N'' FROM @p WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund capital distributed',12000000,Capital,N'' FROM @p WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'INV-002 Fund: 180M of 250M',0.72,CAST(Contributed/NULLIF(Committed,0) AS DECIMAL(19,6)),N'' FROM @p WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'INV-003 Fund: 19.5M of 180M',0.108333,CAST((Income+Capital)/NULLIF(Contributed,0) AS DECIMAL(19,6)),N'' FROM @p WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'JV income distributed',2400000,Income,N'' FROM @p WHERE Code=N'FXV-JV';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'P3 has no distributions: 0, a real zero',0,Income+Capital,N'' FROM @p WHERE Code=N'FXV-P3';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Single has no snapshot: committed is NULL, not 0',NULL,Committed,N'' FROM @p WHERE Code=N'FXV-SGL';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'INV-002 overall over the three vehicles with a snapshot: 285M of 400M (a ratio of sums, not the mean of the rates)',0.7125,CAST(SUM(Contributed)/NULLIF(SUM(Committed),0) AS DECIMAL(19,6)),N'' FROM @p WHERE Committed IS NOT NULL;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'INV-003 overall: 21.9M of 285M',0.076842,CAST(SUM(Income+Capital)/NULLIF(SUM(Contributed),0) AS DECIMAL(19,6)),N'' FROM @p WHERE Committed IS NOT NULL;

 DECLARE @c TABLE(Code NVARCHAR(40),DueTo INT,Done INT,Opn INT,Overdue INT,Soon INT,Evid INT);
 INSERT INTO @c SELECT v.VehicleCode,x.DueToDate,x.CompletedToDate,x.OpenCount,x.OverdueCount,x.DueSoonCount,x.EvidenceIncompleteCount FROM sem.fnLegalObligations(@AsOf,30) x JOIN dw.DimOwnershipVehicle v ON v.OwnershipVehicleKey=x.OwnershipVehicleKey WHERE v.VehicleCode LIKE N'FXV-%';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund due to date (L1, L2; L3 is due after the as-of date)',2,DueTo,N'' FROM @c WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund completed: work done without evidence (L2) does not count',1,Done,N'' FROM @c WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund open (L2, L3)',2,Opn,N'' FROM @c WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund overdue (L2)',1,Overdue,N'' FROM @c WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund due soon (L3, due in 14 days)',1,Soon,N'' FROM @c WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Fund evidence incomplete (L2, L3)',2,Evid,N'' FROM @c WHERE Code=N'FXV-FUND';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'JV due to date / completed (L9, L4 / L9)',21,DueTo*10+Done,N'' FROM @c WHERE Code=N'FXV-JV';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'JV overdue (L4)',1,Overdue,N'' FROM @c WHERE Code=N'FXV-JV';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'P3 due to date / completed (L6 accepted with evidence)',11,DueTo*10+Done,N'' FROM @c WHERE Code=N'FXV-P3';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Single has nothing due yet (no rate, not 0 of 0)',0,DueTo,N'' FROM @c WHERE Code=N'FXV-SGL';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Single is still counted as open',1,Opn,N'' FROM @c WHERE Code=N'FXV-SGL';
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'LEG-001 overall: 3 of 5 (a ratio of sums, not the mean of 0.5, 0.5 and 1)',0.6,CAST(SUM(Done)*1.0/NULLIF(SUM(DueTo),0) AS DECIMAL(19,6)),N'' FROM @c;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'Overdue overall (L2, L4)',2,SUM(Overdue),N'' FROM @c;

 /* Restricted scope: an OWNERSHIP_VEHICLE grant reaches only that vehicle; a REGION grant reaches none. */
 INSERT INTO dw.DimRegion(RegionCode,RegionName,SortOrder) VALUES(N'FXV-REG',N'Fixture Vehicle Region',99);
 DECLARE @reg BIGINT=SCOPE_IDENTITY();
 INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic) VALUES(N'fx.vehicle.user',N'Fixture Vehicle User',N'fx.vehicle@campusinsights.local',1),(N'fx.region.user3',N'Fixture Region User',N'fx.region3@campusinsights.local',1);
 DECLARE @uv BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'fx.vehicle.user'),@ur BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'fx.region.user3');
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,OwnershipVehicleKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject) VALUES(@uv,N'OWNERSHIP_VEHICLE',@vf,N'ALLOW','2026-01-01',N'fixture');
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,RegionKey,GrantTypeCode,EffectiveStartUtc,GrantedBySubject) VALUES(@ur,N'REGION',@reg,N'ALLOW','2026-01-01',N'fixture');
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'OWNERSHIP_VEHICLE grant reaches exactly one vehicle',1,COUNT(*),N'' FROM app.fnAllowedVehicle(@uv,@Now);
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'... and it is the Fund',1,COUNT(*),N'' FROM app.fnAllowedVehicle(@uv,@Now) WHERE OwnershipVehicleKey=@vf;
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'REGION grant reaches none of the vehicles',0,COUNT(*),N'' FROM app.fnAllowedVehicle(@ur,@Now);
 INSERT INTO app.UserScopeGrant(AppUserKey,ScopeTypeCode,OwnershipVehicleKey,GrantTypeCode,EffectiveStartUtc,EffectiveEndUtc,GrantedBySubject) VALUES(@ur,N'OWNERSHIP_VEHICLE',@vj,N'ALLOW','2026-01-01','2026-06-01',N'fixture');
 INSERT INTO @R(CheckName,Expected,Actual,Result) SELECT N'An OWNERSHIP_VEHICLE grant that has ended reaches nothing',0,COUNT(*),N'' FROM app.fnAllowedVehicle(@ur,@Now);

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
IF EXISTS(SELECT 1 FROM dw.DimOwnershipVehicle WHERE VehicleCode=N'FXV-FUND') PRINT 'WARNING: fixture rows are still present; the rollback did not run.';
GO
SET NOEXEC OFF;
GO
