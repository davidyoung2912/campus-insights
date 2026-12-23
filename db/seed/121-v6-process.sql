/*
Campus Insights - demonstration process history for Where the time goes (industry expansion V6d) (db/seed/121-v6-process.sql)
Run after db/01-schema.sql and the other seeds. Dated steps for unit turns, purchases and approvals at every property, by team, with one recorded process change for each. Invented history.
Re-running changes nothing that is already there. Everything is fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactProcessStep)
 BEGIN
  INSERT INTO dw.FactProcessChange(ProcessCode,ChangeDate,DescriptionText)
  SELECT v.ProcessCode,v.ChangeDate,v.DescriptionText
  FROM (VALUES(N'TURN','2026-10-01',N'Inspection booked at move-out instead of after it'),(N'PURCHASE','2026-10-15',N'One approval, not two, under the property limit'),
              (N'APPROVAL','2026-11-01',N'A weekly decision slot replaced ad hoc review')) v(ProcessCode,ChangeDate,DescriptionText)
  WHERE NOT EXISTS(SELECT 1 FROM dw.FactProcessChange c WHERE c.ProcessCode=v.ProcessCode);

  /* Each step's usual days, the days it may vary by, and how many days the change took off it. */
  DECLARE @steps TABLE(ProcessCode NVARCHAR(10) NOT NULL, Seq SMALLINT NOT NULL, StepCode NVARCHAR(24) NOT NULL, TeamCode NVARCHAR(24) NOT NULL, BaseDays INT NOT NULL, Spread INT NOT NULL, Saved INT NOT NULL);
  INSERT INTO @steps VALUES
   (N'TURN',1,N'INSPECT',N'PROPERTY',3,3,2),(N'TURN',2,N'REPAIR',N'FACILITIES',4,4,0),(N'TURN',3,N'PAINT',N'FACILITIES',2,2,0),(N'TURN',4,N'CLEAN',N'FACILITIES',1,2,0),(N'TURN',5,N'SIGN_OFF',N'PROPERTY',2,3,0),
   (N'PURCHASE',1,N'REQUEST',N'PROPERTY',1,2,0),(N'PURCHASE',2,N'APPROVE',N'FINANCE',5,4,2),(N'PURCHASE',3,N'ORDER',N'PROCUREMENT',2,2,0),(N'PURCHASE',4,N'RECEIVE',N'PROPERTY',6,5,0),(N'PURCHASE',5,N'PAY',N'FINANCE',8,6,0),
   (N'APPROVAL',1,N'RAISE',N'PROPERTY',1,1,0),(N'APPROVAL',2,N'REVIEW',N'FINANCE',4,4,1),(N'APPROVAL',3,N'DECIDE',N'ASSET',6,5,3);

  DECLARE @cases TABLE(ProcessCode NVARCHAR(10) NOT NULL, PropertyKey BIGINT NOT NULL, CaseNo INT NOT NULL, StartDate DATE NOT NULL, CaseRef NVARCHAR(40) NOT NULL);
  INSERT INTO @cases
  SELECT x.ProcessCode,p.PropertyKey,n.value,DATEADD(DAY,(n.value-1)*6+CAST(p.PropertyKey%4 AS INT),CAST('2026-08-01' AS DATE)),
         x.ProcessCode+N'-'+p.PropertyCode+N'-'+CONVERT(nvarchar(4),n.value)
  FROM dw.DimProperty p CROSS JOIN (VALUES(N'TURN'),(N'PURCHASE'),(N'APPROVAL')) x(ProcessCode)
  CROSS JOIN (SELECT TOP (24) ROW_NUMBER() OVER(ORDER BY object_id) AS value FROM sys.all_objects) n;

  /* The days each step took, then the running total gives when it was entered and left. */
  ;WITH D AS(
   SELECT c.ProcessCode,c.PropertyKey,c.CaseRef,c.StartDate,s.Seq,s.StepCode,s.TeamCode,
     s.BaseDays+((c.CaseNo*7+CAST(c.PropertyKey AS INT)+s.Seq*3)%(s.Spread+1))-CASE WHEN c.StartDate>=h.ChangeDate THEN s.Saved ELSE 0 END AS Days, c.CaseNo
   FROM @cases c JOIN @steps s ON s.ProcessCode=c.ProcessCode JOIN dw.FactProcessChange h ON h.ProcessCode=c.ProcessCode),
  R AS(SELECT D.*, SUM(Days) OVER(PARTITION BY ProcessCode,CaseRef ORDER BY Seq ROWS UNBOUNDED PRECEDING) AS Through FROM D)
  INSERT INTO dw.FactProcessStep(ProcessCode,PropertyKey,CaseRef,StepSequence,StepCode,TeamCode,EnteredDate,LeftDate,IsReturn)
  SELECT ProcessCode,PropertyKey,CaseRef,Seq,StepCode,TeamCode,DATEADD(DAY,Through-Days,StartDate),DATEADD(DAY,Through,StartDate),0 FROM R;

  /* Every sixth case comes back: its second step is done again after the last. */
  INSERT INTO dw.FactProcessStep(ProcessCode,PropertyKey,CaseRef,StepSequence,StepCode,TeamCode,EnteredDate,LeftDate,IsReturn)
  SELECT last.ProcessCode,last.PropertyKey,last.CaseRef,last.StepSequence+1,again.StepCode,again.TeamCode,last.LeftDate,DATEADD(DAY,2+last.PropertyKey%3,last.LeftDate),1
  FROM dw.FactProcessStep last
  JOIN dw.FactProcessStep again ON again.ProcessCode=last.ProcessCode AND again.CaseRef=last.CaseRef AND again.StepSequence=2
  WHERE last.StepSequence=(SELECT MAX(m.StepSequence) FROM dw.FactProcessStep m WHERE m.ProcessCode=last.ProcessCode AND m.CaseRef=last.CaseRef)
    AND CAST(RIGHT(last.CaseRef,CHARINDEX(N'-',REVERSE(last.CaseRef))-1) AS INT)%6=0;
 END
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
