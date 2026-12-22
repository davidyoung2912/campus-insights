/*
Campus Insights - lead desk (industry expansion V2a, E25) (db/seed/65-v2-leads.sql)
Run after db/01-schema.sql and the earlier seeds. Contact history and lost reasons for the warehouse prospects who inquired from June 2026. All records are fictional.
One atomic transaction. It skips itself when already loaded, so it can be added to an existing database without a reset.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactProspect) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactLeadContact)
 BEGIN
  /* One row a prospect: when they asked, how long a first reply took (the warehouse's own response minutes), how many tries, and whether anyone replied. */
  DROP TABLE IF EXISTS #L;
  SELECT p.ProspectKey, p.PropertyKey,
         DATEADD(MINUTE, 60*CHOOSE(1+CONVERT(int,(p.ProspectKey*7)%10),9,11,12,12,13,15,17,19,20,22)+CONVERT(int,(p.ProspectKey*13)%60), CONVERT(datetime2(3), d.DateValue)) AskedAt,
         COALESCE(e.Minutes, 240) ReplyMinutes,
         CONVERT(bit, CASE WHEN (p.ProspectKey*31)%100 < CASE WHEN dp.PropertyCode=N'W-004' THEN 14 ELSE 4 END THEN 0 ELSE 1 END) Answered,
         CASE WHEN dp.PropertyCode=N'W-004' THEN 1+CONVERT(int,((p.ProspectKey*17)%10)/8)
              ELSE 1+CONVERT(int,(p.ProspectKey*17)%4)+CASE WHEN EXISTS(SELECT 1 FROM dw.FactLeaseAgreement l WHERE l.ProspectKey=p.ProspectKey) THEN 1 ELSE 0 END END Tries,
         dp.PropertyCode, p.ProspectStatusCode, d.DateValue AskedDate
  INTO #L
  FROM dw.FactProspect p JOIN dw.DimDate d ON d.DateKey=p.FirstInquiryDateKey JOIN dw.DimProperty dp ON dp.PropertyKey=p.PropertyKey
  OUTER APPLY(SELECT MIN(le.ResponseMinutes) Minutes FROM dw.FactLeadEvent le WHERE le.ProspectKey=p.ProspectKey) e
  WHERE d.DateValue >= '2026-06-01';

  INSERT INTO dw.FactLeadContact(ProspectKey,PropertyKey,ContactAtUtc,DirectionCode,ChannelCode,OutcomeCode)
  SELECT ProspectKey,PropertyKey,AskedAt,N'IN',CHOOSE(1+CONVERT(int,(ProspectKey*3)%5),N'EMAIL',N'EMAIL',N'PHONE',N'TEXT',N'IN_PERSON'),N'INQUIRY' FROM #L;

  ;WITH N AS(SELECT v.n FROM(VALUES(1),(2),(3),(4),(5))v(n))
  INSERT INTO dw.FactLeadContact(ProspectKey,PropertyKey,ContactAtUtc,DirectionCode,ChannelCode,OutcomeCode)
  SELECT l.ProspectKey,l.PropertyKey,DATEADD(MINUTE,l.ReplyMinutes+(N.n-1)*2880,l.AskedAt),N'OUT',
         CHOOSE(1+CONVERT(int,(l.ProspectKey+N.n)%4),N'EMAIL',N'PHONE',N'TEXT',N'EMAIL'),
         CHOOSE(1+CONVERT(int,(l.ProspectKey*5+N.n)%5),N'REACHED',N'REACHED',N'NO_ANSWER',N'MESSAGE_LEFT',N'REACHED')
  FROM #L l JOIN N ON N.n<=l.Tries
  WHERE l.Answered=1;

  /* LOST REASONS: at W-004 people mostly say nobody replied (SCN-001). */
  INSERT INTO dw.FactLeadLoss(ProspectKey,PropertyKey,LostDate,ReasonCode)
  SELECT ProspectKey,PropertyKey,CASE WHEN DATEADD(DAY,10,AskedDate)>'2026-12-01' THEN AskedDate ELSE DATEADD(DAY,10,AskedDate) END,
         CASE WHEN Answered=0 OR (PropertyCode=N'W-004' AND (ProspectKey*19)%10<6) THEN N'NO_REPLY'
              ELSE CHOOSE(1+CONVERT(int,(ProspectKey*23)%10),N'PRICE',N'PRICE',N'PRICE',N'LOCATION',N'CHOSE_ELSEWHERE',N'CHOSE_ELSEWHERE',N'PLANS_CHANGED',N'NO_AVAILABILITY',N'PRICE',N'CHOSE_ELSEWHERE') END
  FROM #L WHERE ProspectStatusCode=N'LOST';
  DROP TABLE #L;
 END
 COMMIT TRANSACTION;
 PRINT N'Lead desk seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
