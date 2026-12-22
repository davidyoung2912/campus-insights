/*
Campus Insights - move-in days (industry expansion V2k, E8) (db/seed/75-v2-movedays.sql)
Run after db/01-schema.sql and the earlier seeds. Arrival slots and bookings for the 2026 and 2027 move-ins. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.FactLeaseAgreement) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactArrivalSlot)
 BEGIN
  /* Four days of hourly slots before each fall term starts at each property. */
  ;WITH T AS(SELECT p.PropertyKey,p.TotalBedCapacity,t.StartDate,t.AcademicTermCode
             FROM dw.DimProperty p JOIN dw.DimAcademicTerm t ON t.CampusKey=p.PrimaryCampusKey AND t.AcademicTermCode IN(N'2026-27-FALL',N'2027-28-FALL'))
  INSERT INTO dw.FactArrivalSlot(PropertyKey,SlotStart,Capacity,StaffCount)
  SELECT T.PropertyKey,DATEADD(HOUR,h.H,CONVERT(datetime2(0),DATEADD(DAY,-d.D,T.StartDate))),
         CASE WHEN T.TotalBedCapacity/30>4 THEN T.TotalBedCapacity/30 ELSE 4 END,1+T.TotalBedCapacity/300
  FROM T CROSS JOIN(VALUES(1),(2),(3),(4))d(D) CROSS JOIN(VALUES(9),(10),(11),(12),(13),(14),(15),(16))h(H);

  /* Late morning of the first day fills past capacity. The 2026 arrivals have happened, with queues and the faults found; 2027 bookings are made through the spring and summer. */
  ;WITH L AS(SELECT l.LeaseKey,l.PropertyKey,t.AcademicTermCode Term,s.DateValue Starts,(l.LeaseKey*139)%1000 H
             FROM dw.FactLeaseAgreement l
             JOIN dw.DimAcademicTerm t ON t.AcademicTermKey=l.AcademicTermKey AND t.AcademicTermCode IN(N'2026-27-FALL',N'2027-28-FALL')
             JOIN dw.DimDate s ON s.DateKey=l.LeaseStartDateKey WHERE l.LeaseStatusCode<>N'CANCELLED'),
  A AS(SELECT L.*,CASE WHEN L.H<400 THEN 4 ELSE 1+L.H%4 END DayBefore,CASE WHEN L.H<150 THEN 10 ELSE 9+CONVERT(int,(L.LeaseKey*149)%8) END Hr FROM L)
  INSERT INTO dw.FactArrival(PropertyKey,LeaseKey,SlotStart,BookedDate,ArrivedDate,QueueMinutes,IssueCode)
  SELECT A.PropertyKey,A.LeaseKey,DATEADD(HOUR,A.Hr,CONVERT(datetime2(0),DATEADD(DAY,-A.DayBefore,A.Starts))),
         DATEADD(DAY,-20-CONVERT(int,(A.LeaseKey*151)%100),A.Starts),
         CASE WHEN A.Term=N'2026-27-FALL' AND A.H%50<>0 THEN DATEADD(DAY,-A.DayBefore,A.Starts) END,
         CASE WHEN A.Term=N'2026-27-FALL' AND A.H%50<>0 THEN CASE WHEN A.Hr=10 THEN 20 ELSE 5 END+CONVERT(int,A.LeaseKey%18) END,
         CASE WHEN A.Term=N'2026-27-FALL' AND A.H%12=1 THEN CHOOSE(1+CONVERT(int,(A.LeaseKey*157)%10),N'CLEANING',N'CLEANING',N'CLEANING',N'DAMAGE',N'DAMAGE',N'KEY_FOB',N'INTERNET',N'INTERNET',N'APPLIANCE',N'FURNITURE') END
  FROM A;
 END
 COMMIT TRANSACTION;
 PRINT N'move-in days (industry expansion V2k, E8) seed complete.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
