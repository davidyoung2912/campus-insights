/*
Campus Insights - demonstration field checks (industry expansion V5e) (db/seed/110-v5-field.sql)
Run after db/01-schema.sql and the other seeds. A few checks of units at E-001 recorded by its demonstration property manager, so the Field checks page has something to show.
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
 DECLARE @pm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.pm.e001');
 DECLARE @property BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
 IF @pm IS NOT NULL AND @property IS NOT NULL AND NOT EXISTS(SELECT 1 FROM app.FieldCheck WHERE PropertyKey=@property)
 BEGIN
  DECLARE @units TABLE(RowNo INT PRIMARY KEY, UnitKey BIGINT NOT NULL);
  INSERT INTO @units SELECT TOP (3) ROW_NUMBER() OVER(ORDER BY UnitCode), UnitKey FROM dw.DimUnit WHERE PropertyKey=@property ORDER BY UnitCode;
  INSERT INTO app.FieldCheck(PropertyKey,UnitKey,KindCode,ByUserKey,BusinessDate,CreatedAtUtc)
  SELECT @property,u.UnitKey,v.KindCode,@pm,v.CheckedOn,DATEADD(HOUR,15,CAST(v.CheckedOn AS DATETIME2(3)))
  FROM (VALUES(1,N'MOVE_OUT','2026-12-18'),(2,N'INSPECTION','2026-12-19'),(3,N'WATER','2026-12-21')) v(RowNo,KindCode,CheckedOn) JOIN @units u ON u.RowNo=v.RowNo;
  INSERT INTO app.FieldCheckItem(FieldCheckKey,ItemCode,ConditionCode)
  SELECT f.FieldCheckKey,v.ItemCode,v.ConditionCode
  FROM app.FieldCheck f JOIN (VALUES
   (N'MOVE_OUT',N'ENTRY_DOOR',N'GOOD'),(N'MOVE_OUT',N'WALLS',N'DAMAGED'),(N'MOVE_OUT',N'FLOOR',N'WORN'),(N'MOVE_OUT',N'BED',N'GOOD'),(N'MOVE_OUT',N'DESK_CHAIR',N'MISSING'),(N'MOVE_OUT',N'KITCHEN',N'GOOD'),(N'MOVE_OUT',N'BATHROOM',N'GOOD'),(N'MOVE_OUT',N'SMOKE_ALARM',N'GOOD'),
   (N'INSPECTION',N'SMOKE_ALARM',N'GOOD'),(N'INSPECTION',N'EXTINGUISHER',N'GOOD'),(N'INSPECTION',N'WINDOWS',N'GOOD'),(N'INSPECTION',N'ELECTRICAL',N'GOOD'),(N'INSPECTION',N'PLUMBING',N'GOOD'),(N'INSPECTION',N'HEATING',N'NOT_CHECKED'),
   (N'WATER',N'KITCHEN_SINK',N'CLEAR'),(N'WATER',N'BATHROOM_SINK',N'SIGNS'),(N'WATER',N'SHOWER',N'CLEAR'),(N'WATER',N'TOILET',N'ACTIVE'),(N'WATER',N'CEILINGS',N'CLEAR')) v(KindCode,ItemCode,ConditionCode) ON v.KindCode=f.KindCode
  WHERE f.PropertyKey=@property;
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
