/*
Campus Insights - reviewed decisions with projected and actual figures (db/seed/124-v7-decisions.sql), industry expansion V7b.
Run after db/01-schema.sql and the other seeds, so that calibration has history. Invented. Re-running changes nothing that is already there.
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
 DECLARE @coo BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.coo');
 DECLARE @rm BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.regional.east');
 IF @coo IS NOT NULL AND @rm IS NOT NULL AND NOT EXISTS(SELECT 1 FROM app.DecisionFigure)
 BEGIN
  DECLARE @h TABLE(No INT PRIMARY KEY, Title NVARCHAR(160), Kind NVARCHAR(12), Unit NVARCHAR(10), Label NVARCHAR(60), Projected DECIMAL(19,4), Actual DECIMAL(19,4));
  INSERT @h VALUES
   (1,N'Raise the two-bedroom rate for fall',N'RENT',N'CURRENCY',N'Yearly rent added',48000,39500),
   (2,N'Hold rates at the newest building',N'RENT',N'NUMBER',N'Leases by March',210,226),
   (3,N'Offer a renewal credit',N'RENT',N'NUMBER',N'Renewals added',35,24),
   (4,N'Change the elevator contractor',N'VENDOR',N'DAYS',N'Days to repair',3,5),
   (5,N'Award turn painting to one firm',N'VENDOR',N'CURRENCY',N'Turn painting cost',62000,66200),
   (6,N'Move pest control to a new firm',N'VENDOR',N'CURRENCY',N'Yearly cost',28500,27900),
   (7,N'Add a weekend leasing desk',N'STAFFING',N'NUMBER',N'Extra leases',24,31),
   (8,N'Share a night technician',N'STAFFING',N'DAYS',N'Days to close urgent work',2,2),
   (9,N'Hire summer turn helpers',N'STAFFING',N'CURRENCY',N'Overtime avoided',19000,14800);
  INSERT app.DecisionRequest(Title,QuestionText,OptionsText,RecommendedOption,RequestedByUserKey,DeciderUserKey,NeededByDate,ReviewDate,IsCommittee,StatusCode,RequestedAtUtc,
    ChosenOption,ReasonText,DecidedByUserKey,DecidedAtUtc,ReviewOutcomeCode,ReviewNote,ReviewedByUserKey,ReviewedAtUtc,KindCode)
  SELECT h.Title,CONCAT(h.Title,N'?'),N'Do it'+NCHAR(10)+N'Leave it as it is',1,@rm,@coo,DATEADD(DAY,h.No*9,'20260301'),DATEADD(DAY,h.No*9+120,'20260301'),0,N'DECIDED',DATEADD(DAY,h.No*9-7,'20260301'),
    1,N'The figures supported it.',@coo,DATEADD(DAY,h.No*9,'20260301'),
    CASE WHEN ABS(h.Actual-h.Projected)<=h.Projected*0.1 THEN N'AS_EXPECTED' ELSE N'PARTLY' END,N'Recorded at the look back.',@coo,DATEADD(DAY,h.No*9+120,'20260301'),h.Kind
  FROM @h h;
  INSERT app.DecisionFigure(DecisionRequestKey,OptionNo,FigureNo,FigureLabel,UnitCode,ProjectedValue,BasisText,ActualValue)
  SELECT r.DecisionRequestKey,1,1,h.Label,h.Unit,h.Projected,N'Estimate made when asked (synthetic)',h.Actual
  FROM @h h JOIN app.DecisionRequest r ON r.Title=h.Title AND r.KindCode=h.Kind;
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
