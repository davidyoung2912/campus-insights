/*
Campus Insights - Campus Family guarantor seed (FAM9) (db/seed/58-family-guarantor.sql)
Run after db/01-schema.sql and seeds 09, 15 and 17. Gives the demonstration guarantor a matched obligation with two dated records (the first and one change) and one answered question.
Re-running puts them back and removes questions the guarantor added. All fictional. One atomic transaction.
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
 DECLARE @Rel BIGINT=(SELECT r.RelationshipKey FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey
                     WHERE u.ExternalSubject=N'demo.family.guarantor' AND r.ProductCode=N'family' AND r.RelationshipCode=N'GUARANTOR');
 IF @Rel IS NULL RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);

 DELETE FROM app.FamilyGuaranty WHERE RelationshipKey=@Rel;
 INSERT INTO app.FamilyGuaranty(RelationshipKey,VersionNo,KindCode,MatchCode,SourceReference,CoveredCode,LimitAmount,EffectiveDate,EndDate,RecordedUtc)
 VALUES(@Rel,1,N'ORIGINAL',N'MATCHED',N'GTY-DEMO-0001',N'RENT_AND_FEES',12000,'2026-12-01','2027-12-31','2026-11-02T10:00:00'),
       (@Rel,2,N'CHANGE',N'MATCHED',N'GTY-DEMO-0001',N'RENT_AND_FEES',11400,'2026-12-01','2027-12-31','2026-12-09T15:30:00');

 DELETE FROM app.FamilySupportCase WHERE RelationshipKey=@Rel;
 INSERT INTO app.FamilySupportCase(RelationshipKey,ReferenceCode,TopicCode,MessageText,StatusCode,AnswerText,CreatedAtUtc,AnsweredAtUtc)
 VALUES(@Rel,N'FQ-GUAR0001',N'GUARANTY',N'Does the guaranty cover a renewal of the lease?',N'ANSWERED',N'Not by itself. A renewal would be recorded as a new dated record here.','2026-12-05T14:00:00','2026-12-07T09:00:00');
 COMMIT TRANSACTION;
 PRINT 'Campus Insights Campus Family guarantor seed (FAM9) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 58-family-guarantor.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
