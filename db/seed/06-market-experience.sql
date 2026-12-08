/*
Campus Insights - market and resident experience seed (expansion plan R5) (db/seed/06-market-experience.sql)
Run after db/01-schema.sql and the earlier seeds. All records are fictional.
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
 IF NOT EXISTS(SELECT 1 FROM dw.DimProperty) RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM dw.FactCampusEnrolment)
 BEGIN
  /* ENROLMENT: five autumns by campus. W-001's campus is shrinking while supply arrives (SCN-012). */
  ;WITH Y AS(SELECT y.FallYear FROM(VALUES(2022),(2023),(2024),(2025),(2026))y(FallYear))
  INSERT INTO dw.FactCampusEnrolment(CampusKey,FallYear,Enrolment,Applications,Admits,MarketBeds,SourceDate,ConfidenceCode)
  SELECT c.CampusKey,Y.FallYear,e.Enrolment,e.Enrolment*3/2,e.Enrolment*9/10,CONVERT(int,e.Enrolment*0.22)+(Y.FallYear-2022)*120,
         DATEFROMPARTS(Y.FallYear,10,15),CASE WHEN Y.FallYear=2026 THEN N'MEDIUM' ELSE N'HIGH' END
  FROM dw.DimCampus c CROSS JOIN Y
  CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM dw.DimProperty p WHERE p.PrimaryCampusKey=c.CampusKey AND p.PropertyCode=N'W-001') THEN -0.025 ELSE 0.012 END Growth)g
  CROSS APPLY(SELECT CONVERT(int,(14000+(c.CampusKey*3571)%22000)*(1+g.Growth*(Y.FallYear-2022))) Enrolment)e;

  /* SUPPLY PIPELINE: named competitors are fictional. Two matter: new beds beside E-004 this year (SCN-005) and a large delivery beside W-001 next year. */
  INSERT INTO dw.FactSupplyPipeline(PipelineCode,CampusKey,SupplyName,Beds,DeliveryYear,StageCode,DistanceKm,SourceDate,ConfidenceCode)
  SELECT N'SUP-'+CONVERT(nvarchar(10),c.CampusKey)+N'-'+CONVERT(nvarchar(2),v.n),c.CampusKey,CHOOSE(v.n,N'The Linden',N'Quarry Yard')+N' '+CONVERT(nvarchar(10),c.CampusKey),
         180+CONVERT(int,(c.CampusKey*97+v.n*131)%260),2027+CONVERT(int,(c.CampusKey+v.n)%3),CHOOSE(1+CONVERT(int,(c.CampusKey+v.n)%3),N'PROPOSED',N'APPROVED',N'UNDER_CONSTRUCTION'),
         0.4+CONVERT(int,(c.CampusKey+v.n*5)%18)*0.1,'20261101',N'MEDIUM'
  FROM dw.DimCampus c CROSS JOIN(VALUES(1),(2))v(n);
  INSERT INTO dw.FactSupplyPipeline(PipelineCode,CampusKey,SupplyName,Beds,DeliveryYear,StageCode,DistanceKm,SourceDate,ConfidenceCode)
  SELECT v.Code,p.PrimaryCampusKey,v.SupplyName,v.Beds,v.DeliveryYear,v.StageCode,v.DistanceKm,'20261101',N'HIGH'
  FROM(VALUES(N'SUP-E004-NEW',N'E-004',N'Ironworks Quarter',720,2026,N'DELIVERED',0.3),(N'SUP-W001-NEW',N'W-001',N'Cascade Point',940,2027,N'UNDER_CONSTRUCTION',0.5))v(Code,PropertyCode,SupplyName,Beds,DeliveryYear,StageCode,DistanceKm)
  JOIN dw.DimProperty p ON p.PropertyCode=v.PropertyCode;

  /* CAMPAIGNS for the 2027 cycle. Foundry Lofts' social campaign spends and brings no tours. */
  INSERT INTO dw.FactCampaign(CampaignCode,PropertyKey,ChannelCode,StartDate,EndDate,Budget,Spend,Impressions,Clicks,Leads,Tours,Applications,Leases)
  SELECT N'CMP-'+p.PropertyCode+N'-'+CONVERT(nvarchar(2),c.Seq),p.PropertyKey,c.ChannelCode,'20260901','20270815',b.Budget,
         CONVERT(decimal(19,4),ROUND(b.Budget*(0.28+((p.PropertyKey+c.Seq)%4)*0.04),2)),
         i.Impressions,i.Impressions/c.PerClick,i.Impressions/c.PerClick/12,
         i.Impressions/c.PerClick/12*x.Alive/3,i.Impressions/c.PerClick/12*x.Alive/6,i.Impressions/c.PerClick/12*x.Alive/9
  FROM dw.DimProperty p
  CROSS JOIN(VALUES(1,N'SEARCH',30,22),(2,N'SOCIAL',20,60),(3,N'CAMPUS_EVENT',6,4),(4,N'LISTING',15,30))c(Seq,ChannelCode,PerBed,PerClick)
  CROSS APPLY(SELECT CONVERT(decimal(19,4),c.PerBed*p.TotalBedCapacity) Budget)b
  CROSS APPLY(SELECT p.TotalBedCapacity*(CASE c.ChannelCode WHEN N'SOCIAL' THEN 220 WHEN N'SEARCH' THEN 90 WHEN N'LISTING' THEN 100 ELSE 14 END) Impressions)i
  CROSS APPLY(SELECT CASE WHEN p.PropertyCode=N'E-004' AND c.ChannelCode=N'SOCIAL' THEN 0 ELSE 1 END Alive)x;

  /* The same totals by month, so a trend adds back to the campaign: September 30%, October 32%, November the rest. */
  INSERT INTO dw.FactCampaignMonth(CampaignKey,MonthStartDate,Spend,Leads,Tours,Leases)
  SELECT c.CampaignKey,m.MonthStart,
         CASE WHEN m.Share IS NULL THEN c.Spend-ROUND(c.Spend*0.30,2)-ROUND(c.Spend*0.32,2) ELSE ROUND(c.Spend*m.Share,2) END,
         CASE WHEN m.Share IS NULL THEN c.Leads-c.Leads*30/100-c.Leads*32/100 ELSE c.Leads*CONVERT(int,m.Share*100)/100 END,
         CASE WHEN m.Share IS NULL THEN c.Tours-c.Tours*30/100-c.Tours*32/100 ELSE c.Tours*CONVERT(int,m.Share*100)/100 END,
         CASE WHEN m.Share IS NULL THEN c.Leases-c.Leases*30/100-c.Leases*32/100 ELSE c.Leases*CONVERT(int,m.Share*100)/100 END
  FROM dw.FactCampaign c CROSS JOIN(VALUES(CONVERT(date,'20260901'),0.30),(CONVERT(date,'20261001'),0.32),(CONVERT(date,'20261101'),NULL))m(MonthStart,Share);

  INSERT INTO dw.FactCampaignEvent(EventCode,PropertyKey,EventDate,EventTypeCode,Attendees,Leads)
  SELECT N'EVT-'+p.PropertyCode+N'-'+CONVERT(nvarchar(2),e.Seq),p.PropertyKey,DATEADD(DAY,CONVERT(int,p.PropertyKey%6),e.EventDate),e.TypeCode,
         CONVERT(int,p.TotalBedCapacity/e.PerAttendee),CONVERT(int,p.TotalBedCapacity/e.PerAttendee/4)
  FROM dw.DimProperty p CROSS JOIN(VALUES(1,CONVERT(date,'20260912'),N'CAMPUS_FAIR',6),(2,CONVERT(date,'20261017'),N'OPEN_HOUSE',12),(3,CONVERT(date,'20261114'),N'VIRTUAL_TOUR',20))e(Seq,EventDate,TypeCode,PerAttendee);

  /* COMPLETED TOURS (LEA-003): seven in ten booked tours happened, three days later. A booking on its own is never counted as a tour. */
  INSERT INTO dw.FactLeadEvent(ProspectKey,PropertyKey,EventDateKey,EventTypeCode,ResponseMinutes,CampaignCode)
  SELECT e.ProspectKey,e.PropertyKey,later.DateKey,N'TOUR_COMPLETED',NULL,e.CampaignCode
  FROM dw.FactLeadEvent e JOIN dw.DimDate d ON d.DateKey=e.EventDateKey
  JOIN dw.DimDate later ON later.DateValue=DATEADD(DAY,3,d.DateValue)
  WHERE e.EventTypeCode=N'TOUR_BOOKED' AND e.LeadEventKey%10<7 AND later.DateValue<='20261201';

  /* SURVEYS: twelve months, scores out of 100 and service ratings out of 5, held as sums. Riverbend slides from June. */
  ;WITH M AS(SELECT TOP(12) DATEADD(MONTH,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20251201')) MonthStart FROM sys.all_objects)
  INSERT INTO dw.FactResidentSurvey(PropertyKey,MonthStartDate,ResponseCount,ScoreSum,ServiceRatingCount,ServiceRatingSum)
  SELECT p.PropertyKey,M.MonthStart,n.Responses,n.Responses*s.Score,n.Responses/2,n.Responses/2*s.Rating10/10
  FROM dw.DimProperty p CROSS JOIN M
  CROSS APPLY(SELECT CONVERT(int,p.TotalBedCapacity/14) Responses)n
  CROSS APPLY(SELECT CASE WHEN p.PropertyCode=N'C-003' AND M.MonthStart>='20260601' THEN 70-DATEDIFF(MONTH,'20260601',M.MonthStart)*3 ELSE 72+CONVERT(int,(p.PropertyKey*7+MONTH(M.MonthStart))%11) END Score,
                     CASE WHEN p.PropertyCode=N'C-003' AND M.MonthStart>='20260601' THEN 30 ELSE 38+CONVERT(int,(p.PropertyKey+MONTH(M.MonthStart))%6) END Rating10)s;

  ;WITH M AS(SELECT TOP(12) DATEADD(MONTH,ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1,CONVERT(date,'20251201')) MonthStart FROM sys.all_objects)
  INSERT INTO dw.FactMoveOutReason(PropertyKey,MonthStartDate,ReasonCode,MoveOuts)
  SELECT p.PropertyKey,M.MonthStart,r.ReasonCode,
         CONVERT(int,r.Weight*p.TotalBedCapacity/1000+(p.PropertyKey+MONTH(M.MonthStart))%3)*CASE WHEN p.PropertyCode=N'C-003' AND r.ReasonCode=N'MAINTENANCE' THEN 4 WHEN MONTH(M.MonthStart) IN(5,8) THEN 3 ELSE 1 END
  FROM dw.DimProperty p CROSS JOIN M CROSS JOIN(VALUES(N'GRADUATED',9),(N'PRICE',5),(N'ROOMMATES',3),(N'MAINTENANCE',2),(N'LOCATION',2),(N'OTHER',1))r(ReasonCode,Weight);
  PRINT 'Campus Insights market and resident experience seed (expansion plan R5) done.';
 END
 ELSE PRINT 'Campus Insights market and resident experience seed (expansion plan R5) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 06-market-experience.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
