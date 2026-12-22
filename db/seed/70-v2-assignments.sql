/*
Campus Insights - room assignment (industry expansion V2f, E3) (db/seed/70-v2-assignments.sql)
Run after db/01-schema.sql and the earlier seeds. Preferences, bed assignments and room change requests for this fall and next. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.BridgeLeaseSpaceAllocation) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactRoomAssignment)
 BEGIN
  DROP TABLE IF EXISTS #L;
  SELECT l.LeaseKey,l.PropertyKey,p.PropertyCode,t.AcademicTermCode Term,x.DateValue Signed,s.DateValue Starts,b.BedKey,
         CONVERT(bit,CASE WHEN (l.LeaseKey*73)%100<55 THEN 1 ELSE 0 END) Early,CONVERT(bit,CASE WHEN (l.LeaseKey*79)%100<60 THEN 1 ELSE 0 END) Quiet
  INTO #L
  FROM dw.FactLeaseAgreement l
  JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode IN(N'2026-27-FALL',N'2027-28-FALL')
  JOIN dw.DimProperty p ON p.PropertyKey=l.PropertyKey
  JOIN dw.DimDate x ON x.DateKey=l.ExecutedDateKey JOIN dw.DimDate s ON s.DateKey=l.LeaseStartDateKey
  JOIN dw.BridgeLeaseSpaceAllocation b ON b.LeaseKey=l.LeaseKey AND b.BedKey IS NOT NULL
  WHERE l.LeaseStatusCode<>N'CANCELLED';

  INSERT INTO dw.FactResidentPreference(LeaseKey,PropertyKey,EarlyRiser,PrefersQuiet) SELECT LeaseKey,PropertyKey,Early,Quiet FROM #L;

  /* This year's residents all have rooms. For next year most are placed a week after signing; S-004, which cannot seat its demand for four-bed units, places fewer. */
  INSERT INTO dw.FactRoomAssignment(LeaseKey,PropertyKey,BedKey,AssignedDate)
  SELECT LeaseKey,PropertyKey,BedKey,CASE WHEN DATEADD(DAY,7,Signed)>Starts THEN Starts ELSE DATEADD(DAY,7,Signed) END
  FROM #L WHERE Term=N'2026-27-FALL' OR (LeaseKey*83)%100<CASE WHEN PropertyCode=N'S-004' THEN 55 ELSE 82 END;

  /* People ask to move more often where they share with someone unlike them. */
  INSERT INTO dw.FactRoomChangeRequest(LeaseKey,PropertyKey,RequestedDate,ReasonCode)
  SELECT m.LeaseKey,m.PropertyKey,DATEADD(DAY,10+CONVERT(int,(m.LeaseKey*7)%80),m.Starts),
         CHOOSE(1+CONVERT(int,(m.LeaseKey*11)%8),N'ROOMMATE',N'ROOMMATE',N'NOISE',N'NOISE',N'SCHEDULE',N'ROOM',N'FRIENDS',N'ROOMMATE')
  FROM #L m
  CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM #L o JOIN dw.DimBed ob ON ob.BedKey=o.BedKey JOIN dw.DimBed mb ON mb.BedKey=m.BedKey
                 WHERE o.Term=m.Term AND ob.UnitKey=mb.UnitKey AND o.LeaseKey<>m.LeaseKey AND (o.Early<>m.Early OR o.Quiet<>m.Quiet)) THEN 6 ELSE 2 END Chance)c
  WHERE m.Term=N'2026-27-FALL' AND (m.LeaseKey*89)%100<c.Chance;
  DROP TABLE #L;
 END
 COMMIT TRANSACTION;
 PRINT N'room assignment (industry expansion V2f, E3) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
