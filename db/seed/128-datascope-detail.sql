/*
Campus Insights - DataScope added fields (db/seed/128-datascope-detail.sql), DataScope DS4c.
Run after db/01-schema.sql and seeds 01 to 127. Fills the new columns: turn delay reasons and stage dates, repeat visits, and tour format and outcome.
No existing amount, date or status changes. Choices come from a hash of the row's code or key. Fictional data; all shares are untuned starting values.
One atomic transaction. Each part fills only what is still empty.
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
/* Turn stages: inspection, then repairs, then cleaning, which together are the whole turn. */
UPDATE t SET InspectedDate=DATEADD(DAY,x.Inspect,s.DateValue),RepairedDate=DATEADD(DAY,-y.Clean,r.DateValue)
FROM dw.FactUnitTurn t JOIN dw.DimDate s ON s.DateKey=t.TurnStartDateKey JOIN dw.DimDate r ON r.DateKey=t.ReadyDateKey
CROSS APPLY(SELECT CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(t.TurnCode,N'i')),1,3)) H,DATEDIFF(DAY,s.DateValue,r.DateValue) N)k
CROSS APPLY(SELECT CASE WHEN 1+k.H%2>k.N THEN k.N ELSE 1+k.H%2 END Inspect)x
CROSS APPLY(SELECT CASE WHEN 1+k.H%3>k.N-x.Inspect THEN k.N-x.Inspect ELSE 1+k.H%3 END Clean)y
WHERE t.RepairedDate IS NULL AND k.N>=0;

/* Why a turn ran late (or is late while still open). Story: late four-bedroom (FP-4) turns mostly wait for parts. */
UPDATE t SET DelayReasonCode=CASE
  WHEN f.FloorPlanCode=N'FP-4' AND x.H<60 THEN N'PARTS_WAIT'
  WHEN x.H<35 THEN N'VENDOR_SCHEDULE' WHEN x.H<60 THEN N'DAMAGE_REPAIR' WHEN x.H<80 THEN N'LATE_MOVE_OUT' ELSE N'PARTS_WAIT' END
FROM dw.FactUnitTurn t JOIN dw.DimUnit u ON u.UnitKey=t.UnitKey JOIN dw.DimFloorPlan f ON f.FloorPlanKey=u.FloorPlanKey
LEFT JOIN dw.DimDate r ON r.DateKey=t.ReadyDateKey
CROSS APPLY(SELECT CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(t.TurnCode,N'r')),1,3))%100 H)x
WHERE t.DelayReasonCode IS NULL AND (r.DateValue IS NULL OR r.DateValue>t.RequiredReadyDate);

/* Repeat visits: an order opened within 30 days of an earlier completed one for the same trade by the same vendor at the same property.
   Story: the plumbing vendor that is slow at C-002 and S-004 is also called back more often there. */
IF NOT EXISTS(SELECT 1 FROM dw.FactWorkOrder WHERE RepeatOfWorkOrderKey IS NOT NULL)
 UPDATE w SET RepeatOfWorkOrderKey=e.WorkOrderKey
 FROM dw.FactWorkOrder w JOIN dw.DimDate o ON o.DateKey=w.OpenedDateKey JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey
 LEFT JOIN dw.DimVendor v ON v.VendorKey=w.VendorKey
 CROSS APPLY(SELECT TOP(1) b.WorkOrderKey FROM dw.FactWorkOrder b JOIN dw.DimDate c ON c.DateKey=b.CompletedDateKey
   WHERE b.PropertyKey=w.PropertyKey AND b.CategoryCode=w.CategoryCode AND b.VendorKey=w.VendorKey AND b.StatusCode=N'COMPLETED'
     AND c.DateValue<o.DateValue AND c.DateValue>=DATEADD(DAY,-30,o.DateValue)
     /* Never an order a held simulation season added: resetting the season deletes it. */
     AND NOT EXISTS(SELECT 1 FROM app.SimChange s WHERE s.TableName=N'FactWorkOrder' AND s.RowKey=b.WorkOrderKey)
   ORDER BY c.DateValue DESC,b.WorkOrderKey DESC) e
 WHERE w.StatusCode<>N'CANCELLED' AND CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(w.WorkOrderCode,N'x')),1,3))%100
   <CASE WHEN v.VendorCode=N'VEN-041' AND w.CategoryCode=N'PLUMBING' AND p.PropertyCode IN(N'C-002',N'S-004') THEN 40 ELSE 8 END;

/* Tour format and outcome. A prospect who leased was more often shown round in person. */
UPDATE e SET TourFormatCode=CASE WHEN x.F<k.InPerson THEN N'IN_PERSON' WHEN x.F<k.InPerson+15 THEN N'SELF_GUIDED' ELSE N'VIRTUAL' END,
  TourOutcomeCode=CASE WHEN k.Applied=1 THEN N'WANTS_TO_APPLY' WHEN x.O<45 THEN N'UNDECIDED' WHEN x.O<75 THEN N'PRICE_CONCERN' ELSE N'NOT_A_FIT' END
FROM dw.FactLeadEvent e
CROSS APPLY(SELECT CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(e.LeadEventKey,N'f')),1,3))%100 F,
   CONVERT(int,SUBSTRING(HASHBYTES('SHA2_256',CONCAT(e.LeadEventKey,N'o')),1,3))%100 O)x
CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM dw.FactLeaseAgreement l WHERE l.ProspectKey=e.ProspectKey) THEN 75 ELSE 50 END InPerson,
   CASE WHEN EXISTS(SELECT 1 FROM dw.FactApplication a WHERE a.ProspectKey=e.ProspectKey) THEN 1 ELSE 0 END Applied)k
WHERE e.EventTypeCode=N'TOUR_COMPLETED' AND e.TourFormatCode IS NULL;
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 128-datascope-detail.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
