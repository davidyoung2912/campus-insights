/*
Campus Insights - Campus Family authorized payer seed (FAM10) (db/seed/59-family-payer.sql)
Run after db/01-schema.sql and seeds 09, 15, 17 and 18. Gives the demonstration payer an authority record, statement references, three past payments (applied, reversed and declined) and one
answered question. Re-running puts them back and removes the payer's own payments, autopay, reminder choices and questions. All fictional. One atomic transaction.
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
 DECLARE @Rel BIGINT, @Profile BIGINT, @User BIGINT;
 SELECT @Rel=r.RelationshipKey, @Profile=r.ResidentProfileKey, @User=r.AppUserKey FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey
 WHERE u.ExternalSubject=N'demo.family.payer' AND r.ProductCode=N'family' AND r.RelationshipCode=N'PAYER';
 IF @Rel IS NULL RAISERROR(N'Load the Campus apps seed first (seed 15).',16,1);

 DELETE FROM app.FamilyPayerMandate WHERE RelationshipKey=@Rel;
 INSERT INTO app.FamilyPayerMandate(RelationshipKey,SourceReference,BasisCode,EffectiveDate,ExpiryDate,RecordedUtc)
 VALUES(@Rel,N'PAUTH-DEMO-0001',N'LEASE_PAYER_AUTHORIZATION','2026-11-01','2027-12-31','2026-11-01T09:00:00');

 DELETE FROM app.FamilyPaymentAttempt WHERE RelationshipKey=@Rel;
 DELETE FROM app.FamilyAutopay WHERE RelationshipKey=@Rel;
 DELETE FROM app.FamilyNotificationPref WHERE RelationshipKey=@Rel AND CategoryCode IN(N'PAY_DUE',N'PAY_FAILED',N'PAY_CONFIRMED');
 DELETE FROM app.FamilyCharge WHERE ResidentProfileKey=@Profile AND RelationshipCode=N'PAYER';
 INSERT INTO app.FamilyCharge(ResidentProfileKey,ChargeCode,RelationshipCode,Amount,DueDate,StatusCode,PaidAtUtc,PaidByUserKey,ConfirmationReference,StatementReference)
 VALUES(@Profile,N'FIRST_MONTH_RENT',N'PAYER',1150.00,'2026-12-20',N'DUE',NULL,NULL,NULL,N'STM-DEMO-2612'),
       (@Profile,N'PARKING_PERMIT',N'PAYER',220.00,'2026-12-10',N'DUE',NULL,NULL,NULL,N'STM-DEMO-2612'),
       (@Profile,N'UTILITY_SETUP',N'PAYER',75.00,'2026-11-15',N'PAID','2026-11-10T16:20:00',@User,N'PAY-DEMO0003',N'STM-DEMO-2611');

 INSERT INTO app.FamilyPaymentAttempt(RelationshipKey,FamilyChargeKey,ReferenceCode,ConfirmationReference,Amount,StatusCode,CreatedAtUtc,UpdatedAtUtc)
 SELECT @Rel,c.FamilyChargeKey,v.Ref,v.Receipt,c.Amount,v.Status,v.Made,v.Changed
 FROM(VALUES(N'UTILITY_SETUP',N'TXN-DEMO01',N'PAY-DEMO0003',N'APPLIED','2026-11-10T16:20:00','2026-11-12T08:00:00'),
            (N'FIRST_MONTH_RENT',N'TXN-DEMO02',N'PAY-DEMO0002',N'REVERSED','2026-11-28T11:05:00','2026-12-01T08:00:00'),
            (N'PARKING_PERMIT',N'TXN-DEMO03',NULL,N'DECLINED','2026-12-03T19:40:00','2026-12-03T19:40:00')) v(Code,Ref,Receipt,Status,Made,Changed)
 JOIN app.FamilyCharge c ON c.ResidentProfileKey=@Profile AND c.RelationshipCode=N'PAYER' AND c.ChargeCode=v.Code;

 DELETE FROM app.FamilySupportCase WHERE RelationshipKey=@Rel;
 INSERT INTO app.FamilySupportCase(RelationshipKey,ReferenceCode,TopicCode,MessageText,TransactionReference,StatusCode,AnswerText,CreatedAtUtc,AnsweredAtUtc)
 VALUES(@Rel,N'FQ-PAYR0001',N'REFUND',N'Why was my rent payment reversed after it was confirmed?',N'TXN-DEMO02',N'ANSWERED',N'The payment source reversed it, so the charge is due again. Nothing was taken from the resident''s account.','2026-12-02T10:00:00','2026-12-03T09:30:00');
 COMMIT TRANSACTION;
 PRINT 'Campus Insights Campus Family authorized payer seed (FAM10) done.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 59-family-payer.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
