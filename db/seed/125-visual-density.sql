/*
Campus Insights - fuller demonstration data for the visual pages (db/seed/125-visual-density.sql), visual pages VP0D.
Run after db/01-schema.sql and seeds 01 to 124. Adds rows on the demonstration accounts and properties so calendars, timelines and boards have enough on them:
Campus Living, Family and Crew, Leasing and Connect, then Insights work and coordination. Fictional data; volumes are untuned starting values.
One atomic transaction. It skips itself when already loaded (marker: parcel code PK-VD0001).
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
 IF NOT EXISTS(SELECT 1 FROM app.ResidentPackage WHERE PickupCode=N'PK-VD0001')
 BEGIN
/* ---- Campus Living resident, roommate and staff ---- */
/* Adds history for the four residents who have moved in (Priya, Mateo, Chloe, Sam), their households, the Harborstone (E-001) community and the desk, assistant and manager accounts.
   Maya and Jordan stay quiet (Maya only gets two arrival bookings shared with her roommate). Offsets are days from the demonstration's today; fixed DATE columns count from the UTC date. */
DECLARE @liv_today DATE=CAST(SYSUTCDATETIME() AS DATE);
DECLARE @liv_monday DATE=DATEADD(DAY,-(DATEDIFF(DAY,'19000101',@liv_today)%7),@liv_today);
DECLARE @liv_now DATETIME2(3)=SYSUTCDATETIME();
DECLARE @liv_prop BIGINT=(SELECT PropertyKey FROM dw.DimProperty WHERE PropertyCode=N'E-001');
DECLARE @liv_desk BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.desk');
DECLARE @liv_asst BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.assistant');
DECLARE @liv_mgr BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.manager');

DECLARE @liv_n TABLE(n INT NOT NULL PRIMARY KEY);
INSERT INTO @liv_n(n) SELECT a.d+10*b.d+100*c.d+1
FROM (VALUES(0),(1),(2),(3),(4),(5),(6),(7),(8),(9))a(d) CROSS JOIN (VALUES(0),(1),(2),(3),(4),(5),(6),(7),(8),(9))b(d) CROSS JOIN (VALUES(0),(1),(2),(3))c(d);

/* Idx orders the residents; Span is how far back their history may go (they moved in before it); Slot keeps their amenity times apart. */
DECLARE @liv_res TABLE(Idx INT NOT NULL PRIMARY KEY,ProfileKey BIGINT NOT NULL,AccountKey BIGINT NOT NULL,PropertyKey BIGINT NOT NULL,Span INT NOT NULL,Requests INT NOT NULL,Parcels INT NOT NULL,Slot INT NOT NULL,Stage NVARCHAR(20) NOT NULL);
INSERT INTO @liv_res(Idx,ProfileKey,AccountKey,PropertyKey,Span,Requests,Parcels,Slot,Stage)
SELECT v.Idx,rp.ResidentProfileKey,a.ResidentAccountKey,a.PropertyKey,v.Span,v.Requests,v.Parcels,v.Slot,v.Stage
FROM (VALUES(1,N'demo.living.daily',19,9,5,600,N'DAILY'),(2,N'demo.living.community',115,14,16,720,N'COMMUNITY'),
            (3,N'demo.living.renewal',230,16,18,840,N'COMMUNITY'),(4,N'demo.living.moveout',300,18,18,960,N'COMMUNITY'))v(Idx,Subject,Span,Requests,Parcels,Slot,Stage)
JOIN app.AppUser u ON u.ExternalSubject=v.Subject JOIN app.ResidentProfile rp ON rp.AppUserKey=u.AppUserKey
JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey;

/* Charges: small utility and fee lines from August to 1 December 2026, all paid on or before the due date, so no balance changes. No rent rows. */
INSERT INTO app.ResidentCharge(ResidentAccountKey,PropertyKey,ChargeTypeCode,DueDate,Amount,PaidAmount,PaidDate)
SELECT r.AccountKey,r.PropertyKey,v.TypeCode,d.DueDate,v.Amount+r.Idx+MONTH(d.DueDate)%4,v.Amount+r.Idx+MONTH(d.DueDate)%4,DATEADD(DAY,-((r.Idx+v.Line)%3),d.DueDate)
FROM @liv_res r
CROSS JOIN (VALUES(1,N'UTILITY',CAST(28.00 AS DECIMAL(19,4))),(2,N'UTILITY',18.00),(3,N'FEE',12.00),(4,N'FEE',25.00))v(Line,TypeCode,Amount)
CROSS JOIN (VALUES(8),(9),(10),(11),(12))m(MonthNo)
CROSS APPLY(SELECT DATEFROMPARTS(2026,m.MonthNo,CASE WHEN m.MonthNo=12 THEN 1 ELSE (v.Line-1)*7+1 END) AS DueDate)d
WHERE m.MonthNo<12 OR v.Line<=2;
INSERT INTO app.ResidentCharge(ResidentAccountKey,PropertyKey,ChargeTypeCode,DueDate,Amount,PaidAmount,PaidDate)
SELECT r.AccountKey,r.PropertyKey,N'DAMAGE','20261018',35.00,35.00,'20261017' FROM @liv_res r WHERE r.Idx=4;

/* Maintenance requests at every stage, older ones finished. */
DECLARE @liv_req TABLE(ReqKey BIGINT NOT NULL,StatusCode NVARCHAR(12) NOT NULL,OffDay INT NOT NULL,Rating INT NULL);
INSERT INTO app.ResidentRequest(ResidentProfileKey,CategoryCode,DescriptionText,PermissionToEnter,HasPets,StatusCode,OffsetDays,Rating,FollowUpWanted,UpdatedAtUtc,UrgencyCode,LocationCode,ContactCode)
OUTPUT inserted.ResidentRequestKey,inserted.StatusCode,inserted.OffsetDays,inserted.Rating INTO @liv_req(ReqKey,StatusCode,OffDay,Rating)
SELECT r.ProfileKey,c.Code,c.Descr,CAST(n.n%2 AS BIT),CAST(0 AS BIT),s.StatusCode,o.OffDay,g.Rating,CAST(CASE WHEN g.Rating=2 THEN 1 ELSE 0 END AS BIT),
       DATEADD(DAY,CASE WHEN o.OffDay+3>0 THEN 0 ELSE o.OffDay+3 END,@liv_now),CASE WHEN n.n%7=0 THEN N'SOON' ELSE N'ROUTINE' END,c.Location,N'APP'
FROM @liv_res r JOIN @liv_n n ON n.n<=r.Requests
CROSS APPLY(SELECT -(1+((n.n-1)*(r.Span-1))/r.Requests) AS OffDay)o
JOIN (VALUES(0,N'PLUMBING',N'The shower pressure drops to a trickle in the mornings.',N'BATHROOM'),(1,N'ELECTRICAL',N'One of the desk outlets has stopped working.',N'BEDROOM'),
            (2,N'HEATING_COOLING',N'The thermostat shows a warmer number than the room feels.',N'LIVING'),(3,N'APPLIANCE',N'The fridge hums loudly and the freezer is icing up.',N'KITCHEN'),
            (4,N'INTERNET',N'The wireless drops out several times each evening.',N'BEDROOM'),(5,N'PEST',N'Small ants keep appearing along the kitchen window.',N'KITCHEN'),
            (6,N'LOCK_KEY',N'The bedroom door handle is loose and does not latch.',N'ENTRY'),(7,N'OTHER',N'The window blind cord is tangled and the blind will not lower.',N'BEDROOM'))c(Seq,Code,Descr,Location)
  ON c.Seq=(n.n+r.Idx*3)%8
CROSS APPLY(SELECT CASE WHEN o.OffDay<=-12 THEN N'DONE' WHEN o.OffDay<=-7 THEN CASE WHEN n.n%2=0 THEN N'IN_PROGRESS' ELSE N'DONE' END
                        ELSE CASE n.n%3 WHEN 0 THEN N'IN_PROGRESS' WHEN 1 THEN N'RECEIVED' ELSE N'SCHEDULED' END END AS StatusCode)s
CROSS APPLY(SELECT CAST(CASE WHEN s.StatusCode=N'DONE' AND (n.n+r.Idx)%3<>0 THEN CASE (n.n+r.Idx)%7 WHEN 0 THEN 2 WHEN 1 THEN 3 WHEN 2 THEN 4 WHEN 3 THEN 4 ELSE 5 END END AS TINYINT) AS Rating)g;

INSERT INTO app.ResidentRequestNote(ResidentRequestKey,AuthorCode,KindCode,NoteText,OffsetDays,CreatedAtUtc)
SELECT q.ReqKey,v.AuthorCode,v.KindCode,v.NoteText,d.OffDay,DATEADD(DAY,d.OffDay,@liv_now)
FROM @liv_req q
JOIN (VALUES(1,N'TEAM',N'REPLY',N'We have your report and have booked a visit.',1),
            (2,N'RESIDENT',N'CLARIFY',N'It happens mostly in the evenings, in case that helps.',1),
            (3,N'TEAM',N'REPLY',N'A technician has been and is working through the fix.',2),
            (4,N'TEAM',N'REPLY',N'The work is finished. Tell us if anything is still wrong.',4))v(Seq,AuthorCode,KindCode,NoteText,AddDaysNo)
  ON (v.Seq=1 AND q.StatusCode<>N'RECEIVED') OR (v.Seq=2 AND q.StatusCode<>N'RECEIVED' AND q.ReqKey%3=0)
  OR (v.Seq=3 AND q.StatusCode IN(N'IN_PROGRESS',N'DONE')) OR (v.Seq=4 AND q.StatusCode=N'DONE')
CROSS APPLY(SELECT CASE WHEN q.OffDay+v.AddDaysNo>0 THEN 0 ELSE q.OffDay+v.AddDaysNo END AS OffDay)d
ORDER BY q.ReqKey,v.Seq;

INSERT INTO app.ResidentRecoveryCase(ResidentRequestKey,ReasonText,StatusCode,ReplyText,OpenedDate,ClosedDate)
SELECT q.ReqKey,N'The same problem came back a few days after the visit.',N'CLOSED',N'A second visit was made and the part was replaced.',DATEADD(DAY,q.OffDay+5,@liv_today),DATEADD(DAY,q.OffDay+8,@liv_today)
FROM @liv_req q WHERE q.Rating=2 AND q.OffDay<=-10;

/* Parcels: most collected the next day, three still waiting. The first code (PK-VD0001) also marks this seed as loaded. */
INSERT INTO app.ResidentPackage(ResidentProfileKey,CarrierLabel,OffsetDays,PickedUpOffsetDays,PickupCode,ShelfCode)
SELECT r.ProfileKey,CASE n.n%3 WHEN 0 THEN N'Envelope' WHEN 1 THEN N'Parcel service' ELSE N'Large box' END,o.OffDay,
       CASE WHEN r.Idx>1 AND n.n=1 THEN NULL WHEN o.OffDay+1>0 THEN 0 ELSE o.OffDay+1 END,
       N'PK-VD'+RIGHT(N'000'+CAST(ROW_NUMBER() OVER(ORDER BY r.Idx,n.n) AS NVARCHAR(10)),4),
       CASE n.n%3 WHEN 0 THEN N'A-' WHEN 1 THEN N'B-' ELSE N'C-' END+RIGHT(N'0'+CAST(n.n AS NVARCHAR(10)),2)
FROM @liv_res r JOIN @liv_n n ON n.n<=r.Parcels
CROSS APPLY(SELECT -(1+((n.n-1)*(CASE WHEN r.Span>90 THEN 90 ELSE r.Span END-1))/r.Parcels) AS OffDay)o;

INSERT INTO app.ResidentPackageIssue(ResidentPackageKey,IssueCode,NoteText,StatusCode,ReplyText,ReportedDate)
SELECT p.ResidentPackageKey,CASE WHEN p.PickupCode=N'PK-VD0009' THEN N'DAMAGED' ELSE N'MISSING' END,N'Please check the shelf for this one.',N'RESOLVED',N'Checked and sorted at the desk.',DATEADD(DAY,p.OffsetDays,@liv_today)
FROM app.ResidentPackage p WHERE p.PickupCode IN(N'PK-VD0009',N'PK-VD0028',N'PK-VD0047');

/* Guest passes: past visits, plus one coming for Chloe and Sam (the limit is three active). */
DECLARE @liv_gp TABLE(PassKey BIGINT NOT NULL,OffDay INT NOT NULL,Cancelled BIT NOT NULL);
INSERT INTO app.GuestPass(ResidentProfileKey,GuestName,OffsetDays,Nights,PassCode,CancelledAtUtc,CreatedAtUtc)
OUTPUT inserted.GuestPassKey,inserted.OffsetDays,CASE WHEN inserted.CancelledAtUtc IS NULL THEN 0 ELSE 1 END INTO @liv_gp(PassKey,OffDay,Cancelled)
SELECT r.ProfileKey,g.GuestName,o.OffDay,CAST(1+n.n%2 AS TINYINT),N'GP-VD'+CAST(r.Idx AS NVARCHAR(2))+RIGHT(N'000'+CAST(n.n AS NVARCHAR(10)),3),
       CASE WHEN n.n%6=0 THEN DATEADD(DAY,o.OffDay-1,@liv_now) END,DATEADD(DAY,o.OffDay-2,@liv_now)
FROM @liv_res r JOIN @liv_n n ON n.n<=CASE r.Idx WHEN 1 THEN 2 WHEN 2 THEN 9 ELSE 12 END
CROSS APPLY(SELECT -(3+(n.n-1)*CASE r.Idx WHEN 1 THEN 9 ELSE 7 END) AS OffDay)o
JOIN (VALUES(0,N'Robin'),(1,N'Jamie'),(2,N'Alex'),(3,N'Morgan'),(4,N'Casey'),(5,N'Riley'))g(Seq,GuestName) ON g.Seq=(n.n+r.Idx)%6;
INSERT INTO app.GuestPass(ResidentProfileKey,GuestName,OffsetDays,Nights,PassCode)
SELECT r.ProfileKey,v.GuestName,v.OffDay,v.Nights,v.PassCode FROM (VALUES(3,N'Jamie',4,CAST(1 AS TINYINT),N'GP-VD3F01'),(4,N'Morgan',8,CAST(2 AS TINYINT),N'GP-VD4F01'))v(Idx,GuestName,OffDay,Nights,PassCode)
JOIN @liv_res r ON r.Idx=v.Idx;
INSERT INTO app.DeskGuestArrival(GuestPassKey,ByUserKey,ArrivedAtUtc)
SELECT g.PassKey,@liv_desk,DATEADD(DAY,g.OffDay,@liv_now) FROM @liv_gp g WHERE g.Cancelled=0;

/* Amenity bookings: history every third day; upcoming ones stay within three per resident and seven days ahead. */
INSERT INTO app.AmenityBooking(ResidentProfileKey,AmenityKey,OffsetDays,StartMinute,CheckedIn,CancelledAtUtc,CreatedAtUtc)
SELECT r.ProfileKey,a.AmenityKey,o.OffDay,r.Slot,CAST(CASE WHEN n.n%7=0 OR n.n%11=0 THEN 0 ELSE 1 END AS BIT),CASE WHEN n.n%11=0 THEN DATEADD(DAY,o.OffDay-1,@liv_now) END,DATEADD(DAY,o.OffDay-2,@liv_now)
FROM @liv_res r JOIN @liv_n n ON n.n<=30
CROSS APPLY(SELECT -(2+(n.n-1)*3) AS OffDay)o
JOIN (VALUES(0,N'study-room'),(1,N'gym'),(2,N'laundry-lounge'),(3,N'game-room'))c(Seq,Code) ON c.Seq=(n.n+r.Idx)%4
JOIN app.Amenity a ON a.PropertyKey=r.PropertyKey AND a.AmenityCode=c.Code
WHERE -o.OffDay<=CASE WHEN r.Span>90 THEN 90 ELSE r.Span END;
INSERT INTO app.AmenityBooking(ResidentProfileKey,AmenityKey,OffsetDays,StartMinute)
SELECT r.ProfileKey,a.AmenityKey,v.OffDay,v.StartMinute
FROM (VALUES(1,N'laundry-lounge',3,600),(2,N'gym',4,720),(3,N'game-room',5,840),(4,N'study-room',3,960),(4,N'gym',5,960))v(Idx,Code,OffDay,StartMinute)
JOIN @liv_res r ON r.Idx=v.Idx JOIN app.Amenity a ON a.PropertyKey=r.PropertyKey AND a.AmenityCode=v.Code;

/* Community events from nine weeks back to thirteen weeks ahead, three a week (none added today). */
DECLARE @liv_ev TABLE(EventKey BIGINT NOT NULL,OffDay INT NOT NULL);
INSERT INTO app.CommunityEvent(PropertyKey,KindCode,Title,DetailText,PlaceText,OffsetDays,StartMinute,DurationMinutes,Capacity,SeedGoing)
OUTPUT inserted.CommunityEventKey,inserted.OffsetDays INTO @liv_ev(EventKey,OffDay)
SELECT @liv_prop,e.Kind,e.Title,e.Detail,e.Place,o.OffDay,e.StartMin,e.Dur,CASE WHEN n.n%3=0 THEN NULL ELSE 30 END,5+(n.n*7)%18
FROM @liv_n n
CROSS APPLY(SELECT -62+((n.n-1)/3)*7+((n.n-1)%3)*2+(n.n/5)%2 AS OffDay)o
JOIN (VALUES(0,N'SOCIAL',N'Coffee on the landing',N'A warm drink and a chat with neighbours.',N'Lobby',540,60),
            (1,N'STUDY',N'Quiet study hour',N'Silent tables with tea and snacks.',N'Library lounge',1140,120),
            (2,N'WELLNESS',N'Stretch and breathe',N'A short gentle session. Mats are provided.',N'Roof terrace',450,45),
            (3,N'CULTURE',N'Short film evening',N'A few short films chosen by residents.',N'Lounge',1200,90),
            (4,N'FOOD',N'Soup supper',N'A shared bowl and bread. Ingredients are listed on the table.',N'Common kitchen',1110,90),
            (5,N'SOCIAL',N'Game night',N'Card and board games for every level.',N'Games room',1170,120),
            (6,N'WELLNESS',N'Walking group',N'An easy loop around the neighbourhood.',N'Meet at the lobby',600,60),
            (7,N'CULTURE',N'Craft table',N'Make something small to take home.',N'Community room',900,90),
            (8,N'STUDY',N'Writing drop-in',N'Bring a draft and work alongside others.',N'Study lounge',960,120),
            (9,N'FOOD',N'Pancake morning',N'Pancakes with a choice of toppings.',N'Common kitchen',600,60),
            (10,N'SOCIAL',N'Plant swap',N'Bring a cutting or take one home.',N'Courtyard',780,90))e(Seq,Kind,Title,Detail,Place,StartMin,Dur) ON e.Seq=n.n%11
WHERE n.n<=66 AND o.OffDay<>0;

/* Replies: every fourth past event while the resident lived there, and three coming ones each (the limit is six). Past replies were checked in. */
INSERT INTO app.CommunityRsvp(CommunityEventKey,ResidentProfileKey,CreatedAtUtc)
SELECT e.EventKey,r.ProfileKey,DATEADD(DAY,CASE WHEN e.OffDay<0 THEN e.OffDay-3 ELSE -2 END,@liv_now)
FROM @liv_res r JOIN (SELECT EventKey,OffDay,ROW_NUMBER() OVER(ORDER BY OffDay,EventKey) AS Seq FROM @liv_ev) e
  ON (e.OffDay<0 AND -e.OffDay<=r.Span AND (e.Seq+r.Idx)%4=0) OR (e.OffDay IN(SELECT TOP(3) x.OffDay FROM @liv_ev x WHERE x.OffDay>r.Idx*2 ORDER BY x.OffDay));
INSERT INTO app.EventAttendance(CommunityEventKey,ResidentProfileKey,CheckedInAtUtc)
SELECT g.CommunityEventKey,g.ResidentProfileKey,DATEADD(DAY,e.OffDay,@liv_now)
FROM app.CommunityRsvp g JOIN @liv_ev e ON e.EventKey=g.CommunityEventKey WHERE e.OffDay<0;
INSERT INTO app.StaffEventStep(CommunityEventKey,StepCode,ByUserKey,DoneAtUtc,ExceptionText)
SELECT e.EventKey,s.StepCode,@liv_asst,DATEADD(DAY,e.OffDay,@liv_now),CASE WHEN s.StepCode=N'EQUIPMENT' AND e.EventKey%4=0 THEN N'One lamp did not work, a spare was used.' END
FROM @liv_ev e CROSS JOIN (VALUES(N'ROOM'),(N'EQUIPMENT'),(N'ACCESS'),(N'OWNER'),(N'CLEANUP'))s(StepCode) WHERE e.OffDay BETWEEN -21 AND -1;
INSERT INTO app.ResidentEventInterest(ResidentProfileKey,KindCode)
SELECT r.ProfileKey,v.Kind FROM (VALUES(1,N'SOCIAL'),(1,N'FOOD'),(2,N'STUDY'),(2,N'WELLNESS'),(3,N'CULTURE'))v(Idx,Kind) JOIN @liv_res r ON r.Idx=v.Idx;
INSERT INTO app.ClubMember(ClubKey,ResidentProfileKey,JoinedAtUtc)
SELECT k.ClubKey,r.ProfileKey,DATEADD(DAY,-10,@liv_now)
FROM (VALUES(1,N'COOK'),(2,N'RUN'),(2,N'FILM'),(3,N'CHESS'),(3,N'GARDEN'))v(Idx,Code) JOIN @liv_res r ON r.Idx=v.Idx JOIN app.Club k ON k.PropertyKey=r.PropertyKey AND k.ClubCode=v.Code;

/* Announcements and board posts, history only. */
INSERT INTO app.PropertyAnnouncement(PropertyKey,CategoryCode,Title,BodyText,OffsetDays,Pinned)
SELECT @liv_prop,a.Cat,a.Title,a.Body,-(2+(n.n-1)*3),0
FROM @liv_n n JOIN (VALUES(0,N'MAINTENANCE',N'Lift check this week',N'One lift will be checked in the morning. Use the other one meanwhile.'),
                          (1,N'NOTICE',N'Mail room tidy-up',N'Please collect any waiting items so the shelves can be cleaned.'),
                          (2,N'SAFETY',N'Keep fire doors closed',N'Please do not prop open the stairwell doors.'),
                          (3,N'EVENT',N'New events on the calendar',N'Have a look under Events for what is coming up.'),
                          (4,N'COMMUNITY',N'Shared kitchen reminder',N'Label your food and clear the counters after cooking.'),
                          (5,N'MAINTENANCE',N'Window cleaning',N'Cleaners will work on the outside windows during the day.'),
                          (6,N'NOTICE',N'Recycling bins moved',N'The recycling bins are now beside the bike store.'),
                          (7,N'SAFETY',N'Lock your bike',N'Use both a frame lock and the rack in the bike room.'),
                          (8,N'COMMUNITY',N'Thank you, helpers',N'Thanks to everyone who helped set up the last gathering.'))a(Seq,Cat,Title,Body) ON a.Seq=n.n%9
WHERE n.n<=29;
INSERT INTO app.BoardPost(PropertyKey,AuthorProfileKey,CategoryCode,Title,BodyText,StateCode,OffsetDays,ResolvedAtUtc)
SELECT @liv_prop,NULL,b.Cat,b.Title,b.Body,CASE WHEN n.n>12 THEN N'RESOLVED' ELSE N'PUBLISHED' END,-(3+(n.n-1)*2),CASE WHEN n.n>12 THEN DATEADD(DAY,-(1+(n.n-1)*2),@liv_now) END
FROM @liv_n n JOIN (VALUES(0,N'ASK',N'Does anyone have a tool kit?',N'I need a small screwdriver for an hour.'),(1,N'FOUND',N'Set of earbuds found',N'Left on a table in the study lounge. Ask at the desk.'),
                          (2,N'LOST',N'Lost: striped umbrella',N'I may have left it by the front door.'),(3,N'SWAP',N'Swap a novel for a novel',N'Finished mine and would like something new.'),
                          (4,N'FREE',N'Free: spare hangers',N'A bundle of hangers in the laundry room.'),(5,N'ASK',N'Study partner for statistics',N'Looking for one or two people to revise with.'),
                          (6,N'FOUND',N'Reading glasses found',N'Picked up near the mail shelves.'))b(Seq,Cat,Title,Body) ON b.Seq=n.n%7
WHERE n.n<=26;
INSERT INTO app.BoardPost(PropertyKey,AuthorProfileKey,CategoryCode,Title,BodyText,StateCode,OffsetDays,ResolvedAtUtc)
SELECT r.PropertyKey,r.ProfileKey,v.Cat,v.Title,v.Body,v.StateCode,v.OffDay,CASE WHEN v.StateCode=N'RESOLVED' THEN DATEADD(DAY,v.OffDay+2,@liv_now) END
FROM (VALUES(1,N'ASK',N'Best place to print?',N'Where do people print a few pages nearby?',N'PUBLISHED',-4),
            (2,N'SWAP',N'Swap a kettle for a toaster',N'My kettle is nearly new.',N'PUBLISHED',-6),
            (2,N'LOST',N'Lost: blue notebook',N'It has stickers on the cover.',N'RESOLVED',-40),
            (3,N'FREE',N'Free: desk organiser',N'Outside my door until Friday.',N'RESOLVED',-25),
            (3,N'ASK',N'Anyone for a morning run?',N'Planning an easy run at the weekend.',N'RESOLVED',-70),
            (4,N'SWAP',N'Moving out: swap or take a lamp',N'A floor lamp in good shape.',N'PUBLISHED',-3))v(Idx,Cat,Title,Body,StateCode,OffDay)
JOIN @liv_res r ON r.Idx=v.Idx;

/* Households: shared bills (the last 60 days) and chores (twelve weeks and this one) for Mateo's and Chloe's homes. */
DECLARE @liv_hm TABLE(HouseholdKey BIGINT NOT NULL,MemberKey BIGINT NOT NULL,Seq INT NOT NULL,Members INT NOT NULL);
INSERT INTO @liv_hm(HouseholdKey,MemberKey,Seq,Members)
SELECT m.ResidentHouseholdKey,m.HouseholdMemberKey,ROW_NUMBER() OVER(PARTITION BY m.ResidentHouseholdKey ORDER BY m.HouseholdMemberKey),COUNT(*) OVER(PARTITION BY m.ResidentHouseholdKey)
FROM app.HouseholdMember m JOIN app.ResidentHousehold h ON h.ResidentHouseholdKey=m.ResidentHouseholdKey WHERE h.HouseholdLabel IN(N'Mateo''s home',N'Chloe''s home');
INSERT INTO app.HouseholdBill(ResidentHouseholdKey,KindCode,Amount,PaidByMemberKey,OffsetDays)
SELECT m.HouseholdKey,k.Kind,k.Amount+n.n,m.MemberKey,-(2+(n.n-1)*4)
FROM @liv_n n JOIN @liv_hm m ON m.Seq=1+(n.n%m.Members)
JOIN (VALUES(0,N'INTERNET',CAST(55.00 AS DECIMAL(9,2))),(1,N'GROCERIES',31.50),(2,N'ELECTRIC',68.00),(3,N'CLEANING',14.00),(4,N'WATER',22.00),(5,N'OTHER',9.50))k(Seq,Kind,Amount) ON k.Seq=n.n%6
WHERE n.n<=15;
INSERT INTO app.HouseholdChoreDone(ResidentHouseholdKey,ChoreCode,WeekStart,HouseholdMemberKey,DoneAtUtc)
SELECT m.HouseholdKey,c.Code,DATEADD(DAY,-7*w.WeeksBack,@liv_monday),m.MemberKey,DATEADD(DAY,-7*w.WeeksBack,@liv_now)
FROM (SELECT n-1 AS WeeksBack FROM @liv_n WHERE n<=13)w
CROSS JOIN (VALUES(1,N'KITCHEN'),(2,N'BATHROOM'),(3,N'RUBBISH'),(4,N'FLOORS'))c(Seq,Code)
JOIN @liv_hm m ON m.Seq=1+((c.Seq+w.WeeksBack)%m.Members)
WHERE (w.WeeksBack=0 AND c.Seq<=2) OR (w.WeeksBack>0 AND (w.WeeksBack+c.Seq)%9<>0);

/* Maya's home, as the roommate sees it: shared tasks with notes, and two more arrival-week bookings Maya shares. */
DECLARE @liv_home BIGINT=(SELECT ResidentHouseholdKey FROM app.ResidentHousehold WHERE HouseholdLabel=N'Maya''s home');
DECLARE @liv_maya BIGINT=(SELECT HouseholdMemberKey FROM app.HouseholdMember WHERE ResidentHouseholdKey=@liv_home AND FirstName=N'Maya');
DECLARE @liv_ines BIGINT=(SELECT HouseholdMemberKey FROM app.HouseholdMember WHERE ResidentHouseholdKey=@liv_home AND FirstName=N'Ines');
DECLARE @liv_mayaprofile BIGINT=(SELECT ResidentProfileKey FROM app.HouseholdMember WHERE HouseholdMemberKey=@liv_maya);
DECLARE @liv_task TABLE(TaskKey BIGINT NOT NULL);
INSERT INTO app.HouseholdTask(ResidentHouseholdKey,CreatorMemberKey,AssigneeMemberKey,TitleText,IsPrivate,OffsetDays,DoneAtUtc)
OUTPUT inserted.HouseholdTaskKey INTO @liv_task(TaskKey)
SELECT @liv_home,CASE WHEN v.Who=1 THEN @liv_maya ELSE @liv_ines END,CASE v.Assignee WHEN 1 THEN @liv_maya WHEN 2 THEN @liv_ines END,v.Title,0,v.OffDay,CASE WHEN v.Done=1 THEN DATEADD(DAY,v.OffDay,@liv_now) END
FROM (VALUES(1,1,N'Share the move-in dates',-26,1),(2,2,N'Measure the living room',-22,1),(1,2,N'Pick a shared calendar colour',-18,1),(2,1,N'List what each of us is bringing',-14,1),
            (2,2,N'Ask the desk about the trolley',-9,1),(1,1,N'Choose a shower curtain',-6,1),(2,0,N'Draft a simple cleaning rota',-3,1),
            (1,2,N'Bring an extension lead',4,0),(2,1,N'Check which pans we need',8,0),(1,1,N'Label the boxes by room',11,0),(2,0,N'Plan a first shared dinner',15,0),(1,0,N'Sort out the internet sign-up',18,0))v(Who,Assignee,Title,OffDay,Done);
INSERT INTO app.HouseholdTaskNote(HouseholdTaskKey,HouseholdMemberKey,NoteText,CreatedAtUtc)
SELECT t.TaskKey,CASE WHEN v.Seq=1 THEN @liv_maya ELSE @liv_ines END,v.NoteText,DATEADD(HOUR,-(48-v.Seq*3),@liv_now)
FROM @liv_task t CROSS JOIN (VALUES(1,N'I can take this one if it helps.'),(2,N'Thanks, that works for me.'))v(Seq,NoteText) WHERE t.TaskKey%2=0;
DECLARE @liv_book TABLE(BookingKey BIGINT NOT NULL,OffDay INT NOT NULL);
INSERT INTO app.AmenityBooking(ResidentProfileKey,AmenityKey,OffsetDays,StartMinute)
OUTPUT inserted.AmenityBookingKey,inserted.OffsetDays INTO @liv_book(BookingKey,OffDay)
SELECT @liv_mayaprofile,a.AmenityKey,v.OffDay,900
FROM (VALUES(N'gym',2),(N'laundry-lounge',4))v(Code,OffDay) JOIN app.ResidentHousehold h ON h.ResidentHouseholdKey=@liv_home JOIN app.Amenity a ON a.PropertyKey=h.PropertyKey AND a.AmenityCode=v.Code;
INSERT INTO app.HouseholdShare(ResidentHouseholdKey,ByMemberKey,KindCode,AmenityBookingKey,ParticipantMemberKey,ReplyCode)
SELECT @liv_home,@liv_maya,N'BOOKING',b.BookingKey,@liv_ines,CASE WHEN b.OffDay=2 THEN N'COMING' END FROM @liv_book b;

/* Past notices and status updates, all closed, so open, acknowledgement and dispute counts do not move. */
DECLARE @liv_tp TABLE(TpKey BIGINT NOT NULL,OffDay INT NOT NULL,StatusCode NVARCHAR(16) NOT NULL);
INSERT INTO app.ResidentTouchpoint(ResidentProfileKey,TemplateCode,KindCode,CategoryCode,StageCode,TitleText,BodyText,StatusCode,IssuedOffsetDays,IssuerText)
OUTPUT inserted.ResidentTouchpointKey,inserted.IssuedOffsetDays,inserted.StatusCode INTO @liv_tp(TpKey,OffDay,StatusCode)
SELECT r.ProfileKey,t.Template,t.Kind,t.Category,r.Stage,t.Title,t.Body,N'CLOSED',-(3+((n.n-1)*(CASE WHEN r.Span>180 THEN 180 ELSE r.Span END-3))/c.Cnt),N'Property office'
FROM @liv_res r CROSS APPLY(SELECT CASE r.Idx WHEN 1 THEN 6 WHEN 2 THEN 14 ELSE 18 END AS Cnt)c
JOIN @liv_n n ON n.n<=c.Cnt
JOIN (VALUES(0,N'NOTICE_FILTER_CHANGE',N'NOTICE',N'SERVICE',N'Air filter change',N'Filters in your unit were due for a change.'),
            (1,N'NOTICE_PEST_VISIT',N'NOTICE',N'SERVICE',N'Pest control visit',N'A routine pest control visit was made to the building.'),
            (2,N'NOTICE_EVENT',N'NOTICE',N'COMMUNITY',N'Building event',N'There was a get-together in the common room.'),
            (3,N'NOTICE_RENT_REMINDER',N'NOTICE',N'ACTION',N'Rent reminder',N'A reminder of the monthly due date.'),
            (4,N'NOTICE_OUTAGE',N'NOTICE',N'URGENT',N'Planned service interruption',N'A short planned interruption to the water supply.'),
            (5,N'STATUS_REPAIR',N'STATUS_UPDATE',N'SERVICE',N'Repair update',N'Your repair visit was completed.'),
            (6,N'STATUS_PACKAGE',N'STATUS_UPDATE',N'SERVICE',N'Package update',N'A parcel arrived at the front desk.'))t(Seq,Template,Kind,Category,Title,Body) ON t.Seq=(n.n+r.Idx)%7;

/* Pulse rounds: five fortnightly questions from the community manager, each answered or skipped. */
DECLARE @liv_pulse TABLE(Seq INT NOT NULL,Code NVARCHAR(40) NOT NULL,Question NVARCHAR(120) NOT NULL,OffDay INT NOT NULL);
INSERT INTO @liv_pulse(Seq,Code,Question,OffDay)
VALUES(1,N'MGRP_VD0001',N'How are the study spaces working for you?',-70),(2,N'MGRP_VD0002',N'How clean did the shared kitchen feel this week?',-56),
      (3,N'MGRP_VD0003',N'How easy was it to sleep during exam weeks?',-42),(4,N'MGRP_VD0004',N'How was collecting parcels lately?',-28),(5,N'MGRP_VD0005',N'How welcome did you feel at recent events?',-14);
INSERT INTO app.ManagerPulse(PropertyKey,TemplateCode,QuestionText,ByUserKey,CreatedAtUtc)
SELECT @liv_prop,p.Code,p.Question,@liv_mgr,DATEADD(DAY,p.OffDay,@liv_now) FROM @liv_pulse p ORDER BY p.Seq;
INSERT INTO app.ResidentTouchpoint(ResidentProfileKey,TemplateCode,KindCode,CategoryCode,StageCode,TitleText,BodyText,StatusCode,IssuedOffsetDays,ResponseRating,IssuerText)
OUTPUT inserted.ResidentTouchpointKey,inserted.IssuedOffsetDays,inserted.StatusCode INTO @liv_tp(TpKey,OffDay,StatusCode)
SELECT rp.ResidentProfileKey,p.Code,N'PULSE',N'COMMUNITY',N'DAILY',N'A quick question from your community',p.Question,s.StatusCode,p.OffDay,
       CAST(CASE WHEN s.StatusCode=N'ANSWERED' THEN 3+(p.Seq+rp.ResidentProfileKey)%3 END AS TINYINT),N'Community team'
FROM @liv_pulse p CROSS JOIN app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey
CROSS APPLY(SELECT CASE WHEN p.Seq IN(2,4) AND u.ExternalSubject=N'demo.living.movein' THEN N'SKIPPED' ELSE N'ANSWERED' END AS StatusCode)s
WHERE u.ExternalSubject IN(N'demo.living.movein',N'demo.living.daily',N'demo.living.community',N'demo.living.renewal',N'demo.living.moveout');
INSERT INTO app.ResidentTouchpointEvent(ResidentTouchpointKey,EventCode,ChannelCode,ActorKindCode,OccurredAtUtc)
SELECT t.TpKey,v.EventCode,N'IN_APP',v.Actor,DATEADD(MINUTE,v.Minutes+t.OffDay*1440,@liv_now)
FROM @liv_tp t CROSS APPLY(VALUES(N'CREATED',N'SYSTEM',0),(N'DELIVERED',N'SYSTEM',1),(CASE t.StatusCode WHEN N'CLOSED' THEN N'DISMISSED' ELSE t.StatusCode END,N'RESIDENT',180))v(EventCode,Actor,Minutes);

/* Shifts from four weeks back to eight weeks ahead (days that already have a seeded shift for that person are left out). Past shifts are acknowledged. */
INSERT INTO app.StaffShift(PropertyKey,AppUserKey,StaffName,OffsetDays,StartMinute,EndMinute,RoleText,AcknowledgedAtUtc)
SELECT @liv_prop,CASE WHEN s.StaffName=N'Devon' THEN @liv_asst END,s.StaffName,o.OffDay,s.StartMinute,s.EndMinute,s.RoleText,CASE WHEN o.OffDay<0 THEN DATEADD(DAY,o.OffDay-2,@liv_now) END
FROM @liv_n n CROSS APPLY(SELECT n.n-29 AS OffDay)o
JOIN (VALUES(N'Devon',0,960,1320,N'Evening community shift'),(N'Devon',2,1020,1260,N'Event support'),(N'Devon',4,600,900,N'Common-area rounds'),
            (N'Priya',0,480,960,N'Day community shift'),(N'Priya',1,480,960,N'Day community shift'),(N'Priya',3,480,960,N'Day community shift'),(N'Priya',5,600,960,N'Weekend cover'),
            (N'Marcus',1,960,1320,N'Evening community shift'),(N'Marcus',3,960,1320,N'Evening community shift'),(N'Marcus',4,960,1320,N'Evening community shift'),(N'Marcus',6,720,1200,N'Weekend cover'))
  s(StaffName,WeekDayNo,StartMinute,EndMinute,RoleText) ON s.WeekDayNo=(n.n-1)%7
WHERE n.n<=85 AND o.OffDay NOT IN(0,1,2,5);
INSERT INTO app.StaffShiftRequest(StaffShiftKey,KindCode,NoteText,CreatedAtUtc,DecisionCode,DecidedByUserKey,DecidedAtUtc)
SELECT x.StaffShiftKey,N'SWAP',N'I have a class that runs late.',DATEADD(DAY,x.OffsetDays-6,@liv_now),N'APPROVED',@liv_mgr,DATEADD(DAY,x.OffsetDays-5,@liv_now)
FROM (SELECT TOP(3) s.StaffShiftKey,s.OffsetDays FROM app.StaffShift s WHERE s.AppUserKey=@liv_asst AND s.OffsetDays<-3
      AND NOT EXISTS(SELECT 1 FROM app.StaffShiftRequest q WHERE q.StaffShiftKey=s.StaffShiftKey) ORDER BY s.OffsetDays) x;

/* Duties every other day, four weeks back and four ahead. */
DECLARE @liv_duty TABLE(DutyKey BIGINT NOT NULL,OffDay INT NOT NULL,StateCode NVARCHAR(10) NOT NULL);
INSERT INTO app.StaffDuty(PropertyKey,AssigneeUserKey,Title,PurposeText,PlaceText,OffsetDays,DueMinute,SafetyText,EscalationText,EvidenceRequired,StateCode,EvidenceRef,EscalationNote,ClosedAtUtc)
OUTPUT inserted.StaffDutyKey,inserted.OffsetDays,inserted.StateCode INTO @liv_duty(DutyKey,OffDay,StateCode)
SELECT @liv_prop,@liv_asst,d.Title,d.Purpose,d.Place,o.OffDay,d.DueMinute,N'Work with a colleague if anything is heavy or high.',N'Tell the community manager.',d.Evidence,s.StateCode,
       CASE WHEN s.StateCode=N'DONE' AND d.Evidence=1 THEN N'VD-'+CAST(1000+n.n AS NVARCHAR(8)) END,CASE WHEN s.StateCode=N'ESCALATED' THEN N'Needs a maintenance visit before it can be finished.' END,
       CASE WHEN s.StateCode<>N'OPEN' THEN DATEADD(DAY,o.OffDay,@liv_now) END
FROM @liv_n n CROSS APPLY(SELECT CASE WHEN n.n<=14 THEN -29+n.n*2 ELSE (n.n-14)*2 END AS OffDay)o
JOIN (VALUES(0,N'Lounge tidy check',N'Keep the study lounge ready for use.',N'Study lounge',1080,0),
            (1,N'Laundry room walk-through',N'Look for leaks and left-behind items.',N'Laundry room',960,1),
            (2,N'Notice board refresh',N'Take down old posters and add current ones.',N'Lobby',900,0),
            (3,N'Courtyard lights check',N'Make sure the paths are lit after dark.',N'Courtyard',1200,1),
            (4,N'Event supplies count',N'Check what is left for the coming events.',N'Community room',720,0))d(Seq,Title,Purpose,Place,DueMinute,Evidence) ON d.Seq=n.n%5
CROSS APPLY(SELECT CASE WHEN o.OffDay>0 THEN N'OPEN' WHEN n.n%9=4 THEN N'ESCALATED' ELSE N'DONE' END AS StateCode)s
WHERE n.n<=28;
INSERT INTO app.StaffDutyStep(StaffDutyKey,StepNo,StepText,DoneAtUtc)
SELECT d.DutyKey,v.StepNo,v.StepText,CASE WHEN d.StateCode=N'DONE' THEN DATEADD(DAY,d.OffDay,@liv_now) END
FROM @liv_duty d CROSS JOIN (VALUES(1,N'Walk the area'),(2,N'Note anything that needs attention'),(3,N'Leave it tidy'))v(StepNo,StepText);
INSERT INTO app.YouSaidUpdate(PropertyKey,YouSaidText,WeDidText,ActionKind,ActionPublicId,StateCode,ByUserKey,CreatedAtUtc)
SELECT @liv_prop,v.YouSaid,v.WeDid,N'DUTY',d.PublicId,N'PUBLISHED',@liv_mgr,DATEADD(DAY,x.OffDay+1,@liv_now)
FROM (SELECT DutyKey,OffDay,ROW_NUMBER() OVER(ORDER BY OffDay) AS Seq FROM @liv_duty WHERE StateCode=N'DONE') x
JOIN (VALUES(1,N'The lounge is often untidy by evening.',N'We added an evening tidy check.'),(4,N'The notice board is out of date.',N'We refresh it on a regular round.'),
            (7,N'The courtyard path is dim.',N'We check the path lights on a schedule.'))v(Seq,YouSaid,WeDid) ON v.Seq=x.Seq
JOIN app.StaffDuty d ON d.StaffDutyKey=x.DutyKey;

/* Desk: a handoff a day (acknowledged by the other person), callbacks and questions. */
INSERT INTO app.DeskHandoff(PropertyKey,PriorityCode,BodyText,FromUserKey,CreatedAtUtc,AcknowledgedByUserKey,AcknowledgedAtUtc)
SELECT @liv_prop,CASE WHEN n.n%8=0 THEN N'HIGH' ELSE N'NORMAL' END,h.Body,CASE WHEN n.n%2=0 THEN @liv_desk ELSE @liv_asst END,DATEADD(HOUR,-24*n.n-4,@liv_now),
       CASE WHEN n.n%2=0 THEN @liv_asst ELSE @liv_desk END,DATEADD(HOUR,-24*n.n-2,@liv_now)
FROM @liv_n n JOIN (VALUES(0,N'The parcel shelves were full, the large boxes are in the back room.'),(1,N'A resident will collect a spare trolley in the morning.'),
                          (2,N'The lounge heater was noisy, maintenance has been told.'),(3,N'Event chairs are stacked by the community room door.'),
                          (4,N'The front door closer is slow. Please check it on rounds.'),(5,N'Printed posters for the week are in the desk tray.'))h(Seq,Body) ON h.Seq=n.n%6
WHERE n.n<=28;
INSERT INTO app.DeskCallback(PropertyKey,ResidentProfileKey,TopicCode,MethodCode,UrgencyCode,WindowCode,StateCode,OwnerUserKey,CreatedAtUtc,FirstAttemptedAtUtc)
SELECT @liv_prop,r.ProfileKey,CASE n.n%4 WHEN 0 THEN N'MAINTENANCE' WHEN 1 THEN N'PACKAGES' WHEN 2 THEN N'AMENITIES' ELSE N'LEASING' END,
       CASE n.n%3 WHEN 0 THEN N'PHONE' WHEN 1 THEN N'APP' ELSE N'EMAIL' END,CASE WHEN n.n%9=0 THEN N'URGENT' ELSE N'ROUTINE' END,
       CASE n.n%4 WHEN 0 THEN N'ANY' WHEN 1 THEN N'MORNING' WHEN 2 THEN N'AFTERNOON' ELSE N'EVENING' END,N'COMPLETED',@liv_desk,DATEADD(HOUR,-24*n.n-6,@liv_now),DATEADD(HOUR,-24*n.n-4,@liv_now)
FROM @liv_n n JOIN @liv_res r ON r.Idx=1+n.n%4 WHERE n.n<=30 AND n.n<=r.Span;
INSERT INTO app.DeskQuestion(PropertyKey,CategoryCode,SummaryText,ByUserKey,CreatedAtUtc,ClosedAtUtc)
SELECT @liv_prop,q.Cat,q.Summary,@liv_desk,DATEADD(HOUR,-20*n.n-3,@liv_now),DATEADD(HOUR,-20*n.n-2,@liv_now)
FROM @liv_n n JOIN (VALUES(0,N'PACKAGES',N'Asked whether a friend can collect a parcel.'),(1,N'MAINTENANCE',N'Asked how to follow up on a repair.'),(2,N'AMENITIES',N'Asked about booking the game room.'),
                          (3,N'LEASING',N'Asked when renewal offers arrive.'),(4,N'UNIVERSITY',N'Asked about the library opening hours.'),(5,N'BILLING',NULL),(6,N'SAFETY',NULL))q(Seq,Cat,Summary) ON q.Seq=n.n%7
WHERE n.n<=34;

/* Assistant: common-area inspections over four weeks and earlier announcements. */
INSERT INTO app.CommonAreaInspection(PropertyKey,ByUserKey,AreaCode,ListVersion,PassedCodes,FailedCodes,NoteText,FiledRef,CreatedAtUtc)
SELECT @liv_prop,@liv_asst,a.Area,1,CASE WHEN n.n%5=0 THEN a.PassedShort ELSE a.AllCodes END,CASE WHEN n.n%5=0 THEN a.Failed ELSE N'' END,
       CASE WHEN n.n%5=0 THEN N'One item needs attention.' END,CASE WHEN n.n%5=0 THEN N'VD-'+CAST(2000+n.n AS NVARCHAR(8)) END,DATEADD(HOUR,-36*n.n,@liv_now)
FROM @liv_n n JOIN (VALUES(0,N'LOBBY',N'DOOR,LIGHTS,FLOOR,BOARD',N'DOOR,LIGHTS,FLOOR',N'BOARD'),(1,N'LOUNGE',N'LIGHTS,FURNITURE,OUTLETS,CLEAN',N'LIGHTS,OUTLETS,CLEAN',N'FURNITURE'),
                          (2,N'LAUNDRY',N'MACHINES,LEAKS,VENT,CLEAN',N'MACHINES,LEAKS,CLEAN',N'VENT'),(3,N'COURTYARD',N'PATHS,LIGHTS,BINS',N'PATHS,LIGHTS',N'BINS'))a(Seq,Area,AllCodes,PassedShort,Failed) ON a.Seq=n.n%4
WHERE n.n<=19;
INSERT INTO app.StaffAnnouncement(PropertyKey,ByUserKey,TemplateCode,AudienceCode,Title,BodyText,StateCode,CreatedAtUtc)
SELECT @liv_prop,@liv_asst,t.Code,CASE n.n%3 WHEN 0 THEN N'BUILDING' WHEN 1 THEN N'FLOOR_1' ELSE N'FLOOR_2' END,t.Title,t.Body,CASE WHEN n.n%5=0 THEN N'RETURNED' ELSE N'APPROVED' END,DATEADD(DAY,-(7+n.n*5),@liv_now)
FROM @liv_n n JOIN (VALUES(0,N'QUIET_HOURS',N'Quiet hours reminder',N'Finals are under way. Please keep noise low from 10 PM to 8 AM. Ask the front desk if you need a quiet study space.'),
                          (1,N'EVENT_REMINDER',N'Event reminder',N'There is a community event this week. See the Events page for the time, place and accessibility details.'),
                          (2,N'ROOM_CLOSED',N'Common room closed',N'A common room is closed while it is set up or repaired. The building notice board shows which one.'))t(Seq,Code,Title,Body) ON t.Seq=n.n%3
WHERE n.n<=10;
;
/* ---- Campus Family and Campus Crew ---- */
/* Family (demonstration resident's family): the three charge slots still free, payment attempts, delegate and supporter tasks, released pickups, access history, answered and open
   help cases, property notices. Crew (Brightwork): technician roster with spread clearances, about sixty jobs over the last and next two weeks with visits, reviews and messages,
   and turn units on whole floors with ten batches. All rows are fictional. Dates are offsets from the real UTC date (the server's clock.Today, as seeds 56 and 57 do); payment
   history that sits beside seed 59's fixed dates is fixed too. The emergency contact stays empty on purpose. */
DECLARE @fam_Now DATETIME2(3)=SYSUTCDATETIME();
DECLARE @fam_Today DATE=CAST(SYSUTCDATETIME() AS DATE);
DECLARE @fam_Day DATETIME2(3)=CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2(3));
DECLARE @fam_Profile BIGINT=(SELECT rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN app.AppUser u ON u.AppUserKey=rp.AppUserKey WHERE u.ExternalSubject=N'demo.living.prearrival');
DECLARE @fam_Property BIGINT=(SELECT ra.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey=rp.ResidentAccountKey WHERE rp.ResidentProfileKey=@fam_Profile);
DECLARE @fam_Rel TABLE(Code NVARCHAR(40) NOT NULL PRIMARY KEY,RelationshipKey BIGINT NOT NULL,AppUserKey BIGINT NOT NULL);
INSERT INTO @fam_Rel(Code,RelationshipKey,AppUserKey)
SELECT r.RelationshipCode,r.RelationshipKey,r.AppUserKey FROM app.Relationship r JOIN app.AppUser u ON u.AppUserKey=r.AppUserKey
WHERE r.ProductCode=N'family' AND r.ResidentProfileKey=@fam_Profile
  AND u.ExternalSubject IN(N'demo.family.guarantor',N'demo.family.payer',N'demo.family.supporter',N'demo.family.delegate');
DECLARE @fam_Desk BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.living.desk');
IF @fam_Profile IS NULL OR @fam_Property IS NULL OR @fam_Desk IS NULL OR (SELECT COUNT(*) FROM @fam_Rel)<>4
  RAISERROR(N'The Campus Family demonstration relationships were not found (seeds 09, 15, 48 and 54).',16,1);

/* Charges: one per code and relationship is allowed, so only these three are free. */
INSERT INTO app.FamilyCharge(ResidentProfileKey,ChargeCode,RelationshipCode,Amount,DueDate,StatusCode,PaidAtUtc,PaidByUserKey,ConfirmationReference,StatementReference)
SELECT @fam_Profile,v.Code,v.Who,v.Amount,DATEADD(DAY,v.DueDays,@fam_Today),CASE WHEN v.PaidDays IS NULL THEN N'DUE' ELSE N'PAID' END,
       DATEADD(DAY,v.PaidDays,DATEADD(HOUR,15,@fam_Day)),CASE WHEN v.PaidDays IS NULL THEN NULL ELSE r.AppUserKey END,v.Receipt,v.Stm
FROM(VALUES(N'PARKING_PERMIT',N'GUARANTOR',220.00,45,CAST(NULL AS INT),CAST(NULL AS NVARCHAR(40)),N'STM-FAM-G02'),
           (N'FIRST_MONTH_RENT',N'GUARANTOR',1150.00,-35,-40,N'PAY-FAM0001',N'STM-FAM-G01'),
           (N'SECURITY_DEPOSIT',N'PAYER',600.00,-95,-100,N'PAY-FAM0002',N'STM-FAM-P01'))v(Code,Who,Amount,DueDays,PaidDays,Receipt,Stm)
JOIN @fam_Rel r ON r.Code=v.Who
WHERE NOT EXISTS(SELECT 1 FROM app.FamilyCharge c WHERE c.ResidentProfileKey=@fam_Profile AND c.ChargeCode=v.Code AND c.RelationshipCode=v.Who);

/* Payment history: every attempt here is older than the one already on the charge, so each charge keeps its latest status. */
INSERT INTO app.FamilyPaymentAttempt(RelationshipKey,FamilyChargeKey,ReferenceCode,ConfirmationReference,Amount,StatusCode,CreatedAtUtc,UpdatedAtUtc)
SELECT r.RelationshipKey,c.FamilyChargeKey,v.Ref,v.Receipt,c.Amount,v.Status,v.Made,v.Made
FROM(SELECT x.Code,x.Ref,CAST(NULL AS NVARCHAR(40)) AS Receipt,CAST(x.Status AS NVARCHAR(20)) AS Status,CAST(x.Made AS DATETIME2(3)) AS Made
     FROM(VALUES(N'FIRST_MONTH_RENT',N'TXN-FAM01',N'DECLINED','2026-09-04T18:20:00'),(N'FIRST_MONTH_RENT',N'TXN-FAM02',N'DECLINED','2026-09-18T09:05:00'),
                (N'FIRST_MONTH_RENT',N'TXN-FAM03',N'DECLINED','2026-10-06T20:40:00'),(N'FIRST_MONTH_RENT',N'TXN-FAM04',N'REVERSED','2026-10-22T11:15:00'),
                (N'FIRST_MONTH_RENT',N'TXN-FAM05',N'DECLINED','2026-11-09T17:30:00'),(N'PARKING_PERMIT',N'TXN-FAM06',N'DECLINED','2026-09-12T08:10:00'),
                (N'PARKING_PERMIT',N'TXN-FAM07',N'DECLINED','2026-10-15T19:00:00'),(N'PARKING_PERMIT',N'TXN-FAM08',N'DECLINED','2026-11-05T12:45:00'),
                (N'UTILITY_SETUP',N'TXN-FAM09',N'DECLINED','2026-10-28T16:00:00'),(N'UTILITY_SETUP',N'TXN-FAM10',N'DECLINED','2026-11-04T10:30:00'))x(Code,Ref,Status,Made)
     UNION ALL
     SELECT N'SECURITY_DEPOSIT',y.Ref,y.Receipt,CAST(y.Status AS NVARCHAR(20)),DATEADD(DAY,y.Days,DATEADD(HOUR,14,@fam_Day))
     FROM(VALUES(N'TXN-FAM11',CAST(NULL AS NVARCHAR(40)),N'DECLINED',-130),(N'TXN-FAM12',NULL,N'DECLINED',-118),(N'TXN-FAM13',NULL,N'REVERSED',-110),
                (N'TXN-FAM14',NULL,N'DECLINED',-104),(N'TXN-FAM15',N'PAY-FAM0002',N'APPLIED',-100))y(Ref,Receipt,Status,Days)) v
JOIN @fam_Rel r ON r.Code=N'PAYER'
JOIN app.FamilyCharge c ON c.ResidentProfileKey=@fam_Profile AND c.RelationshipCode=N'PAYER' AND c.ChargeCode=v.Code;

/* The two task codes each shared relationship did not yet have. */
INSERT INTO app.FamilyShareTask(RelationshipKey,TaskCode,DueDate,StatusCode,AcknowledgedAtUtc,CompletedAtUtc,CreatedAtUtc)
SELECT r.RelationshipKey,v.Task,DATEADD(DAY,v.DueDays,@fam_Today),v.Status,
       DATEADD(DAY,v.DoneDays-1,@fam_Now),CASE WHEN v.Status=N'DONE' THEN DATEADD(DAY,v.DoneDays,@fam_Now) END,DATEADD(DAY,-45,@fam_Now)
FROM(VALUES(N'SUPPORTER',N'CONFIRM_ARRIVAL',-6,N'DONE',-9),(N'SUPPORTER',N'HELP_UNLOAD',34,N'OPEN',-2),
           (N'DELEGATE',N'PLAN_TRAVEL',-12,N'DONE',-14),(N'DELEGATE',N'GATHER_SUPPLIES',26,N'OPEN',-3))v(Who,Task,DueDays,Status,DoneDays)
JOIN @fam_Rel r ON r.Code=v.Who
WHERE NOT EXISTS(SELECT 1 FROM app.FamilyShareTask t WHERE t.RelationshipKey=r.RelationshipKey AND t.TaskCode=v.Task AND t.StatusCode<>N'WITHDRAWN');

/* Items the delegate has already collected at the desk, about one a week. */
INSERT INTO app.FamilyPickup(RelationshipKey,ItemCode,TaskCode,StatusCode,ExpiresAtUtc,ReleasedAtUtc,ReleasedByUserKey,CreatedAtUtc)
SELECT r.RelationshipKey,CHOOSE(1+v.n%3,N'ROOM_KEY',N'PARCEL',N'WELCOME_PACK'),N'PU-FAM'+RIGHT(N'00'+CONVERT(NVARCHAR(3),v.n),2),N'RELEASED',
       DATEADD(DAY,14-v.n*7,@fam_Now),DATEADD(DAY,-v.n*7,DATEADD(HOUR,20+v.n%6,@fam_Now)),@fam_Desk,DATEADD(DAY,-v.n*7,@fam_Now)
FROM(VALUES(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12),(13),(14),(15),(16))v(n)
JOIN @fam_Rel r ON r.Code=N'DELEGATE';

/* What the family looked at, over about four months (the resident sees the latest). */
INSERT INTO app.FamilyAccessLog(RelationshipKey,WhatCode,OccurredAtUtc)
SELECT r.RelationshipKey,w.What,DATEADD(DAY,-d.n*3-w.Seq%3,DATEADD(HOUR,8+(d.n*5+w.Seq)%12,DATEADD(MINUTE,w.Seq*7+d.n%23,@fam_Day)))
FROM(VALUES(N'SUPPORTER',N'SCOPE',0),(N'SUPPORTER',N'MOVE_IN_STATUS',1),(N'SUPPORTER',N'MOVE_IN_TASKS',2),
           (N'DELEGATE',N'SCOPE',0),(N'DELEGATE',N'MOVE_IN_LOGISTICS',1),(N'DELEGATE',N'MOVE_IN_TASKS',2),(N'DELEGATE',N'MOVE_IN_PICKUP',3),
           (N'GUARANTOR',N'OBLIGATION',1))w(Who,What,Seq)
CROSS JOIN(VALUES(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12),(13),(14),(15),(16),(17),(18),(19),(20),(21),(22),(23),(24),(25),(26),(27),(28),(29),(30),(31),(32),(33),(34),(35),(36))d(n)
JOIN @fam_Rel r ON r.Code=w.Who;

/* Help cases: answered history plus one waiting for each person (the limit is three waiting). */
INSERT INTO app.FamilySupportCase(RelationshipKey,ReferenceCode,TopicCode,MessageText,StatusCode,AnswerText,CreatedAtUtc,AnsweredAtUtc,TransactionReference)
SELECT r.RelationshipKey,N'FQ-'+v.Ref,v.Topic,v.Question,CASE WHEN v.Answer IS NULL THEN N'OPEN' ELSE N'ANSWERED' END,v.Answer,
       DATEADD(DAY,-v.Ago,@fam_Now),CASE WHEN v.Answer IS NOT NULL THEN DATEADD(DAY,1-v.Ago,@fam_Now) END,v.Txn
FROM(VALUES
 (N'SUPPORTER',N'FAMS01',N'MOVE_IN',N'What time can we start unloading on the day?',N'Unloading can start at your booked arrival time.',CAST(NULL AS NVARCHAR(16)),150),
 (N'SUPPORTER',N'FAMS02',N'PROPERTY',N'Is there a lift near the loading area?',N'Yes, the lift by the north entrance serves every floor.',NULL,132),
 (N'SUPPORTER',N'FAMS03',N'MOVE_IN',N'Can two of us come to help with the boxes?',N'Yes. Please both sign in at the front desk.',NULL,111),
 (N'SUPPORTER',N'FAMS04',N'ACCESS',N'Why can I no longer see the pickup list?',N'The resident has not shared pickup with you.',NULL,96),
 (N'SUPPORTER',N'FAMS05',N'PROPERTY',N'Where is the nearest place to buy cleaning supplies?',N'The front desk keeps a short list of nearby shops.',NULL,81),
 (N'SUPPORTER',N'FAMS06',N'OTHER',N'Can we leave an empty suitcase in storage?',N'There is no visitor storage. Please take it with you.',NULL,66),
 (N'SUPPORTER',N'FAMS07',N'MOVE_IN',N'Do we need to bring our own cart?',N'No. Carts are available from the lobby.',NULL,52),
 (N'SUPPORTER',N'FAMS08',N'PROPERTY',N'Is the main entrance open at weekends?',N'Please use the north entrance until the notice ends.',NULL,37),
 (N'SUPPORTER',N'FAMS09',N'ACCESS',N'How long will I be able to see the move-in status?',N'Until the access end date shown on your access page.',NULL,23),
 (N'SUPPORTER',N'FAMS10',N'MOVE_IN',N'Could the arrival time move by an hour?',N'The resident can change the booking from their own app.',NULL,11),
 (N'SUPPORTER',N'FAMS11',N'OTHER',N'Is there a quiet room for a short rest after the drive?',NULL,NULL,2),
 (N'GUARANTOR',N'FAMG01',N'GUARANTY',N'Which charges does the guaranty cover?',N'Rent and fees, as written on the record shown.',NULL,160),
 (N'GUARANTOR',N'FAMG02',N'DOCUMENTS',N'Who should sign the guaranty form?',N'The designated signer shown on the document.',NULL,139),
 (N'GUARANTOR',N'FAMG03',N'DOCUMENTS',N'What proof of insurance is accepted?',N'Cover for belongings and liability for the whole lease.',NULL,118),
 (N'GUARANTOR',N'FAMG04',N'GUARANTY',N'Has the limit changed this term?',N'A change is recorded as a new dated version.',NULL,94),
 (N'GUARANTOR',N'FAMG05',N'OTHER',N'Can I get a copy of the record for my files?',N'The reference and dates are shown on your guaranty page.',NULL,73),
 (N'GUARANTOR',N'FAMG06',N'DOCUMENTS',N'Does the insurance need to name the property?',N'The property team will tell you if anything is missing.',NULL,54),
 (N'GUARANTOR',N'FAMG07',N'GUARANTY',N'When does the guaranty end?',N'On the end date shown on the record.',NULL,31),
 (N'GUARANTOR',N'FAMG08',N'DOCUMENTS',N'I submitted the proof. Is anything else needed?',NULL,NULL,3),
 (N'PAYER',N'FAMP01',N'PAYMENT',N'The deposit payment did not go through. What now?',N'The charge stayed due and you could try again.',N'TXN-FAM11',128),
 (N'PAYER',N'FAMP02',N'REFUND',N'A deposit payment was reversed. Was anything taken?',N'No. The reversal left the charge due.',N'TXN-FAM13',108),
 (N'PAYER',N'FAMP03',N'PAYMENT',N'Can you confirm the deposit was received?',N'Yes. It is applied to the account.',N'TXN-FAM15',99),
 (N'PAYER',N'FAMP04',N'DISPUTE',N'I expected a different amount for parking.',N'The permit amount is the one on your statement.',NULL,77),
 (N'PAYER',N'FAMP05',N'PAYMENT',N'Why was the rent attempt declined?',N'The payment source declined it. Nothing was charged.',N'TXN-FAM03',70),
 (N'PAYER',N'FAMP06',N'OTHER',N'Where do I find older statements?',N'Each charge shows its statement reference.',NULL,55),
 (N'PAYER',N'FAMP07',N'REFUND',N'Is a refund owed for the reversed rent attempt?',N'No. Nothing was received for that attempt.',N'TXN-FAM04',44),
 (N'PAYER',N'FAMP08',N'PAYMENT',N'Can reminders be turned on for due dates?',N'Yes, from the reminders page.',NULL,19),
 (N'PAYER',N'FAMP09',N'DISPUTE',N'Please check the due date on the parking permit.',NULL,NULL,4)
 )v(Who,Ref,Topic,Question,Answer,Txn,Ago)
JOIN @fam_Rel r ON r.Code=v.Who;

/* Property notices about every five days for four months. None has ended, so all can be read. */
INSERT INTO app.FamilyPropertyNotice(PropertyKey,KindCode,Title,Body,PostedUtc,EndsUtc)
SELECT @fam_Property,v.Kind,v.Title,v.Body,DATEADD(DAY,-v.Ago,DATEADD(HOUR,9,@fam_Day)),NULL
FROM(VALUES
 (N'ARRIVAL',N'Arrival times open for booking',N'Residents can now book an arrival time from their own app.',118),
 (N'SERVICE',N'Lift servicing this week',N'One lift at a time will be out of use during working hours.',113),
 (N'PARKING',N'Lot B line painting',N'Part of Lot B is closed while the lines are repainted.',108),
 (N'LOADING',N'Loading bay hours',N'The north loading bay is open from 8:00 to 20:00.',102),
 (N'SERVICE',N'Fire alarm testing',N'Alarms will sound briefly on the test morning. No action is needed.',96),
 (N'ARRIVAL',N'What to bring to check in',N'Bring photo identification and your booking reference.',91),
 (N'SERVICE',N'Heating checks in all rooms',N'Staff will visit rooms to check heating. Residents are told the day before.',85),
 (N'PARKING',N'Permit collection',N'Parking permits are collected from the front desk.',79),
 (N'LOADING',N'Carts and trolleys',N'Please return carts to the lobby after use.',73),
 (N'SERVICE',N'Window cleaning',N'Outside windows are being cleaned block by block.',68),
 (N'ARRIVAL',N'Front desk opening hours',N'The desk is staffed every day of the move-in period.',62),
 (N'PARKING',N'Visitor parking at weekends',N'Visitor bays fill early. Allow extra time.',57),
 (N'SERVICE',N'Laundry room refit',N'The east laundry room is closed for new machines. Use the west room.',51),
 (N'LOADING',N'Keep fire doors clear',N'Do not wedge fire doors open while moving boxes.',46),
 (N'SERVICE',N'Network maintenance',N'The building network may drop for short periods overnight.',41),
 (N'ARRIVAL',N'Welcome packs',N'Welcome packs are handed out with keys.',35),
 (N'PARKING',N'Bicycle racks added',N'New racks are beside the south entrance.',30),
 (N'SERVICE',N'Pest control visit',N'A routine visit covers corridors and bin rooms.',25),
 (N'LOADING',N'Large items',N'Tell the front desk before delivering furniture.',20),
 (N'ARRIVAL',N'Staggered arrival windows',N'Arriving in your booked window keeps the lifts moving.',16),
 (N'SERVICE',N'Hot water work',N'Hot water may be reduced for a few hours in the west wing.',12),
 (N'PARKING',N'Snow clearing',N'Move vehicles out of marked bays on clearing mornings.',8),
 (N'LOADING',N'North entrance only',N'Use the north entrance for all loading.',5),
 (N'ARRIVAL',N'Holiday desk cover',N'The desk keeps shorter hours over the holiday.',1)
 )v(Kind,Title,Body,Ago);

/* ---- Campus Crew ---- */
DECLARE @fam_Org BIGINT=(SELECT OrganizationKey FROM app.Organization WHERE OrganizationName=N'Brightwork Field Services');
DECLARE @fam_Tech BIGINT=(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@fam_Org AND RoleCode=N'TECHNICIAN' AND RelationshipKey IS NOT NULL ORDER BY VendorWorkerKey);
DECLARE @fam_Boss BIGINT=(SELECT TOP(1) VendorWorkerKey FROM app.VendorWorker WHERE OrganizationKey=@fam_Org AND RoleCode=N'DISPATCHER' AND RelationshipKey IS NOT NULL ORDER BY VendorWorkerKey);
DECLARE @fam_Reviewer BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.facilities');
IF @fam_Org IS NULL OR @fam_Tech IS NULL OR @fam_Boss IS NULL OR @fam_Reviewer IS NULL RAISERROR(N'The demonstration company, its workers or the facilities leader were not found (seeds 15 and 20).',16,1);

/* Roster with clearances that have ended, end soon and run long. None of these has a sign-in. */
INSERT INTO app.VendorWorker(OrganizationKey,RelationshipKey,GivenName,RoleCode,StatusCode,ClearedUntil)
SELECT @fam_Org,NULL,v.Name,v.Role,N'ACTIVE',DATEADD(DAY,v.Days,@fam_Today)
FROM(VALUES(N'Alex',N'TECHNICIAN',-20),(N'Blair',N'TECHNICIAN',-3),(N'Cameron',N'TECHNICIAN',6),(N'Devon',N'TECHNICIAN',13),(N'Emery',N'SUPERVISOR',21),
           (N'Finley',N'TECHNICIAN',29),(N'Harper',N'TECHNICIAN',44),(N'Jules',N'TECHNICIAN',68),(N'Kendall',N'SUPERVISOR',97),(N'Logan',N'TECHNICIAN',135),
           (N'Marlow',N'TECHNICIAN',190),(N'Noor',N'TECHNICIAN',260))v(Name,Role,Days);

/* Jobs: up to twenty open work orders at each of the first three properties the company is approved for. The same pattern at each, so no property stands out. */
DECLARE @fam_Job TABLE(WorkOrderKey BIGINT NOT NULL PRIMARY KEY,rn INT NOT NULL,m INT NOT NULL,WinDate DATE NOT NULL,Offered DATETIME2(3) NOT NULL,CrewJobKey BIGINT NULL);
;WITH P AS(SELECT TOP(3) c.PropertyKey FROM app.VendorCoverage c WHERE c.OrganizationKey=@fam_Org AND c.ApprovedUntil IS NULL ORDER BY c.PropertyKey),
W AS(SELECT w.WorkOrderKey,CAST(ROW_NUMBER() OVER(PARTITION BY w.PropertyKey ORDER BY w.OpenedDateKey,w.WorkOrderKey) AS INT) AS rn
     FROM dw.FactWorkOrder w JOIN P p ON p.PropertyKey=w.PropertyKey
     WHERE w.StatusCode IN(N'OPEN',N'IN_PROGRESS') AND w.UnitKey IS NOT NULL AND NOT EXISTS(SELECT 1 FROM app.CrewJob j WHERE j.WorkOrderKey=w.WorkOrderKey))
INSERT INTO @fam_Job(WorkOrderKey,rn,m,WinDate,Offered)
SELECT WorkOrderKey,rn,rn%10,d.WinDate,
       CASE WHEN d.WinDate>@fam_Today THEN DATEADD(DAY,-1-rn%5,DATEADD(HOUR,10,@fam_Day)) ELSE DATEADD(DAY,-4,DATEADD(HOUR,10,CAST(d.WinDate AS DATETIME2(3)))) END
FROM W CROSS APPLY(SELECT DATEADD(DAY,CASE WHEN rn%10 IN(0,1,2,3,8) THEN 1+(rn*3)%14 WHEN rn%10=9 THEN 0 WHEN rn%10=6 THEN -1 ELSE -2-rn END,@fam_Today) AS WinDate)d
WHERE rn<=20;

INSERT INTO app.CrewJob(OrganizationKey,WorkOrderKey,AssignedWorkerKey,StatusCode,WindowDate,WindowCode,OfferedUntil,DeclineReasonCode,DecidedByWorkerKey,DecidedAtUtc,OfferedAtUtc)
SELECT @fam_Org,j.WorkOrderKey,CASE WHEN j.m IN(3,4,5,6,7,9) THEN @fam_Tech END,
       CASE WHEN j.m IN(0,1) THEN N'OFFERED' WHEN j.m=8 THEN N'DECLINED' ELSE N'ACCEPTED' END,
       j.WinDate,CHOOSE(1+j.rn%3,N'MORNING',N'AFTERNOON',N'ANYTIME'),
       CASE WHEN j.m IN(0,1) THEN DATEADD(DAY,5,@fam_Today) ELSE DATEADD(DAY,3,CAST(j.Offered AS DATE)) END,
       CASE WHEN j.m=8 THEN CHOOSE(1+(j.rn/10)%3,N'NO_CAPACITY',N'TIMING',N'SCOPE_UNCLEAR') END,
       CASE WHEN j.m NOT IN(0,1) THEN @fam_Boss END,CASE WHEN j.m NOT IN(0,1) THEN DATEADD(HOUR,5,j.Offered) END,j.Offered
FROM @fam_Job j;
UPDATE f SET CrewJobKey=j.CrewJobKey FROM @fam_Job f JOIN app.CrewJob j ON j.WorkOrderKey=f.WorkOrderKey AND j.OrganizationKey=@fam_Org;

/* Visits: m 4, 5, 6 and 7 are finished (rn 14 was sent back, so it is on site again); m 9 arrived today. */
INSERT INTO app.CrewJobVisit(CrewJobKey,StatusCode,ArrivedAtUtc,ArrivedByWorkerKey,CompletedAtUtc,UpdatedAtUtc)
SELECT j.CrewJobKey,s.Status,a.Arrived,@fam_Tech,CASE WHEN s.Status=N'COMPLETED' THEN DATEADD(MINUTE,100,a.Arrived) END,
       CASE WHEN j.rn=14 THEN DATEADD(HOUR,26,a.Arrived) WHEN s.Status=N'COMPLETED' THEN DATEADD(MINUTE,100,a.Arrived) ELSE a.Arrived END
FROM @fam_Job j
CROSS APPLY(SELECT CASE WHEN j.m=9 OR j.rn=14 THEN N'ARRIVED' ELSE N'COMPLETED' END AS Status)s
CROSS APPLY(SELECT CASE WHEN j.m=9 THEN DATEADD(MINUTE,-90,@fam_Now) ELSE DATEADD(HOUR,9+j.rn%5,CAST(j.WinDate AS DATETIME2(3))) END AS Arrived)a
WHERE j.m IN(4,5,6,7,9);

INSERT INTO app.CrewJobCheck(CrewJobKey,ItemCode,DoneAtUtc)
SELECT v.CrewJobKey,c.Item,DATEADD(MINUTE,c.Mins,v.ArrivedAtUtc)
FROM @fam_Job j JOIN app.CrewJobVisit v ON v.CrewJobKey=j.CrewJobKey
JOIN(VALUES(N'SAFE',5),(N'SCOPE',10),(N'DONE',70),(N'TESTED',80),(N'CLEAN',95))c(Item,Mins) ON j.m<>9 OR c.Mins<=10;

INSERT INTO app.CrewJobLine(CrewJobKey,KindCode,ItemCode,Quantity,AddedAtUtc)
SELECT v.CrewJobKey,l.Kind,CASE WHEN l.Kind=N'MATERIAL' THEN CHOOSE(1+j.rn%5,N'FILTER',N'FIXTURE',N'FASTENERS',N'SEALANT',N'SMALL_PART') END,
       CASE WHEN l.Kind=N'MATERIAL' THEN 1+j.rn%3 ELSE 1+0.25*(j.rn%5) END,v.CompletedAtUtc
FROM @fam_Job j JOIN app.CrewJobVisit v ON v.CrewJobKey=j.CrewJobKey AND v.CompletedAtUtc IS NOT NULL
CROSS JOIN(VALUES(N'LABOUR'),(N'MATERIAL'))l(Kind);

INSERT INTO app.CrewJobEvidence(CrewJobKey,SampleCode,AddedAtUtc)
SELECT v.CrewJobKey,e.Sample,DATEADD(MINUTE,e.Mins,v.ArrivedAtUtc)
FROM @fam_Job j JOIN app.CrewJobVisit v ON v.CrewJobKey=j.CrewJobKey
JOIN(VALUES(N'BEFORE_WIDE',8),(N'AFTER_WIDE',90),(N'AFTER_CLOSE',92))e(Sample,Mins) ON j.m<>9 OR e.Mins<=8;

/* Accepted by the property for m 4, 5 and 7; rn 14 sent back once; m 6 waits (finished yesterday). */
INSERT INTO app.CrewJobReview(CrewJobKey,DecisionCode,ReasonCode,ReviewedByUserKey,ReviewedAtUtc)
SELECT j.CrewJobKey,CASE WHEN j.rn=14 THEN N'REWORK' ELSE N'ACCEPTED' END,CASE WHEN j.rn=14 THEN N'EVIDENCE' END,@fam_Reviewer,
       DATEADD(HOUR,26,v.ArrivedAtUtc)
FROM @fam_Job j JOIN app.CrewJobVisit v ON v.CrewJobKey=j.CrewJobKey
WHERE j.m IN(4,5,7);

/* A conversation on the jobs still ahead, so a job has a history to read. */
INSERT INTO app.CrewJobMessage(CrewJobKey,SideCode,SenderGivenName,QuestionCode,Note,CreatedAtUtc)
SELECT j.CrewJobKey,t.Side,CASE WHEN t.Side=N'VENDOR' THEN N'Casey' ELSE N'Property team' END,t.Question,t.Note,
       DATEADD(MINUTE,t.Seq*DATEDIFF(MINUTE,j.Offered,@fam_Now)/8,j.Offered)
FROM @fam_Job j
CROSS JOIN(VALUES(1,N'VENDOR',N'ACCESS',N'Will the unit be empty when we arrive?'),(2,N'PROPERTY',N'REPLY',N'Yes. Collect the key from the office.'),
                 (3,N'VENDOR',N'SCOPE',N'Is it only the one room?'),(4,N'PROPERTY',N'REPLY',N'Only the room on the work order.'),
                 (5,N'VENDOR',N'PARTS',N'Is a spare part held on site?'),(6,N'PROPERTY',N'REPLY',N'No. Please bring it with you.'),
                 (7,N'VENDOR',N'TIMING',N'Can we start half an hour early?'))t(Seq,Side,Question,Note)
WHERE j.m IN(2,3,9);

/* Turn units: six vacant-unit turns on each of five floors at two approved properties (not the slow-turn story property C-003). Move-outs are after the 1 December data date and
   move-ins are seven weeks or more ahead, so none reads as late, at risk or stuck. */
DECLARE @fam_Floor TABLE(g INT NOT NULL PRIMARY KEY,PropertyKey BIGINT NOT NULL,BuildingKey BIGINT NOT NULL,FloorNumber INT NOT NULL,StageCode NVARCHAR(20) NOT NULL);
;WITH P AS(SELECT TOP(2) c.PropertyKey FROM app.VendorCoverage c JOIN dw.DimProperty p ON p.PropertyKey=c.PropertyKey
           WHERE c.OrganizationKey=@fam_Org AND c.ApprovedUntil IS NULL AND p.PropertyCode<>N'C-003' ORDER BY c.PropertyKey),
F AS(SELECT u.PropertyKey,u.BuildingKey,CAST(u.FloorNumber AS INT) AS FloorNumber,
            ROW_NUMBER() OVER(PARTITION BY u.PropertyKey ORDER BY u.BuildingKey,CAST(u.FloorNumber AS INT)) AS n
     FROM dw.DimUnit u JOIN P ON P.PropertyKey=u.PropertyKey
     WHERE NOT EXISTS(SELECT 1 FROM app.TurnBoardItem t WHERE t.UnitKey=u.UnitKey)
     GROUP BY u.PropertyKey,u.BuildingKey,CAST(u.FloorNumber AS INT) HAVING COUNT(*)>=8),
G AS(SELECT PropertyKey,BuildingKey,FloorNumber,CAST(ROW_NUMBER() OVER(ORDER BY PropertyKey,n) AS INT) AS g FROM F WHERE n<=5)
INSERT INTO @fam_Floor(g,PropertyKey,BuildingKey,FloorNumber,StageCode)
SELECT g,PropertyKey,BuildingKey,FloorNumber,CHOOSE(1+(g-1)%4,N'REPAIR',N'PAINT',N'CLEAN',N'FURNISH') FROM G;

DECLARE @fam_Unit TABLE(UnitKey BIGINT NOT NULL PRIMARY KEY,g INT NOT NULL,rn INT NOT NULL,TurnKey BIGINT NULL);
INSERT INTO @fam_Unit(UnitKey,g,rn)
SELECT x.UnitKey,x.g,x.rn FROM(
  SELECT u.UnitKey,f.g,CAST(ROW_NUMBER() OVER(PARTITION BY f.g ORDER BY u.UnitCode) AS INT) AS rn
  FROM @fam_Floor f JOIN dw.DimUnit u ON u.PropertyKey=f.PropertyKey AND u.BuildingKey=f.BuildingKey AND CAST(u.FloorNumber AS INT)=f.FloorNumber
  WHERE NOT EXISTS(SELECT 1 FROM app.TurnBoardItem t WHERE t.UnitKey=u.UnitKey)) x
WHERE x.rn<=6;

INSERT INTO app.TurnBoardItem(PropertyKey,UnitKey,SeasonCode,MoveOutDate,MoveInDate,StageCode,StageEnteredDate,VendorKey,FailedInspections)
SELECT f.PropertyKey,n.UnitKey,N'WINTER-2026','2026-12-08',DATEADD(DAY,50+(n.g+n.rn)%20,@fam_Today),f.StageCode,DATEADD(DAY,-1-n.rn%3,@fam_Today),v.VendorKey,0
FROM @fam_Unit n JOIN @fam_Floor f ON f.g=n.g
LEFT JOIN dw.DimVendor v ON v.VendorCode=CASE f.StageCode WHEN N'REPAIR' THEN N'VEN-001' WHEN N'PAINT' THEN N'VEN-004' WHEN N'CLEAN' THEN N'VEN-004' ELSE N'VEN-005' END;
UPDATE n SET TurnKey=t.TurnBoardItemKey FROM @fam_Unit n JOIN app.TurnBoardItem t ON t.UnitKey=n.UnitKey AND t.SeasonCode=N'WINTER-2026';
INSERT INTO app.TurnStageEvent(TurnBoardItemKey,StageCode,EventCode,EventDate)
SELECT t.TurnBoardItemKey,t.StageCode,N'ENTERED',t.StageEnteredDate FROM @fam_Unit n JOIN app.TurnBoardItem t ON t.TurnBoardItemKey=n.TurnKey;

/* One batch of five units on each floor, led by the technician account; the sixth unit on each floor is free to plan. */
DECLARE @fam_Batch TABLE(g INT NOT NULL PRIMARY KEY,WorkDate DATE NOT NULL,Id UNIQUEIDENTIFIER NOT NULL);
INSERT INTO @fam_Batch(g,WorkDate,Id)
SELECT f.g,DATEADD(DAY,v.Days,@fam_Today),NEWID()
FROM @fam_Floor f JOIN(VALUES(1,-6),(2,-4),(3,-2),(4,0),(5,1),(6,3),(7,5),(8,7),(9,9),(10,12))v(g,Days) ON v.g=f.g;
INSERT INTO app.CrewBatch(PublicId,OrganizationKey,PropertyKey,BuildingKey,FloorNumber,PhaseCode,WorkDate,LeadWorkerKey,PlannedByWorkerKey,PlannedAtUtc)
SELECT b.Id,@fam_Org,f.PropertyKey,f.BuildingKey,f.FloorNumber,f.StageCode,b.WorkDate,@fam_Tech,@fam_Boss,DATEADD(DAY,-8,@fam_Now)
FROM @fam_Batch b JOIN @fam_Floor f ON f.g=b.g;
INSERT INTO app.CrewBatchUnit(CrewBatchKey,TurnBoardItemKey,StatusCode,ReasonCode,UpdatedAtUtc,UpdatedByWorkerKey)
SELECT c.CrewBatchKey,n.TurnKey,s.Status,CASE WHEN s.Status=N'REWORK' THEN CHOOSE(1+n.g%3,N'QUALITY',N'PARTS_DELAY',N'INCOMPLETE') END,
       CASE WHEN s.Status=N'PENDING' THEN c.PlannedAtUtc WHEN b.WorkDate<@fam_Today THEN DATEADD(HOUR,15,CAST(b.WorkDate AS DATETIME2(3))) ELSE DATEADD(MINUTE,-30,@fam_Now) END,
       CASE WHEN s.Status=N'PENDING' THEN @fam_Boss ELSE @fam_Tech END
FROM @fam_Unit n JOIN @fam_Batch b ON b.g=n.g
JOIN app.CrewBatch c ON c.PublicId=b.Id
CROSS APPLY(SELECT CASE WHEN b.WorkDate<@fam_Today AND n.rn=3 AND n.g<>1 THEN N'REWORK'
                        WHEN b.WorkDate<@fam_Today AND (n.g=1 OR n.rn<>5) THEN N'DONE'
                        WHEN b.WorkDate=@fam_Today AND n.rn<=2 THEN N'DONE'
                        ELSE N'PENDING' END AS Status)s
WHERE n.rn<=5;
;
/* ---- Campus Leasing and Campus Connect ---- */
/* Added: leads at E-001 to E-004 over eight months with contact histories, owners and next steps; tours from five months back to two weeks ahead inside the staffed windows; questions; applications in every stage;
   overlapping campaigns with monthly spend; and for P3-JUNIPER (a little for P3-CEDAR) completed obligations, accepted evidence, monthly scorecards, shared records, comments and access events.
   Leasing and Connect dates count from the database clock (as seeds 29 to 47 do); warehouse obligation dates are fixed, all before September 2026 and complete, so no partnership measure or monitor moves.
   P3-SUMMIT, P3-EASTGATE, the facilities representative and the prospects demo.leasing and demo.leasing.verified stay quiet. Every number here is untuned and fictional. */
DECLARE @lsg_now DATETIME2(3)=SYSUTCDATETIME();
DECLARE @lsg_today DATE=CAST(@lsg_now AS DATE);
DECLARE @lsg_month DATE=DATEFROMPARTS(YEAR(@lsg_today),MONTH(@lsg_today),1);
DECLARE @lsg_consultant BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.consultant');
DECLARE @lsg_colleague BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.colleague');
DECLARE @lsg_manager BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.manager');
DECLARE @lsg_marketing BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.leasing.marketing');

DECLARE @lsg_num TABLE(N INT PRIMARY KEY);
INSERT INTO @lsg_num(N)
SELECT a.v*100+b.v*10+c.v+1
FROM (VALUES(0),(1),(2),(3),(4),(5),(6),(7),(8),(9))a(v)
CROSS JOIN (VALUES(0),(1),(2),(3),(4),(5),(6),(7),(8),(9))b(v)
CROSS JOIN (VALUES(0),(1),(2),(3),(4),(5),(6),(7),(8),(9))c(v);

DECLARE @lsg_prop TABLE(Slot INT PRIMARY KEY, PropertyKey BIGINT NOT NULL);
INSERT INTO @lsg_prop(Slot,PropertyKey)
SELECT v.Slot,p.PropertyKey FROM (VALUES(0,N'E-001'),(1,N'E-001'),(2,N'E-001'),(3,N'E-002'),(4,N'E-002'),(5,N'E-003'),(6,N'E-003'),(7,N'E-004'))v(Slot,Code)
JOIN dw.DimProperty p ON p.PropertyCode=v.Code;

/* Leads: 320 over the last 240 days. The newest few and a small share are still unanswered. */
DECLARE @lsg_lead TABLE(N INT PRIMARY KEY, PropertyKey BIGINT NOT NULL, Email NVARCHAR(254) NOT NULL, GivenName NVARCHAR(80) NOT NULL, AgeDays INT NOT NULL,
  CreatedAtUtc DATETIME2(3) NOT NULL, StatusCode NVARCHAR(10) NOT NULL, ContactedAtUtc DATETIME2(3) NULL);
INSERT INTO @lsg_lead(N,PropertyKey,Email,GivenName,AgeDays,CreatedAtUtc,StatusCode,ContactedAtUtc)
SELECT n.N,p.PropertyKey,CONCAT(N'vd.lead.',n.N,N'@campusinsights.local'),
  CONCAT(CHOOSE(1+n.N%24,N'Ari',N'Bryn',N'Cato',N'Devi',N'Elio',N'Fern',N'Gale',N'Hollis',N'Indra',N'Juno',N'Kei',N'Lark',N'Mika',N'Nico',N'Oren',N'Pia',N'Quill',N'Reese',N'Sage',N'Tamsin',N'Uma',N'Vero',N'Wren',N'Yael'),N' ',NCHAR(65+(n.N/24)%26),N'.'),
  x.Age,y.Created,
  CASE WHEN x.Age<=2 OR n.N%19=0 THEN N'NEW' WHEN x.Age>150 AND n.N%3=0 THEN N'CLOSED' ELSE N'CONTACTED' END,
  CASE WHEN x.Age<=2 OR n.N%19=0 THEN NULL ELSE DATEADD(HOUR,1+(n.N*11)%34,y.Created) END
FROM @lsg_num n
JOIN @lsg_prop p ON p.Slot=n.N%8
CROSS APPLY(SELECT (n.N*37)%240 AS Age)x
CROSS APPLY(SELECT DATEADD(DAY,-x.Age,DATEADD(HOUR,-(1+(n.N*7)%20),@lsg_now)) AS Created)y
WHERE n.N<=320;

INSERT INTO app.LeasingLead(PropertyKey,GivenName,Email,FollowUpCode,MoveInTermCode,ConsentVersion,ConsentAtUtc,SourceCode,StatusCode,CreatedAtUtc,LastSeenAtUtc,RepeatCount,ContactedAtUtc)
SELECT PropertyKey,GivenName,Email,N'EMAIL',CASE WHEN N%4=0 THEN NULL ELSE N'FALL_2027' END,N'LSG-CONSENT-1',CreatedAtUtc,N'PUBLIC_SITE',StatusCode,CreatedAtUtc,CreatedAtUtc,CASE WHEN N%23=0 THEN 1 ELSE 0 END,
  CASE WHEN ContactedAtUtc>@lsg_now THEN @lsg_now ELSE ContactedAtUtc END
FROM @lsg_lead;

/* Contact history: one to four contacts each, nine for every fifth lead. */
INSERT INTO app.LeasingInteraction(PropertyKey,Email,ActorUserKey,RequestPublicId,ChannelCode,DirectionCode,CategoryCode,NoteText,DeliveryCode,AtUtc)
SELECT l.PropertyKey,l.Email,
  CASE WHEN l.N%8<=4 THEN CASE WHEN l.N%4=0 THEN @lsg_colleague ELSE @lsg_consultant END ELSE @lsg_manager END,
  NEWID(),CHOOSE(1+(l.N+k.N)%4,N'CALL',N'EMAIL',N'SMS',N'APP'),
  CASE WHEN k.N%2=1 THEN N'OUT' ELSE N'IN' END,
  CASE WHEN k.N=1 THEN N'INQUIRY_REPLY' ELSE CHOOSE(1+(l.N+k.N)%5,N'TOUR_FOLLOWUP',N'PRICING_QUESTION',N'APPLICATION_REMINDER',N'SHARE_CARD',N'OTHER') END,
  CASE WHEN k.N%2=1 THEN CHOOSE(1+(l.N+k.N)%4,N'Answered the first questions.',N'Shared tour times.',N'Sent the published rent and fees.',N'Checked whether anything else was needed.')
       ELSE CHOOSE(1+(l.N+k.N)%4,N'Asked about room sizes.',N'Asked which utilities are included.',N'Said a weekday afternoon suits.',N'Is comparing two floor plans.') END,
  CASE WHEN k.N%2=1 THEN N'RECORDED_NOT_SENT' ELSE N'RECEIVED' END,t.At
FROM @lsg_lead l
JOIN @lsg_num k ON k.N<=CASE WHEN l.N%5=0 THEN 9 ELSE 1+l.N%4 END
CROSS APPLY(SELECT DATEADD(HOUR,(k.N-1)*(20+l.N%40),l.ContactedAtUtc) AS At)t
WHERE l.ContactedAtUtc IS NOT NULL AND t.At<=@lsg_now;

/* Owners and next steps at the consultant's two properties. Next steps are due from tomorrow, so none starts overdue. */
INSERT INTO app.LeasingLeadWork(PropertyKey,Email,OwnerUserKey,NextCode,NextDueOn,Version,UpdatedAtUtc)
SELECT PropertyKey,Email,CASE WHEN N%4=0 THEN @lsg_colleague ELSE @lsg_consultant END,
  CASE WHEN N%2=0 THEN CHOOSE(1+N%5,N'TOUR_FOLLOWUP',N'PRICING_QUESTION',N'GUARANTOR_INVITE',N'APPLICATION_REMINDER',N'CALL_BACK') END,
  CASE WHEN N%2=0 THEN DATEADD(DAY,1+N%25,@lsg_today) END,1,CreatedAtUtc
FROM @lsg_lead WHERE N%8<=4 AND N%3=0 AND StatusCode<>N'CLOSED';

INSERT INTO app.LeasingLeadHistory(PropertyKey,Email,KindCode,DetailText,ActorUserKey,AtUtc,DueOn,DoneOn)
SELECT l.PropertyKey,l.Email,v.Kind,v.Detail,CASE WHEN l.N%4=0 THEN @lsg_colleague ELSE @lsg_consultant END,t.At,
  CASE WHEN v.Kind<>N'OWNER' THEN CAST(DATEADD(DAY,3,t.At) AS DATE) END,CASE WHEN v.Kind=N'DONE' THEN CAST(t.At AS DATE) END
FROM @lsg_lead l
CROSS JOIN (VALUES(N'OWNER',N'Taken on: Taking it on',2),(N'NEXT',N'Next step: Get back to them',26),(N'DONE',N'Done: Get back to them',74))v(Kind,Detail,Hrs)
CROSS APPLY(SELECT DATEADD(HOUR,v.Hrs,l.CreatedAtUtc) AS At)t
WHERE l.N%8<=4 AND l.N%3=0 AND t.At<=@lsg_now;

/* Staffed tours inside the seeded windows, -150 to +14 days: about half of E-001's places and a fifth elsewhere. Slots already booked are left alone. */
DECLARE @lsg_slot TABLE(Rn INT PRIMARY KEY, PropertyKey BIGINT NOT NULL, SlotDate DATE NOT NULL, SlotTime TIME(0) NOT NULL, DayOffset INT NOT NULL);
INSERT INTO @lsg_slot(Rn,PropertyKey,SlotDate,SlotTime,DayOffset)
SELECT ROW_NUMBER() OVER(ORDER BY d.SlotDate,w.PropertyKey,w.StartTime),w.PropertyKey,d.SlotDate,w.StartTime,d.DayOffset
FROM (SELECT DATEADD(DAY,n.N-151,@lsg_today) AS SlotDate,n.N-151 AS DayOffset FROM @lsg_num n WHERE n.N<=165) d
JOIN app.LeasingTourWindow w ON w.WeekdayNumber=DATEDIFF(DAY,'19000101',d.SlotDate)%7+1
JOIN dw.DimProperty p ON p.PropertyKey=w.PropertyKey AND p.PropertyCode IN(N'E-001',N'E-002',N'E-003',N'E-004')
WHERE (p.PropertyCode=N'E-001' AND (DATEDIFF(DAY,'19000101',d.SlotDate)+DATEPART(HOUR,w.StartTime))%2=0
    OR p.PropertyCode<>N'E-001' AND (DATEDIFF(DAY,'19000101',d.SlotDate)*3+DATEPART(HOUR,w.StartTime)+w.PropertyKey)%5=0)
  AND NOT EXISTS(SELECT 1 FROM app.LeasingTourBooking b WHERE b.PropertyKey=w.PropertyKey AND b.SlotDate=d.SlotDate AND b.SlotTime=w.StartTime);

INSERT INTO app.LeasingTourBooking(PropertyKey,SlotDate,SlotTime,GivenName,Email,FollowUpCode,ConsentVersion,ConsentAtUtc,StatusCode,RescheduleCount,CreatedAtUtc,UpdatedAtUtc,PartySize,AccessNeedCode,HostName)
SELECT s.PropertyKey,s.SlotDate,s.SlotTime,l.GivenName,l.Email,N'EMAIL',N'LSG-CONSENT-1',c.Created,
  CASE WHEN s.DayOffset>=0 THEN CASE WHEN s.Rn%11=0 THEN N'CANCELLED' ELSE N'BOOKED' END
       WHEN s.Rn%10=0 THEN N'CANCELLED' WHEN s.Rn%10=1 THEN N'NO_SHOW' ELSE N'ATTENDED' END,
  CASE WHEN s.Rn%13=0 THEN 1 ELSE 0 END,c.Created,c.Created,1+s.Rn%3,CASE WHEN s.Rn%17=0 THEN N'STEP_FREE' END,
  CASE WHEN s.Rn%6=0 THEN NULL WHEN s.Rn%2=0 THEN N'Jordan (leasing team)' ELSE N'Sam (leasing team)' END
FROM @lsg_slot s
CROSS APPLY(SELECT TOP (1) x.GivenName,x.Email,x.CreatedAtUtc FROM @lsg_lead x
  WHERE x.PropertyKey=s.PropertyKey AND x.CreatedAtUtc<CAST(CASE WHEN s.SlotDate<@lsg_today THEN s.SlotDate ELSE @lsg_today END AS DATETIME2(3))
  ORDER BY CASE WHEN DATEDIFF(DAY,x.CreatedAtUtc,s.SlotDate)<=45 THEN 0 ELSE 1 END,(x.N*31+s.Rn)%101,x.N) l
CROSS APPLY(SELECT CASE WHEN DATEADD(DAY,1,l.CreatedAtUtc)<@lsg_now THEN DATEADD(DAY,1,l.CreatedAtUtc) ELSE l.CreatedAtUtc END AS Created)c;

/* Questions asked over four months; most are answered. */
INSERT INTO app.LeasingQuestion(PropertyKey,TopicCode,NoteText,GivenName,Email,FollowUpCode,ConsentVersion,ConsentAtUtc,StatusCode,CreatedAtUtc,AnsweredAtUtc)
SELECT p.PropertyKey,CHOOSE(1+n.N%9,N'FLOOR_PLANS',N'AMENITIES',N'RENT',N'AVAILABILITY',N'TOURS',N'APPLYING',N'LEASE',N'ACCESSIBILITY',N'OTHER'),NULL,
  CONCAT(N'Asker ',n.N),CONCAT(N'vd.ask.',n.N,N'@campusinsights.local'),N'EMAIL',N'LSG-CONSENT-1',x.Created,
  CASE WHEN n.N%11=0 OR (n.N*13)%120<=1 THEN N'NEW' ELSE N'ANSWERED' END,x.Created,
  CASE WHEN n.N%11=0 OR (n.N*13)%120<=1 THEN NULL ELSE DATEADD(HOUR,1+(n.N*7)%30,x.Created) END
FROM @lsg_num n JOIN @lsg_prop p ON p.Slot=n.N%8
CROSS APPLY(SELECT DATEADD(DAY,-((n.N*13)%120),DATEADD(HOUR,-2,@lsg_now)) AS Created)x
WHERE n.N<=90;

/* Applications: thirty of the leads go on to apply, five in each of six stages (1 started, 2 sent, 3 waiting on the applicant, 4 lease being prepared, 5 signed, 0 withdrawn). The accounts cannot sign in. */
DECLARE @lsg_app TABLE(Rn INT PRIMARY KEY, Stage INT NOT NULL, PropertyKey BIGINT NOT NULL, Email NVARCHAR(254) NOT NULL, GivenName NVARCHAR(80) NOT NULL, StartAtUtc DATETIME2(3) NOT NULL);
INSERT INTO @lsg_app(Rn,Stage,PropertyKey,Email,GivenName,StartAtUtc)
SELECT q.Rn,q.Rn%6,q.PropertyKey,q.Email,q.GivenName,DATEADD(DAY,2,q.CreatedAtUtc)
FROM (SELECT TOP (30) ROW_NUMBER() OVER(ORDER BY N) AS Rn,PropertyKey,Email,GivenName,CreatedAtUtc FROM @lsg_lead WHERE AgeDays BETWEEN 30 AND 200 AND N%5=0 AND StatusCode<>N'NEW' ORDER BY N) q;

INSERT INTO app.AppUser(ExternalSubject,DisplayName,EmailAddress,IsSynthetic,AccessDomainCode)
SELECT CONCAT(N'seed.lsg.prospect.',Rn),GivenName,Email,1,N'PROSPECT' FROM @lsg_app;

INSERT INTO app.LeasingProspectProfile(AppUserKey,EmailVerifiedAtUtc,FollowUpCode,ConsentVersion,ConsentAtUtc,UpdatedAtUtc)
SELECT u.AppUserKey,a.StartAtUtc,N'EMAIL',N'LSG-CONSENT-1',a.StartAtUtc,a.StartAtUtc
FROM @lsg_app a JOIN app.AppUser u ON u.ExternalSubject=CONCAT(N'seed.lsg.prospect.',a.Rn);

INSERT INTO app.LeasingHandoff(AppUserKey,PropertyKey,SourceCode,ReferenceCode,ConsentVersion,StatusCode,CreatedAtUtc,UpdatedAtUtc)
SELECT u.AppUserKey,a.PropertyKey,N'DIRECT',CONCAT(N'SIM-APP-VD',RIGHT(CONCAT(N'00000',a.Rn),5)),N'LSG-CONSENT-1',
  CASE a.Stage WHEN 1 THEN N'HANDED_OFF' WHEN 5 THEN N'LEASE_SIGNED' WHEN 0 THEN N'WITHDRAWN' ELSE N'IN_REVIEW' END,a.StartAtUtc,
  DATEADD(DAY,CASE a.Stage WHEN 1 THEN 0 WHEN 2 THEN 3 WHEN 3 THEN 6 WHEN 4 THEN 14 WHEN 5 THEN 18 ELSE 9 END,a.StartAtUtc)
FROM @lsg_app a JOIN app.AppUser u ON u.ExternalSubject=CONCAT(N'seed.lsg.prospect.',a.Rn);

INSERT INTO app.LeasingApplication(LeasingHandoffKey,AppUserKey,PropertyKey,ApplicantTypeCode,TermCode,RoomPreferenceCode,LeaseMonths,IdentityStateCode,IdentityAtUtc,SubmittedAtUtc,CreatedAtUtc,UpdatedAtUtc)
SELECT h.LeasingHandoffKey,h.AppUserKey,h.PropertyKey,
  CASE WHEN a.Stage<>1 THEN N'STUDENT' END,CASE WHEN a.Stage<>1 THEN N'FALL_2027' END,
  CASE WHEN a.Stage<>1 THEN CHOOSE(1+a.Rn%3,N'PRIVATE',N'SHARED',N'EITHER') END,CASE WHEN a.Stage<>1 THEN 12 END,
  CASE WHEN a.Stage<>1 THEN N'VERIFIED' ELSE N'NOT_STARTED' END,CASE WHEN a.Stage<>1 THEN DATEADD(DAY,1,a.StartAtUtc) END,
  CASE WHEN a.Stage<>1 THEN DATEADD(DAY,3,a.StartAtUtc) END,h.CreatedAtUtc,h.UpdatedAtUtc
FROM @lsg_app a JOIN app.AppUser u ON u.ExternalSubject=CONCAT(N'seed.lsg.prospect.',a.Rn)
JOIN app.LeasingHandoff h ON h.AppUserKey=u.AppUserKey;

INSERT INTO app.LeasingApplicationEvent(LeasingApplicationKey,StatusCode,SourceStatusText,SourceText,ObservedAtUtc)
SELECT x.LeasingApplicationKey,v.Status,v.Words,v.Source,DATEADD(DAY,v.Day,a.StartAtUtc)
FROM @lsg_app a JOIN app.AppUser u ON u.ExternalSubject=CONCAT(N'seed.lsg.prospect.',a.Rn)
JOIN app.LeasingApplication x ON x.AppUserKey=u.AppUserKey
JOIN (VALUES
 (1,N'STARTED',N'Application started',N'Campus Leasing',0),
 (2,N'SUBMITTED',N'Application sent',N'Campus Leasing',3),
 (3,N'AWAITING_THIRD_PARTY',N'Screening requested',N'Application system (simulated)',4),
 (4,N'ACTION_REQUIRED',N'A clearer document is needed',N'Property leasing team (simulated)',6),
 (5,N'SUBMITTED',N'Replacement document received',N'Campus Leasing',8),
 (6,N'AWAITING_THIRD_PARTY',N'Waiting on the guarantor',N'Application system (simulated)',9),
 (7,N'APPROVED',N'Approved',N'Application system (simulated)',12),
 (8,N'LEASE_PREPARATION',N'Lease being prepared',N'Property leasing team (simulated)',14),
 (9,N'LEASE_EXECUTED',N'Lease signed',N'Application system (simulated)',18),
 (10,N'WITHDRAWN',N'Withdrawn by the applicant',N'Campus Leasing',9)
) v(Step,Status,Words,Source,Day)
 ON a.Stage=1 AND v.Step=1 OR a.Stage=2 AND v.Step<=2 OR a.Stage=3 AND v.Step<=4 OR a.Stage=4 AND v.Step<=8 OR a.Stage=5 AND v.Step<=9 OR a.Stage=0 AND v.Step IN(1,2,10);

INSERT INTO app.LeasingApplicationMessage(LeasingApplicationKey,KindCode,FromText,TitleText,BodyText,CreatedAtUtc)
SELECT x.LeasingApplicationKey,v.Kind,v.FromText,v.Title,v.Body,DATEADD(DAY,v.Day,a.StartAtUtc)
FROM @lsg_app a JOIN app.AppUser u ON u.ExternalSubject=CONCAT(N'seed.lsg.prospect.',a.Rn)
JOIN app.LeasingApplication x ON x.AppUserKey=u.AppUserKey
JOIN (VALUES
 (1,N'REMINDER',N'Campus Leasing (automatic reminder)',N'Your application is not sent yet',N'This is a reminder, not a decision. Finish your checklist and send it.',2),
 (3,N'QUESTION',N'You',N'When will I hear back?',N'I sent everything I have. Is anything else needed from me?',5),
 (3,N'REQUEST',N'Property leasing team (simulated)',N'Please replace: Proof of enrolment',N'The copy could not be read. Send a clear copy with all the text readable.',6),
 (4,N'DECISION',N'Application system (simulated)',N'A decision is recorded',N'Your application has a decision. The property will prepare the next step.',12)
) v(MinStage,Kind,FromText,Title,Body,Day)
 ON v.MinStage=1 AND a.Stage IN(1,2,3) OR v.MinStage=3 AND a.Stage IN(3,4,5) OR v.MinStage=4 AND a.Stage IN(4,5);

INSERT INTO app.LeasingDocument(LeasingApplicationKey,RequirementCode,VersionNumber,SampleCode,ReferenceCode,StatusCode,ReasonCode,SubmittedAtUtc,ReviewedAtUtc)
SELECT x.LeasingApplicationKey,v.Requirement,v.Ver,v.Sample,CONCAT(N'SIM-DOC-VD',RIGHT(CONCAT(N'00000',a.Rn*10+v.Seq),5)),
  CASE WHEN a.Stage=2 OR a.Stage=0 THEN N'SUBMITTED' ELSE v.Status END,CASE WHEN a.Stage NOT IN(0,2) AND v.Status=N'REPLACE_REQUESTED' THEN N'UNREADABLE' END,
  DATEADD(DAY,v.Day,a.StartAtUtc),CASE WHEN a.Stage NOT IN(0,2) THEN DATEADD(DAY,v.Day+1,a.StartAtUtc) END
FROM @lsg_app a JOIN app.AppUser u ON u.ExternalSubject=CONCAT(N'seed.lsg.prospect.',a.Rn)
JOIN app.LeasingApplication x ON x.AppUserKey=u.AppUserKey
JOIN (VALUES(1,N'ENROLMENT',1,N'BLURRY_SCAN',N'REPLACE_REQUESTED',2),(2,N'ENROLMENT',2,N'CLEAR_SCAN',N'ACCEPTED',8),(3,N'HOUSING_REF',1,N'CLEAR_SCAN',N'ACCEPTED',2))v(Seq,Requirement,Ver,Sample,Status,Day)
 ON a.Stage IN(0,2) AND v.Seq IN(1,3) OR a.Stage=3 AND v.Seq IN(1,3) OR a.Stage IN(4,5);

/* The demonstration applicant's messages; the stage of that application is not changed. */
INSERT INTO app.LeasingApplicationMessage(LeasingApplicationKey,KindCode,FromText,TitleText,BodyText,CreatedAtUtc)
SELECT q.LeasingApplicationKey,v.Kind,v.FromText,v.Title,v.Body,DATEADD(DAY,-v.Ago,@lsg_now)
FROM (SELECT TOP (1) a.LeasingApplicationKey FROM app.LeasingApplication a JOIN app.AppUser u ON u.AppUserKey=a.AppUserKey WHERE u.ExternalSubject=N'demo.leasing.applicant' ORDER BY a.CreatedAtUtc DESC) q
CROSS JOIN (VALUES
 (N'QUESTION',N'You',N'Can I send a different proof?',N'My enrolment letter is new. Can I send that one instead?',18),
 (N'REMINDER',N'Campus Leasing (automatic reminder)',N'One document to replace',N'This is a reminder, not a decision. One document on your checklist needs replacing.',15),
 (N'QUESTION',N'You',N'Guarantor timing',N'When does my guarantor need to finish their part?',11),
 (N'REQUEST',N'Property leasing team (simulated)',N'Please check your room preference',N'Confirm the room and lease length you want before you send.',8),
 (N'REMINDER',N'Campus Leasing (automatic reminder)',N'Your checklist is waiting',N'This is a reminder, not a decision. Finish your checklist and send it.',4),
 (N'QUESTION',N'You',N'Move-in day',N'Is the move-in day the same for every room?',1)
) v(Kind,FromText,Title,Body,Ago);

/* Campaigns that overlap: starts from fourteen months back to two months ahead, lengths of three to nine months. */
DECLARE @lsg_campaign TABLE(N INT PRIMARY KEY, PropertyKey BIGINT NOT NULL, Code NVARCHAR(40) NOT NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL, Budget DECIMAL(19,4) NOT NULL, Months INT NOT NULL);
INSERT INTO @lsg_campaign(N,PropertyKey,Code,StartDate,EndDate,Budget,Months)
SELECT n.N,p.PropertyKey,CONCAT(N'VD-CAMPAIGN-',n.N),s.StartDate,DATEADD(DAY,-1,DATEADD(MONTH,m.Months,s.StartDate)),CAST(m.Months*(300+(n.N%5)*150) AS DECIMAL(19,4)),m.Months
FROM @lsg_num n
JOIN @lsg_prop p ON p.Slot=CHOOSE(1+n.N%4,0,3,5,7)
CROSS APPLY(SELECT DATEADD(MONTH,-14+(n.N-1)*16/23,@lsg_month) AS StartDate)s
CROSS APPLY(SELECT 3+n.N%7 AS Months)m
WHERE n.N<=24;

INSERT INTO app.LeasingCampaign(CampaignCode,CampaignName,PropertyKey,ChannelCode,TermCode,StartDate,EndDate,PlannedBudget,CreatedByUserKey,CreatedAtUtc)
SELECT Code,CONCAT(CHOOSE(1+N%8,N'Open house weekends',N'Campus fair follow-up',N'Resident referral',N'Search ads',N'Email to past enquirers',N'Study week pop-up',N'Early choice reminder',N'Neighbourhood guide'),N' ',N),
  PropertyKey,CHOOSE(1+N%5,N'PAID',N'ORGANIC',N'REFERRAL',N'UNIVERSITY',N'EMAIL'),CASE WHEN StartDate<DATEADD(MONTH,-8,@lsg_month) THEN N'FALL_2026' ELSE N'FALL_2027' END,StartDate,EndDate,Budget,@lsg_marketing,
  CASE WHEN StartDate<@lsg_today THEN DATEADD(DAY,-10,CAST(StartDate AS DATETIME2(3))) ELSE DATEADD(DAY,-3,@lsg_now) END
FROM @lsg_campaign;

INSERT INTO app.LeasingCampaignSpend(LeasingCampaignKey,MonthStartDate,SpendAmount,PlatformLeads)
SELECT c.LeasingCampaignKey,DATEADD(MONTH,k.N-1,q.StartDate),CAST(q.Budget/q.Months*(80+(q.N*7+k.N*11)%35)/100 AS DECIMAL(19,4)),4+(q.N*5+k.N*3)%29
FROM @lsg_campaign q JOIN app.LeasingCampaign c ON c.CampaignCode=q.Code
JOIN @lsg_num k ON k.N<=q.Months
WHERE DATEADD(MONTH,k.N-1,q.StartDate)<@lsg_month;

/* A third of the new leads came through one of these campaigns, one that was running when they asked. */
INSERT INTO app.LeasingLeadAttribution(LeasingLeadKey,CampaignCodeText,VariantCode,AtUtc)
SELECT x.LeasingLeadKey,q.Code,NULL,x.CreatedAtUtc
FROM @lsg_lead l JOIN app.LeasingLead x ON x.Email=l.Email AND x.PropertyKey=l.PropertyKey
CROSS APPLY(SELECT TOP (1) c.Code FROM @lsg_campaign c WHERE c.PropertyKey=l.PropertyKey AND CAST(l.CreatedAtUtc AS DATE) BETWEEN c.StartDate AND c.EndDate ORDER BY (c.N*13+l.N)%31,c.N) q
WHERE l.N%3=0;

/* ---- Campus Connect ---- */
DECLARE @lsg_juniper BIGINT=(SELECT ca.ConnectAgreementKey FROM app.ConnectAgreement ca JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ca.PartnershipAgreementKey WHERE a.AgreementCode=N'P3-JUNIPER');
DECLARE @lsg_cedar BIGINT=(SELECT ca.ConnectAgreementKey FROM app.ConnectAgreement ca JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey=ca.PartnershipAgreementKey WHERE a.AgreementCode=N'P3-CEDAR');
DECLARE @lsg_partner BIGINT=(SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.connect.director');
DECLARE @lsg_staff BIGINT=(SELECT TOP (1) AppUserKey FROM app.AppUser WHERE AccessDomainCode=N'EMPLOYEE' AND ExternalSubject LIKE N'demo.%' ORDER BY AppUserKey);
DECLARE @lsg_approver BIGINT=(SELECT TOP (1) AppUserKey FROM app.AppUser WHERE AccessDomainCode=N'EMPLOYEE' AND ExternalSubject LIKE N'demo.%' AND AppUserKey<>@lsg_staff ORDER BY AppUserKey);

/* Completed obligations, December 2025 to August 2026: three a month for P3-JUNIPER, one for P3-CEDAR. */
DECLARE @lsg_obl TABLE(AgreementCode NVARCHAR(40) NOT NULL, Code NVARCHAR(50) NOT NULL PRIMARY KEY, Name NVARCHAR(180) NOT NULL, DueDate DATE NOT NULL, Seq INT NOT NULL, Owner NVARCHAR(40) NOT NULL);
INSERT INTO @lsg_obl(AgreementCode,Code,Name,DueDate,Seq,Owner)
SELECT v.Agreement,CONCAT(v.Agreement,N'-H',RIGHT(CONCAT(N'0',m.N),2),v.Suffix),CONCAT(v.Name,N', ',DATENAME(MONTH,d.DueDate),N' ',YEAR(d.DueDate)),d.DueDate,(m.N-1)*4+v.Seq,v.Owner
FROM @lsg_num m
CROSS JOIN (VALUES(N'P3-JUNIPER',N'A',N'Monthly occupancy return',5,1,N'UNIVERSITY_PARTNERSHIP'),(N'P3-JUNIPER',N'B',N'Service level review',15,2,N'UNIVERSITY_PARTNERSHIP'),
  (N'P3-JUNIPER',N'C',N'Capital works progress note',25,3,N'DEVELOPMENT'),(N'P3-CEDAR',N'A',N'Monthly occupancy return',10,4,N'UNIVERSITY_PARTNERSHIP'))v(Agreement,Suffix,Name,DayNo,Seq,Owner)
CROSS APPLY(SELECT DATEFROMPARTS(YEAR(DATEADD(MONTH,m.N-1,'2025-12-01')),MONTH(DATEADD(MONTH,m.N-1,'2025-12-01')),v.DayNo) AS DueDate)d
WHERE m.N<=9;

INSERT INTO dw.FactPartnershipObligation(PartnershipAgreementKey,ObligationCode,ObligationName,DueDate,ObligationStatusCode,EvidenceStatusCode,InternalOwnerRoleCode)
SELECT a.PartnershipAgreementKey,o.Code,o.Name,o.DueDate,CASE WHEN o.Seq%5=0 THEN N'ACCEPTED' ELSE N'COMPLETE' END,CASE WHEN o.Seq%7=0 THEN N'ACCEPTED' ELSE N'COMPLETE' END,o.Owner
FROM @lsg_obl o JOIN dw.FactPartnershipAgreement a ON a.AgreementCode=o.AgreementCode;

/* The evidence behind the P3-JUNIPER ones; every third was first sent back. */
INSERT INTO app.ConnectEvidence(ConnectAgreementKey,ObligationCode,Title,ReferenceCode,StatusCode,ReturnReasonCode,SubmittedByUserKey,SubmittedAtUtc,ReviewedByUserKey,ReviewedAtUtc)
SELECT @lsg_juniper,o.Code,LEFT(o.Name,120),CONCAT(N'DOC-VD-',o.Seq,N'-',v.Ver),v.Status,v.Reason,@lsg_partner,DATEADD(HOUR,10,CAST(DATEADD(DAY,-v.Sent,o.DueDate) AS DATETIME2(3))),
  @lsg_staff,DATEADD(HOUR,15,CAST(DATEADD(DAY,-v.Sent+2,o.DueDate) AS DATETIME2(3)))
FROM @lsg_obl o
CROSS JOIN (VALUES(1,N'RETURNED',N'INCOMPLETE',11),(2,N'ACCEPTED',NULL,5))v(Ver,Status,Reason,Sent)
WHERE o.AgreementCode=N'P3-JUNIPER' AND (v.Ver=2 OR o.Seq%3=0);

/* Shared records: a year of done ones and open ones over the next six months. */
INSERT INTO app.ConnectRecord(ConnectAgreementKey,KindCode,ObligationCode,Title,OwnerSideCode,DueDate,NoteText,StatusCode,CreatedByUserKey,CreatedAtUtc,DoneAtUtc)
SELECT @lsg_juniper,v.Kind,NULL,CONCAT(v.Title,N', ',DATENAME(MONTH,d.At),N' ',YEAR(d.At)),v.Side,CAST(d.At AS DATE),N'Held in the partnership file.',N'DONE',@lsg_staff,DATEADD(DAY,-6,d.At),d.At
FROM @lsg_num m
CROSS JOIN (VALUES(N'MINUTES',N'Partnership meeting minutes',N'CAMPUS',3),(N'DECISION',N'Agreed actions for the month',N'CAMPUS',9),(N'REMEDIATION',N'Follow up the open items',N'PARTNER',20))v(Kind,Title,Side,Back)
CROSS APPLY(SELECT DATEADD(DAY,-(30*(m.N-1)+v.Back),@lsg_now) AS At)d
WHERE m.N<=12;

INSERT INTO app.ConnectRecord(ConnectAgreementKey,KindCode,ObligationCode,Title,OwnerSideCode,DueDate,NoteText,StatusCode,CreatedByUserKey,CreatedAtUtc,DoneAtUtc)
SELECT @lsg_juniper,CHOOSE(1+m.N%3,N'REMEDIATION',N'MINUTES',N'DECISION'),NULL,
  CONCAT(CHOOSE(1+m.N%3,N'Close the action from the last review',N'Partnership meeting to hold',N'Decision to take on the work plan'),N' ',m.N),
  CASE WHEN m.N%3=0 THEN N'PARTNER' ELSE N'CAMPUS' END,DATEADD(DAY,3+9*(m.N-1),@lsg_today),NULL,N'OPEN',@lsg_staff,DATEADD(DAY,-(1+m.N%6),@lsg_now),NULL
FROM @lsg_num m WHERE m.N<=20;

INSERT INTO app.ConnectRecord(ConnectAgreementKey,KindCode,ObligationCode,Title,OwnerSideCode,DueDate,NoteText,StatusCode,CreatedByUserKey,CreatedAtUtc,DoneAtUtc)
SELECT @lsg_cedar,CASE WHEN m.N%2=0 THEN N'MINUTES' ELSE N'DECISION' END,NULL,CONCAT(N'Joint venture check-in ',m.N),N'CAMPUS',
  DATEADD(DAY,CASE WHEN m.N<=6 THEN -30*m.N ELSE 30*(m.N-6)-12 END,@lsg_today),NULL,CASE WHEN m.N<=6 THEN N'DONE' ELSE N'OPEN' END,@lsg_staff,
  DATEADD(DAY,CASE WHEN m.N<=6 THEN -30*m.N-7 ELSE -2 END,@lsg_now),CASE WHEN m.N<=6 THEN DATEADD(DAY,-30*m.N,@lsg_now) END
FROM @lsg_num m WHERE m.N<=10;

/* Eighteen approved monthly scorecards for P3-JUNIPER, older than the two of seed 30. */
DECLARE @lsg_pkg TABLE(N INT PRIMARY KEY, AsOfDate DATE NOT NULL, Title NVARCHAR(120) NOT NULL, Leased INT NOT NULL);
INSERT INTO @lsg_pkg(N,AsOfDate,Title,Leased)
SELECT m.N,d.AsOfDate,CONCAT(N'Monthly scorecard, ',DATENAME(MONTH,d.AsOfDate),N' ',YEAR(d.AsOfDate)),404+(m.N*29)%61
FROM @lsg_num m CROSS APPLY(SELECT EOMONTH(@lsg_today,-(m.N+1)) AS AsOfDate)d WHERE m.N<=18;

INSERT INTO app.ConnectPackage(ConnectAgreementKey,Title,AsOfDate,SnapshotDate,StatusCode,CreatedByUserKey,CreatedAtUtc,SubmittedAtUtc,DecidedByUserKey,DecidedAtUtc,DecisionNote)
SELECT @lsg_juniper,q.Title,q.AsOfDate,q.AsOfDate,N'APPROVED',@lsg_staff,DATEADD(DAY,2,t.At),DATEADD(DAY,3,t.At),@lsg_approver,DATEADD(DAY,5,t.At),N'Figures match the operating snapshot.'
FROM @lsg_pkg q CROSS APPLY(SELECT CAST(q.AsOfDate AS DATETIME2(3)) AS At)t;

INSERT INTO app.ConnectPackageMeasure(ConnectPackageKey,MeasureCode,ValueNumber,HiddenReasonCode)
SELECT k.ConnectPackageKey,v.Code,v.Val,NULL
FROM @lsg_pkg q JOIN app.ConnectPackage k ON k.ConnectAgreementKey=@lsg_juniper AND k.Title=q.Title
CROSS APPLY(VALUES(N'RENTABLE_BEDS',CAST(480 AS DECIMAL(18,4))),(N'LEASED_BEDS',CAST(q.Leased AS DECIMAL(18,4))),(N'VACANT_BEDS',CAST(480-q.Leased AS DECIMAL(18,4))),
  (N'LEASED_OCCUPANCY',CAST(ROUND(q.Leased/480.0,4) AS DECIMAL(18,4))))v(Code,Val);

/* Two answered comments on each of those packages, so nothing more waits for a reply. */
INSERT INTO app.ConnectComment(ConnectPackageKey,SideCode,ReplyToCommentKey,AuthorUserKey,NoteText,CreatedAtUtc)
SELECT k.ConnectPackageKey,N'PARTNER',NULL,@lsg_partner,
  CHOOSE(1+(q.N+v.N)%4,N'What changed in leased beds against the month before?',N'Please confirm the date the snapshot was taken.',N'Can the vacant beds be discussed at the next meeting?',N'Thank you. We will use these figures in our review.'),
  DATEADD(DAY,v.Day,k.DecidedAtUtc)
FROM @lsg_pkg q JOIN app.ConnectPackage k ON k.ConnectAgreementKey=@lsg_juniper AND k.Title=q.Title
CROSS JOIN (VALUES(1,2),(2,6))v(N,Day);

INSERT INTO app.ConnectComment(ConnectPackageKey,SideCode,ReplyToCommentKey,AuthorUserKey,NoteText,CreatedAtUtc)
SELECT m.ConnectPackageKey,N'CAMPUS',m.ConnectCommentKey,@lsg_staff,N'Noted. The figures are those of the snapshot date on the package, and we can go through them at the next meeting.',DATEADD(DAY,1,m.CreatedAtUtc)
FROM @lsg_pkg q JOIN app.ConnectPackage k ON k.ConnectAgreementKey=@lsg_juniper AND k.Title=q.Title
JOIN app.ConnectComment m ON m.ConnectPackageKey=k.ConnectPackageKey AND m.SideCode=N'PARTNER';

INSERT INTO app.ConnectAccessEvent(ConnectAgreementKey,UserKey,RoleCode,KindCode,OccurredAtUtc)
SELECT @lsg_juniper,@lsg_partner,N'DIRECTOR',v.Kind,DATEADD(HOUR,v.Hrs,k.DecidedAtUtc)
FROM @lsg_pkg q JOIN app.ConnectPackage k ON k.ConnectAgreementKey=@lsg_juniper AND k.Title=q.Title
CROSS JOIN (VALUES(N'ROOM_OPENED',47),(N'COMMENT_ADDED',48))v(Kind,Hrs)
WHERE q.N>=2; /* all older than the 30-day audit window */
;
/* ---- Campus Insights work, coordination and expansion ---- */
/* Adds, on E-001, E-002, E-003, C-001, C-003, S-002 and S-003 only (the West region stays quiet, apart from company-wide cycles): cases with 5 to 12 events and their actions,
   month closes for Dec 2025 to Sep 2026 and open cycles with late and held-up steps, closed incidents and one rehearsal, day book, checks, field checks, heads-ups, announcements,
   resident notices, commentary, decision requests with votes, handovers, answers, roll-outs, owner publications and review records with history. Dates count back from the load day.
   Starting volumes are untuned. */
DECLARE @ins_today DATE = CAST(SYSUTCDATETIME() AS DATE);
DECLARE @ins_t DATETIME2(3) = CAST(@ins_today AS DATETIME2(3));
DECLARE @ins_coo BIGINT = (SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.coo');
DECLARE @ins_cfo BIGINT = (SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.cfo');
DECLARE @ins_rm BIGINT = (SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.regional.east');
DECLARE @ins_asset BIGINT = (SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.asset.east');
DECLARE @ins_legal BIGINT = (SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.legal');
DECLARE @ins_investor BIGINT = (SELECT AppUserKey FROM app.AppUser WHERE ExternalSubject=N'demo.investor');
IF @ins_coo IS NULL OR @ins_cfo IS NULL OR @ins_rm IS NULL OR @ins_asset IS NULL OR @ins_legal IS NULL OR @ins_investor IS NULL RAISERROR(N'Load seeds 01 and 60 first.',16,1);

DECLARE @ins_n TABLE(n INT NOT NULL PRIMARY KEY);
INSERT INTO @ins_n(n) SELECT TOP (400) ROW_NUMBER() OVER(ORDER BY (SELECT NULL))-1 FROM sys.all_objects;

DECLARE @ins_p TABLE(No INT NOT NULL PRIMARY KEY, Code NVARCHAR(30) NOT NULL, PropertyKey BIGINT NOT NULL, Name NVARCHAR(100) NOT NULL, Pm BIGINT NOT NULL, Fac BIGINT NOT NULL, Reg BIGINT NOT NULL);
INSERT INTO @ins_p(No,Code,PropertyKey,Name,Pm,Fac,Reg)
SELECT v.No,v.Code,p.PropertyKey,p.PropertyName,pm.AppUserKey,
  CASE WHEN v.Code IN(N'E-003',N'C-003',N'S-003') THEN f.AppUserKey ELSE ISNULL(fr.AppUserKey,f.AppUserKey) END,rg.AppUserKey
FROM (VALUES(1,N'E-001'),(2,N'E-002'),(3,N'E-003'),(4,N'C-001'),(5,N'C-003'),(6,N'S-002'),(7,N'S-003'))v(No,Code)
JOIN dw.DimProperty p ON p.PropertyCode=v.Code JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey
JOIN app.AppUser pm ON pm.ExternalSubject=N'demo.pm.'+LOWER(REPLACE(v.Code,N'-',N''))
JOIN app.AppUser f ON f.ExternalSubject=N'demo.facilities'
LEFT JOIN app.AppUser fr ON fr.ExternalSubject=N'demo.facilities.'+LOWER(r.RegionCode)
JOIN app.AppUser rg ON rg.ExternalSubject=N'demo.regional.'+LOWER(r.RegionCode);
IF (SELECT COUNT(*) FROM @ins_p)<>7 RAISERROR(N'The demonstration properties or their accounts are missing.',16,1);

/* ---- Cases ---- */
DECLARE @ins_case TABLE(No INT NOT NULL PRIMARY KEY, Prop INT NOT NULL, Template NVARCHAR(30) NOT NULL, Title NVARCHAR(160) NOT NULL, Stage INT NOT NULL, Opened INT NOT NULL, Span INT NOT NULL, Outcome NVARCHAR(16) NULL, Stake DECIMAL(19,4) NULL);
INSERT INTO @ins_case VALUES
 (1,1,N'UTILITY_SPIKE',N'Water use in building B climbed two months running',3,44,43,NULL,3200),
 (2,1,N'RENEWAL_SLIDE',N'Renewals for two-bedroom units are behind',2,30,29,NULL,9800),
 (3,1,N'SLOW_FUNNEL',N'Spring tours are not turning into applications',1,19,18,NULL,NULL),
 (4,1,N'REPEAT_REPAIR',N'Laundry room drain backs up again',5,210,38,N'FIXED',2100),
 (5,1,N'LATE_TURNS',N'Summer turn ran past the ready date',5,150,52,N'IMPROVED',NULL),
 (6,1,N'OVERRUN',N'Cleaning spend ran over in the autumn',4,61,60,NULL,6400),
 (7,5,N'LATE_TURNS',N'Painting capacity for the spring turn',2,26,25,NULL,NULL),
 (8,5,N'REPEAT_REPAIR',N'Heating calls repeat on the third floor',4,57,56,NULL,7600),
 (9,5,N'UTILITY_SPIKE',N'Electric load jumped in the corridor circuits',5,265,44,N'FIXED',4100),
 (10,5,N'OVERRUN',N'Repair spend is over budget for a third month',3,73,72,NULL,18500),
 (11,5,N'RENEWAL_SLIDE',N'Renewal answers slowed in the autumn',5,190,61,N'NO_CHANGE',NULL),
 (12,5,N'PROJECT_OVERRUN',N'Chiller design work is running over',0,9,8,NULL,22000),
 (13,2,N'SLOW_FUNNEL',N'Inquiry replies slow at weekends',4,40,39,NULL,NULL),
 (14,2,N'REPEAT_REPAIR',N'Entry door reader fails after rain',5,120,21,N'FIXED',900),
 (15,2,N'RENEWAL_SLIDE',N'Renewal offers went out late',5,300,48,N'IMPROVED',5200),
 (16,2,N'LATE_TURNS',N'Flooring backlog ahead of move-in',1,14,13,NULL,NULL),
 (17,3,N'UTILITY_SPIKE',N'Gas readings look out of step',3,37,36,NULL,2600),
 (18,3,N'OVERRUN',N'Contract landscaping billed above order',5,95,26,N'FIXED',3400),
 (19,3,N'REPEAT_REPAIR',N'Elevator stops between floors',2,22,21,NULL,8800),
 (20,3,N'SLOW_FUNNEL',N'Application drop-off after the deposit step',5,330,70,N'NOT_A_PROBLEM',NULL),
 (21,4,N'RENEWAL_SLIDE',N'Returning residents asking about price',4,52,51,NULL,6100),
 (22,4,N'REPEAT_REPAIR',N'Shower valves replaced twice',5,175,33,N'FIXED',1500),
 (23,4,N'LATE_TURNS',N'Cleaner capacity for August',0,6,5,NULL,NULL),
 (24,6,N'RENEWAL_SLIDE',N'Renewal conversion fell for a second cycle',3,68,67,NULL,24000),
 (25,6,N'SLOW_FUNNEL',N'Leads from campus events go cold',2,33,32,NULL,NULL),
 (26,6,N'OVERRUN',N'Turn costs above the estimate',5,230,55,N'IMPROVED',11200),
 (27,7,N'UTILITY_SPIKE',N'Submeter readings show a night load',4,81,80,NULL,9300),
 (28,7,N'REPEAT_REPAIR',N'Roof drain blocks after storms',5,140,29,N'FIXED',2800),
 (29,7,N'PROJECT_OVERRUN',N'Corridor works need more days',1,16,15,NULL,14000),
 (30,7,N'LATE_TURNS',N'Inspection slots filled late',5,360,41,N'IMPROVED',NULL);
DECLARE @ins_duty TABLE(Template NVARCHAR(30) NOT NULL, Duty NVARCHAR(20) NOT NULL, Label NVARCHAR(40) NOT NULL);
INSERT INTO @ins_duty VALUES(N'SLOW_FUNNEL',N'LEASING',N'Leasing'),(N'SLOW_FUNNEL',N'COMMUNITY',N'Community'),(N'LATE_TURNS',N'TURNS',N'Turns'),(N'LATE_TURNS',N'MAINTENANCE',N'Maintenance'),
 (N'OVERRUN',N'CLOSE',N'Month close and finance'),(N'OVERRUN',N'VENDOR',N'Vendors'),(N'RENEWAL_SLIDE',N'RENEWALS',N'Renewals'),(N'RENEWAL_SLIDE',N'COMMUNITY',N'Community'),
 (N'UTILITY_SPIKE',N'UTILITIES',N'Utilities'),(N'UTILITY_SPIKE',N'MAINTENANCE',N'Maintenance'),(N'PROJECT_OVERRUN',N'PROJECT',N'Projects'),(N'PROJECT_OVERRUN',N'CLOSE',N'Month close and finance'),
 (N'REPEAT_REPAIR',N'MAINTENANCE',N'Maintenance'),(N'REPEAT_REPAIR',N'VENDOR',N'Vendors');

INSERT INTO app.CaseFile(PropertyKey,Title,TemplateCode,SourceTypeCode,StageCode,LeadUserKey,StandsText,TurnUserKey,NextDate,CauseText,IsCauseUnknown,OutcomeCode,OutcomeText,StakeAmount,StakeBasisText,OpenedByUserKey,OpenedAtUtc,UpdatedAtUtc,ClosedAtUtc)
SELECT p.PropertyKey,c.Title,c.Template,N'SCRATCH',CHOOSE(c.Stage+1,N'SPOTTED',N'DIAGNOSING',N'DECIDING',N'DOING',N'CHECKING',N'CLOSED'),p.Pm,
  CHOOSE(c.Stage+1,N'Just raised. The first facts are being gathered.',N'The site team is checking what changed and when.',N'Two options are on the table and a choice is needed.',
    N'The agreed work is under way.',N'The work is done, watching whether it holds.',N'Closed with the outcome recorded.'),
  CASE WHEN c.Stage<5 THEN CASE c.No%3 WHEN 0 THEN p.Fac WHEN 1 THEN p.Pm ELSE p.Reg END END,
  CASE WHEN c.Stage<5 THEN DATEADD(DAY,(c.No%9)-2,@ins_today) END,
  CASE WHEN c.Stage>=2 AND c.No%7<>0 THEN N'The cause found on inspection is noted in the case history (synthetic).' END,
  CASE WHEN c.Stage>=2 AND c.No%7=0 THEN 1 ELSE 0 END,c.Outcome,CASE WHEN c.Stage=5 THEN N'Recorded after a period of watching.' END,
  c.Stake,CASE WHEN c.Stake IS NOT NULL THEN N'Estimate from the figures when the case was opened (synthetic)' END,p.Pm,
  DATEADD(DAY,-c.Opened,DATEADD(HOUR,10,@ins_t)),
  CASE WHEN c.Stage=5 THEN DATEADD(DAY,c.Span-c.Opened,DATEADD(HOUR,16,@ins_t)) ELSE DATEADD(DAY,-1,DATEADD(HOUR,9,@ins_t)) END,
  CASE WHEN c.Stage=5 THEN DATEADD(DAY,c.Span-c.Opened,DATEADD(HOUR,16,@ins_t)) END
FROM @ins_case c JOIN @ins_p p ON p.No=c.Prop;

DECLARE @ins_ck TABLE(No INT NOT NULL PRIMARY KEY, CaseFileKey BIGINT NOT NULL, PublicId UNIQUEIDENTIFIER NOT NULL);
INSERT INTO @ins_ck SELECT c.No,k.CaseFileKey,k.PublicId FROM @ins_case c JOIN @ins_p p ON p.No=c.Prop JOIN app.CaseFile k ON k.PropertyKey=p.PropertyKey AND k.Title=c.Title;

/* 5 events for a case just spotted, 12 for a closed one. */
INSERT INTO app.CaseEvent(CaseFileKey,KindCode,DetailText,ByUserKey,AtUtc)
SELECT k.CaseFileKey,e.Kind,e.Detail,CASE WHEN e.Ord%3=0 THEN p.Fac ELSE p.Pm END,
  DATEADD(DAY,-c.Opened,DATEADD(MINUTE,CASE WHEN e.Ord=1 THEN 600 ELSE 600+(c.Span*1440+300)*(e.Ord-1)/12 END,@ins_t))
FROM @ins_case c JOIN @ins_ck k ON k.No=c.No JOIN @ins_p p ON p.No=c.Prop
CROSS JOIN (VALUES(1,N'OPENED',N'Case opened',0),(2,N'PEOPLE',N'Added the people for the two teams',0),(3,N'STANDS',N'Where it stands: the first facts are in',0),(4,N'LINK',N'Added action',0),
  (5,N'STANDS',N'Where it stands: the site walk is done',0),(6,N'STAGE',N'Moved to diagnosing',1),(7,N'STAGE',N'Moved to deciding',2),(8,N'BLOCKER',N'Waiting on an approval',2),
  (9,N'STAGE',N'Moved to doing',3),(10,N'STANDS',N'Where it stands: the work is on the calendar',3),(11,N'STAGE',N'Moved to checking',4),(12,N'STAGE',N'Moved to closed',5))e(Ord,Kind,Detail,MinStage)
WHERE e.MinStage<=c.Stage;

INSERT INTO app.CaseParticipant(CaseFileKey,AppUserKey,DutyCode,AddedByUserKey,AddedAtUtc)
SELECT k.CaseFileKey,x.AppUserKey,MIN(d.Duty),p.Pm,DATEADD(DAY,-c.Opened,DATEADD(HOUR,11,@ins_t))
FROM @ins_case c JOIN @ins_ck k ON k.No=c.No JOIN @ins_p p ON p.No=c.Prop JOIN @ins_duty d ON d.Template=c.Template
CROSS APPLY(SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(p.PropertyKey,d.Duty,@ins_t) WHERE AppUserKey<>p.Pm ORDER BY CandidateRank) x
GROUP BY k.CaseFileKey,x.AppUserKey,p.Pm,c.Opened;

/* ---- Actions: two for each case and fourteen for each property, with their history ---- */
DECLARE @ins_act TABLE(Code NVARCHAR(50) NOT NULL PRIMARY KEY, CaseNo INT NULL, Prop INT NOT NULL, Title NVARCHAR(180) NOT NULL, Priority NVARCHAR(20) NOT NULL, Status NVARCHAR(30) NOT NULL,
  Created INT NOT NULL, Due INT NOT NULL, Done INT NULL, Kind NVARCHAR(30) NOT NULL, ByFac BIT NOT NULL);
INSERT INTO @ins_act
SELECT CONCAT(N'INS-ACT-C',c.No,N'-',v.k),c.No,c.Prop,LEFT(CONCAT(v.Verb,c.Title),180),CASE WHEN c.No%4=0 THEN N'HIGH' ELSE N'MEDIUM' END,
  CASE WHEN c.Stage=5 OR (v.k=1 AND c.Stage>=3) THEN N'COMPLETED' WHEN v.k=2 AND c.Stage=2 THEN N'BLOCKED' WHEN c.Stage>=1 THEN N'IN_PROGRESS' ELSE N'OPEN' END,
  c.Opened,c.Opened-CASE WHEN c.Stage=5 THEN c.Span/2+v.k*3 ELSE 8+v.k*9 END,
  CASE WHEN c.Stage=5 THEN c.Opened-c.Span/2-v.k*2 WHEN v.k=1 AND c.Stage>=3 THEN c.Opened/2+1 END,v.Kind,CASE WHEN v.k=2 THEN 1 ELSE 0 END
FROM @ins_case c CROSS JOIN (VALUES(1,N'Check the facts: ',N'GENERAL'),(2,N'Put right: ',N'MAINTENANCE'))v(k,Verb,Kind);

INSERT INTO @ins_act
SELECT CONCAT(N'INS-ACT-G',p.No,N'-',w.k),NULL,p.No,w.Title,CASE (p.No+w.k)%5 WHEN 0 THEN N'HIGH' WHEN 1 THEN N'LOW' WHEN 2 THEN N'CRITICAL' ELSE N'MEDIUM' END,
  CASE WHEN x.Due>14 AND (p.No+w.k)%11=0 THEN N'CANCELLED' WHEN x.Due>14 THEN N'COMPLETED' WHEN x.Due>0 AND (p.No+w.k)%3=0 THEN N'BLOCKED' WHEN x.Due>0 OR (p.No+w.k)%2=0 THEN N'IN_PROGRESS' ELSE N'OPEN' END,
  CASE WHEN x.Due+21<1 THEN 1+w.k%5 ELSE x.Due+21 END,x.Due,
  CASE WHEN x.Due>14 AND (p.No+w.k)%11<>0 THEN x.Due+CASE WHEN (p.No+w.k)%4=0 THEN -5 ELSE 2 END END,w.Kind,CASE WHEN w.k%2=0 THEN 1 ELSE 0 END
FROM @ins_p p CROSS JOIN (VALUES(1,N'Confirm summer turn vendor capacity',N'VENDOR'),(2,N'Review the renewal offer timetable',N'PRICING'),(3,N'Walk the common areas and log faults',N'MAINTENANCE'),
  (4,N'Check the utility bills against readings',N'DATA'),(5,N'Follow up on unpaid balances',N'COLLECTIONS'),(6,N'Test the after-hours phone tree',N'GENERAL'),(7,N'Order the next turn kits',N'TURN'),
  (8,N'Update the emergency contact sheet',N'GENERAL'),(9,N'Close out inspection findings',N'MAINTENANCE'),(10,N'Refresh the model unit checklist',N'TURN'),(11,N'Match vendor invoices to orders',N'VENDOR'),
  (12,N'Plan the winter break patrol cover',N'GENERAL'),(13,N'Reply to open owner questions',N'GENERAL'),(14,N'Prepare the January arrival plan',N'TURN'))w(k,Title,Kind)
CROSS APPLY(SELECT 100-w.k*9+p.No AS Due) x;

INSERT INTO app.ActionItem(ActionCode,PropertyKey,AssignedToUserKey,CreatedByUserKey,Title,Description,PriorityCode,StatusCode,DueDate,CreatedAtUtc,CompletedAtUtc)
SELECT a.Code,p.PropertyKey,CASE WHEN a.ByFac=1 THEN p.Fac ELSE p.Pm END,CASE WHEN a.CaseNo IS NULL THEN p.Reg ELSE p.Pm END,a.Title,N'Demonstration work item (synthetic).',a.Priority,a.Status,
  DATEADD(DAY,-a.Due,@ins_today),DATEADD(DAY,-a.Created,DATEADD(HOUR,9,@ins_t)),CASE WHEN a.Status=N'COMPLETED' THEN DATEADD(DAY,-a.Done,DATEADD(HOUR,15,@ins_t)) END
FROM @ins_act a JOIN @ins_p p ON p.No=a.Prop;

INSERT INTO app.ActionDetail(ActionItemKey,ActionKindCode)
SELECT i.ActionItemKey,a.Kind FROM @ins_act a JOIN app.ActionItem i ON i.ActionCode=a.Code;
INSERT INTO app.ActionParticipant(ActionItemKey,AppUserKey,ParticipantRoleCode,AddedAtUtc)
SELECT i.ActionItemKey,CASE WHEN a.ByFac=1 THEN p.Pm ELSE p.Fac END,N'HELPER',DATEADD(DAY,-a.Created,DATEADD(HOUR,10,@ins_t))
FROM @ins_act a JOIN app.ActionItem i ON i.ActionCode=a.Code JOIN @ins_p p ON p.No=a.Prop;

DECLARE @ins_item TABLE(No INT NOT NULL PRIMARY KEY, ItemText NVARCHAR(200) NOT NULL);
INSERT INTO @ins_item VALUES(1,N'Gather the figures and photos by code'),(2,N'Agree the next step with the team'),(3,N'Record the outcome');
INSERT INTO app.ActionChecklistItem(ActionItemKey,ItemText,IsDone,DoneByUserKey,DoneAtUtc)
SELECT i.ActionItemKey,t.ItemText,x.IsDone,CASE WHEN x.IsDone=1 THEN i.AssignedToUserKey END,CASE WHEN x.IsDone=1 THEN DATEADD(MINUTE,(a.Created-ISNULL(a.Done,1))*1440*(t.No+4)/10,i.CreatedAtUtc) END
FROM @ins_act a JOIN app.ActionItem i ON i.ActionCode=a.Code CROSS JOIN @ins_item t
CROSS APPLY(SELECT CAST(CASE WHEN a.Status=N'COMPLETED' OR (a.Status IN(N'IN_PROGRESS',N'BLOCKED') AND t.No=1) THEN 1 ELSE 0 END AS BIT) AS IsDone) x;

INSERT INTO app.ActionActivity(ActionItemKey,AppUserKey,ActivityCode,Detail,CreatedAtUtc)
SELECT i.ActionItemKey,i.AssignedToUserKey,e.Code,CASE e.Code WHEN N'KIND_SET' THEN a.Kind WHEN N'PARTICIPANT_ADDED' THEN N'HELPER' WHEN N'ESCALATED' THEN N'Waiting on a decision before the work can go on.' ELSE t.ItemText END,
  DATEADD(MINUTE,CASE e.Ord WHEN 1 THEN 30 WHEN 2 THEN 60 ELSE (a.Created-ISNULL(a.Done,1))*1440*e.Ord/10 END,i.CreatedAtUtc)
FROM @ins_act a JOIN app.ActionItem i ON i.ActionCode=a.Code
CROSS JOIN (VALUES(1,N'KIND_SET',0),(2,N'PARTICIPANT_ADDED',0),(3,N'CHECKLIST_ADDED',1),(4,N'CHECKLIST_ADDED',2),(5,N'CHECKLIST_ADDED',3),(6,N'CHECKLIST_DONE',1),(7,N'ESCALATED',0),(8,N'CHECKLIST_DONE',2),(9,N'CHECKLIST_DONE',3))e(Ord,Code,ItemNo)
LEFT JOIN @ins_item t ON t.No=e.ItemNo
WHERE (e.Ord<=5) OR (e.Ord=6 AND a.Status IN(N'COMPLETED',N'IN_PROGRESS',N'BLOCKED')) OR (e.Ord=7 AND a.Status=N'BLOCKED') OR (e.Ord>=8 AND a.Status=N'COMPLETED');

INSERT INTO app.CaseLink(CaseFileKey,SubjectTypeCode,SubjectPublicId,AddedByUserKey,AddedAtUtc)
SELECT k.CaseFileKey,N'ACTION',i.PublicId,p.Pm,DATEADD(DAY,-c.Opened,DATEADD(HOUR,12,@ins_t))
FROM @ins_act a JOIN @ins_case c ON c.No=a.CaseNo JOIN @ins_ck k ON k.No=c.No JOIN @ins_p p ON p.No=c.Prop JOIN app.ActionItem i ON i.ActionCode=a.Code;

/* Waiting on someone now (cases being decided or done), and cleared waits on the closed ones. */
INSERT INTO app.Blocker(ItemTypeCode,ItemPublicId,PropertyKey,KindCode,OnUserKey,NoteText,CreatedByUserKey,CreatedAtUtc,ClearedByUserKey,ClearedAtUtc)
SELECT N'CASE',k.PublicId,p.PropertyKey,CASE c.No%3 WHEN 0 THEN N'ANSWER' WHEN 1 THEN N'APPROVAL' ELSE N'OTHER' END,p.Reg,
  CASE c.No%3 WHEN 0 THEN N'An answer on the date the vendor can attend.' WHEN 1 THEN N'Approval to spend above the site limit.' ELSE N'Access to the unit at a time that suits.' END,p.Pm,
  DATEADD(DAY,-(c.Opened*2/3),DATEADD(HOUR,14,@ins_t)),CASE WHEN c.Stage=5 THEN p.Reg END,CASE WHEN c.Stage=5 THEN DATEADD(DAY,-(c.Opened*2/3)+3,DATEADD(HOUR,14,@ins_t)) END
FROM @ins_case c JOIN @ins_ck k ON k.No=c.No JOIN @ins_p p ON p.No=c.Prop WHERE c.Stage IN(2,3,5);

/* ---- Operating cycles: ten finished month closes, two finished quarters' packs, and open cycles with late and held-up steps ---- */
DECLARE @ins_step TABLE(Tpl NVARCHAR(30) NOT NULL, Pos INT NOT NULL, Code NVARCHAR(30) NOT NULL, Title NVARCHAR(100) NOT NULL, Duty NVARCHAR(20) NULL, Role NVARCHAR(40) NULL, DueDay INT NOT NULL,
  PerProperty BIT NOT NULL, Evidence NVARCHAR(30) NULL, AfterCodes NVARCHAR(300) NOT NULL, PRIMARY KEY(Tpl,Pos));
INSERT INTO @ins_step VALUES
 (N'MONTH_CLOSE',1,N'DATA',N'Data feeds are current',N'DATA',NULL,2,0,N'DATA_CURRENT',N''),
 (N'MONTH_CLOSE',2,N'CLOSE_TASKS',N'Close tasks are done',N'GENERAL',NULL,9,1,N'CLOSE_TASKS',N'DATA'),
 (N'MONTH_CLOSE',3,N'COMMENTARY',N'Write the property commentary',N'GENERAL',NULL,11,1,N'PROPERTY_COMMENTARY',N'CLOSE_TASKS'),
 (N'MONTH_CLOSE',4,N'VARIANCES',N'Explain the material variances',NULL,N'ASSET_MANAGER',12,1,N'VARIANCE_COMMENTARY',N'CLOSE_TASKS'),
 (N'MONTH_CLOSE',5,N'REGIONAL_REVIEW',N'Review the commentary',NULL,N'REGIONAL_MANAGER',15,1,N'COMMENTARY_REVIEWED',N'COMMENTARY,VARIANCES'),
 (N'MONTH_CLOSE',6,N'FINANCE_LOCK',N'Lock the commentary',NULL,N'FINANCE',17,0,N'COMMENTARY_LOCKED',N'REGIONAL_REVIEW'),
 (N'MONTH_CLOSE',7,N'ASSET_VIEW',N'Give the asset view',NULL,N'ASSET_MANAGER',19,0,NULL,N'FINANCE_LOCK'),
 (N'MONTH_CLOSE',8,N'MEETING',N'Hold the monthly review',NULL,N'COO',21,0,N'MEETING_HELD',N'ASSET_VIEW'),
 (N'LEASING_REVIEW',1,N'PACE',N'Check leasing pace and renewals',N'LEASING',NULL,2,1,NULL,N''),
 (N'LEASING_REVIEW',2,N'UPDATE',N'Write the leasing update',N'LEASING',NULL,4,1,N'LEASING_COMMENTARY',N'PACE'),
 (N'LEASING_REVIEW',3,N'EXCEPTIONS',N'Raise what the region must see',NULL,N'REGIONAL_MANAGER',6,1,NULL,N'UPDATE'),
 (N'LEASING_REVIEW',4,N'DECISIONS',N'Record the decisions',NULL,N'COO',8,0,NULL,N'EXCEPTIONS'),
 (N'PARTNER_PACK',1,N'LOCKED_MONTH',N'Lock the last month of the quarter',NULL,N'FINANCE',18,0,N'COMMENTARY_LOCKED',N''),
 (N'PARTNER_PACK',2,N'COMMENTARY',N'Write the quarter''s commentary',N'GENERAL',NULL,20,1,N'PROPERTY_COMMENTARY',N'LOCKED_MONTH'),
 (N'PARTNER_PACK',3,N'DRAFT',N'Draft the partner packs',N'PARTNER',NULL,24,0,N'PARTNER_PACK_DRAFTED',N'COMMENTARY'),
 (N'PARTNER_PACK',4,N'APPROVE',N'Second approval',NULL,N'COO',27,0,N'PARTNER_PACK_APPROVED',N'DRAFT'),
 (N'PARTNER_PACK',5,N'DELIVER',N'Deliver and record',N'PARTNER',NULL,30,0,NULL,N'APPROVE'),
 (N'BUDGET',1,N'ASSUMPTIONS',N'Publish the assumptions',NULL,N'FINANCE',-75,0,NULL,N''),
 (N'BUDGET',2,N'SUBMIT',N'Submit the property budget',N'GENERAL',NULL,-50,1,N'BUDGET_SUBMITTED',N'ASSUMPTIONS'),
 (N'BUDGET',3,N'REVIEW',N'Review the budget',NULL,N'REGIONAL_MANAGER',-35,1,NULL,N'SUBMIT'),
 (N'BUDGET',4,N'APPROVE',N'Approve the budget',NULL,N'FINANCE',-20,1,N'BUDGET_APPROVED',N'REVIEW'),
 (N'TURN_SEASON',1,N'MOVE_OUTS',N'Confirm the move-outs',N'GENERAL',NULL,-30,1,NULL,N''),
 (N'TURN_SEASON',2,N'CAPACITY',N'Book vendor capacity',N'VENDOR',NULL,-25,1,NULL,N'MOVE_OUTS'),
 (N'TURN_SEASON',3,N'ORDERS',N'Place the orders',N'MAINTENANCE',NULL,-20,1,NULL,N'CAPACITY'),
 (N'TURN_SEASON',4,N'TURNS',N'Turn the units',N'TURNS',NULL,-3,1,N'TURNS_READY',N'ORDERS'),
 (N'TURN_SEASON',5,N'INSPECT',N'Inspect',N'MAINTENANCE',NULL,-2,1,NULL,N'TURNS'),
 (N'TURN_SEASON',6,N'SIGN_OFF',N'Sign off move-in',N'GENERAL',NULL,0,1,NULL,N'INSPECT'),
 (N'RENEWAL_CAMPAIGN',1,N'PRICING',N'Propose renewal pricing',N'RENEWALS',NULL,0,1,NULL,N''),
 (N'RENEWAL_CAMPAIGN',2,N'APPROVAL',N'Approve the pricing',NULL,N'REGIONAL_MANAGER',7,1,N'RATE_APPROVED',N'PRICING'),
 (N'RENEWAL_CAMPAIGN',3,N'OFFERS',N'Send the offers',N'RENEWALS',NULL,12,1,NULL,N'APPROVAL'),
 (N'RENEWAL_CAMPAIGN',4,N'FOLLOW_UP',N'Follow up',N'RENEWALS',NULL,26,1,NULL,N'OFFERS'),
 (N'RENEWAL_CAMPAIGN',5,N'REVIEW',N'Review the campaign',NULL,N'COO',35,0,NULL,N'FOLLOW_UP');

DECLARE @ins_cyc TABLE(Tpl NVARCHAR(30) NOT NULL, Period DATE NOT NULL, BaseDate DATE NOT NULL, Started DATE NOT NULL, Finished DATE NULL, Seed INT NOT NULL);
INSERT INTO @ins_cyc
SELECT N'MONTH_CLOSE',m.Period,EOMONTH(m.Period),DATEADD(DAY,1,EOMONTH(m.Period)),DATEADD(DAY,22,EOMONTH(m.Period)),n.n
FROM @ins_n n CROSS APPLY(SELECT DATEADD(MONTH,n.n,CONVERT(DATE,'20251201')) AS Period) m WHERE n.n<10;
INSERT INTO @ins_cyc VALUES
 (N'PARTNER_PACK','20260401','20260630','20260701','20260731',1),(N'PARTNER_PACK','20260701','20260930','20261001','20261029',2),
 (N'LEASING_REVIEW','20260901','20260930','20261001','20261012',1),(N'LEASING_REVIEW','20261001','20261031','20261101','20261111',2),(N'LEASING_REVIEW','20261101','20261130','20261201',NULL,3),
 (N'RENEWAL_CAMPAIGN','20260901','20260901','20260828','20261008',1),(N'RENEWAL_CAMPAIGN','20261101','20261101','20261028',NULL,2),
 (N'BUDGET','20270101','20270101','20261005',NULL,1),(N'TURN_SEASON','20270101','20270101','20261125',NULL,2);

DECLARE @ins_newcyc TABLE(Tpl NVARCHAR(30) NOT NULL, Period DATE NOT NULL);
INSERT INTO app.Cycle(TemplateCode,PeriodStartDate,StartedByUserKey,StartedAtUtc,CompletedAtUtc)
OUTPUT inserted.TemplateCode,inserted.PeriodStartDate INTO @ins_newcyc
SELECT c.Tpl,c.Period,CASE WHEN c.Tpl IN(N'MONTH_CLOSE',N'BUDGET') THEN @ins_cfo ELSE @ins_coo END,DATEADD(HOUR,9,CAST(c.Started AS DATETIME2(3))),DATEADD(HOUR,16,CAST(c.Finished AS DATETIME2(3)))
FROM @ins_cyc c WHERE NOT EXISTS(SELECT 1 FROM app.Cycle x WHERE x.TemplateCode=c.Tpl AND x.PeriodStartDate=c.Period);

/* In an open cycle each property has reached a different point; every fifth property is through all its own steps. */
INSERT INTO app.CycleStep(CycleKey,StepCode,Title,PropertyKey,DutyCode,RoleCode,OwnerUserKey,DueDate,EvidenceCode,AfterCodes,Position,StateCode,OpenedAtUtc,CompletedAtUtc,CompletedByUserKey,OverdueToldAtUtc)
SELECT k.CycleKey,s.Code,s.Title,p.PropertyKey,s.Duty,s.Role,o.OwnerKey,d.Due,s.Evidence,s.AfterCodes,s.Pos,st.State,
  CASE WHEN st.State<>N'WAITING' THEN k.StartedAtUtc END,
  CASE WHEN st.State=N'DONE' THEN CASE WHEN done.At<k.StartedAtUtc THEN DATEADD(HOUR,6,k.StartedAtUtc) ELSE done.At END END,
  CASE WHEN st.State=N'DONE' THEN o.OwnerKey END,
  CASE WHEN st.State=N'OPEN' AND d.Due<@ins_today THEN DATEADD(DAY,-1,DATEADD(HOUR,7,@ins_t)) END
FROM @ins_newcyc nc JOIN @ins_cyc c ON c.Tpl=nc.Tpl AND c.Period=nc.Period
JOIN app.Cycle k ON k.TemplateCode=c.Tpl AND k.PeriodStartDate=c.Period
JOIN @ins_step s ON s.Tpl=c.Tpl
LEFT JOIN dw.DimProperty p ON s.PerProperty=1
CROSS APPLY(SELECT DATEADD(DAY,s.DueDay,c.BaseDate) AS Due) d
CROSS APPLY(SELECT (SELECT COUNT(*) FROM @ins_step x WHERE x.Tpl=s.Tpl AND x.PerProperty=1) AS Cnt,(SELECT COUNT(*) FROM @ins_step x WHERE x.Tpl=s.Tpl AND x.PerProperty=1 AND x.Pos<s.Pos) AS Rk,
  (SELECT MIN(x.Pos) FROM @ins_step x WHERE x.Tpl=s.Tpl AND x.PerProperty=1) AS FirstOwn) m
CROSS APPLY(SELECT CASE WHEN p.PropertyKey IS NULL THEN 0 WHEN (p.PropertyKey+c.Seed)%5=0 THEN m.Cnt ELSE (p.PropertyKey+c.Seed)%m.Cnt END AS Reached) pr
CROSS APPLY(SELECT CASE WHEN c.Finished IS NOT NULL THEN N'DONE'
    WHEN s.PerProperty=0 THEN CASE WHEN s.Pos<m.FirstOwn THEN N'DONE' ELSE N'WAITING' END
    WHEN m.Rk<pr.Reached THEN N'DONE' WHEN m.Rk=pr.Reached THEN N'OPEN' ELSE N'WAITING' END AS State) st
CROSS APPLY(SELECT DATEADD(HOUR,10+ABS(CHECKSUM(s.Code,ISNULL(p.PropertyKey,0)))%7,CAST(CASE WHEN d.Due>=DATEADD(DAY,-1,@ins_today) THEN DATEADD(DAY,-2,@ins_today)
    WHEN c.Finished IS NOT NULL AND ABS(CHECKSUM(s.Code,ISNULL(p.PropertyKey,0),c.Seed))%9=0 THEN DATEADD(DAY,1,d.Due) ELSE DATEADD(DAY,-1,d.Due) END AS DATETIME2(3))) AS At) done
OUTER APPLY(SELECT CASE
    WHEN s.Duty IS NOT NULL AND p.PropertyKey IS NOT NULL THEN (SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(p.PropertyKey,s.Duty,k.StartedAtUtc) ORDER BY CandidateRank)
    WHEN s.Duty IS NOT NULL THEN (SELECT TOP(1) PrimaryUserKey FROM app.Responsibility WHERE DutyCode=s.Duty AND ScopeTypeCode=N'ORGANIZATION' ORDER BY ResponsibilityKey)
    ELSE (SELECT TOP(1) u.AppUserKey FROM app.AppUser u JOIN app.UserRole ur ON ur.AppUserKey=u.AppUserKey JOIN app.Role r ON r.RoleKey=ur.RoleKey
          WHERE r.RoleCode=s.Role AND u.UserStatusCode=N'ACTIVE' AND (p.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey,k.StartedAtUtc) WHERE PropertyKey=p.PropertyKey))
          ORDER BY u.AppUserKey) END AS OwnerKey) o;

/* Commentary for the months before the October close: locked. */
INSERT INTO app.Commentary(LevelCode,PropertyKey,PeriodStartDate,SubjectCode,WhatText,WhyText,DoingText,StatusCode,AuthorUserKey,UpdatedAtUtc,SubmittedAtUtc,ReviewedByUserKey,ReviewedAtUtc,LockedByUserKey,LockedAtUtc)
SELECT N'PROPERTY',p.PropertyKey,m.Period,N'OVERALL',
  CHOOSE(1+(n.n+p.No)%4,N'Occupancy held close to plan for the month.',N'Leasing moved ahead of the same month a year ago.',N'Repair spend ran above plan.',N'Collections closed the month on time.'),
  CHOOSE(1+(n.n+p.No)%4,N'Few early move-outs.',N'Tour evenings filled.',N'Two plumbing calls needed outside help.',N'Reminders went out in the first week.'),
  N'The site team reviews it at the next monthly meeting.',N'LOCKED',p.Pm,x.At,x.At,p.Reg,DATEADD(DAY,2,x.At),@ins_cfo,DATEADD(DAY,4,x.At)
FROM @ins_n n CROSS JOIN @ins_p p
CROSS APPLY(SELECT DATEADD(MONTH,n.n,CONVERT(DATE,'20251201')) AS Period) m
CROSS APPLY(SELECT DATEADD(HOUR,15,CAST(DATEADD(DAY,10,EOMONTH(m.Period)) AS DATETIME2(3))) AS At) x
WHERE n.n<10 AND p.No IN(1,2,5,7) AND NOT EXISTS(SELECT 1 FROM app.Commentary y WHERE y.PropertyKey=p.PropertyKey AND y.PeriodStartDate=m.Period AND y.SubjectCode=N'OVERALL');

/* ---- Incidents: all closed, including one rehearsal ---- */
DECLARE @ins_inc TABLE(No INT NOT NULL PRIMARY KEY, Prop INT NOT NULL, TypeCode NVARCHAR(12) NOT NULL, Severity NVARCHAR(10) NOT NULL, Title NVARCHAR(80) NOT NULL, Ago INT NOT NULL);
INSERT INTO @ins_inc VALUES
 (1,1,N'POWER',N'MINOR',N'Rehearsal: winter power cut drill',24),(2,1,N'HEAT',N'MINOR',N'Cooling plant stopped during a hot week',160),(3,1,N'OUTAGE',N'SERIOUS',N'Water main shut by the utility',330),
 (4,5,N'WINTER',N'SERIOUS',N'Frozen pipe in the east stairwell',20),(5,5,N'FIRE',N'CRITICAL',N'Small kitchen fire on the fourth floor',210),(6,5,N'LEAK',N'MINOR',N'Roof leak above two units',430),
 (7,2,N'STORM',N'SERIOUS',N'Summer storm brought down a tree',140),(8,3,N'POWER',N'MINOR',N'Corridor power cut for an evening',75),(9,4,N'FLOOD',N'SERIOUS',N'Ground floor water after heavy rain',260),
 (10,6,N'OUTAGE',N'MINOR',N'Internet provider outage across the site',48),(11,7,N'HEAT',N'MINOR',N'Heating stuck on in one wing',395),(12,7,N'OTHER',N'MINOR',N'Gas smell reported and cleared',97);
INSERT INTO app.Incident(TypeCode,SeverityCode,Title,StateCode,DeclaredByUserKey,DeclaredAtUtc,StoodDownAtUtc,ClosedAtUtc,StatusText,StatusStateCode,StatusByUserKey,StatusApprovedByUserKey,StatusAtUtc)
SELECT i.TypeCode,i.Severity,i.Title,N'CLOSED',p.Pm,x.At,DATEADD(HOUR,20,x.At),DATEADD(DAY,4,x.At),N'The building is back to normal. Thank you for your patience.',N'APPROVED',p.Reg,p.Pm,DATEADD(HOUR,19,x.At)
FROM @ins_inc i JOIN @ins_p p ON p.No=i.Prop CROSS APPLY(SELECT DATEADD(DAY,-i.Ago,DATEADD(HOUR,8+i.No%9,@ins_t)) AS At) x;
DECLARE @ins_ik TABLE(No INT NOT NULL PRIMARY KEY, IncidentKey BIGINT NOT NULL, At DATETIME2(3) NOT NULL, Prop INT NOT NULL);
INSERT INTO @ins_ik SELECT i.No,k.IncidentKey,k.DeclaredAtUtc,i.Prop FROM @ins_inc i JOIN app.Incident k ON k.Title=i.Title;
INSERT INTO app.IncidentProperty(IncidentKey,PropertyKey) SELECT k.IncidentKey,p.PropertyKey FROM @ins_ik k JOIN @ins_p p ON p.No=k.Prop;
INSERT INTO app.IncidentRole(IncidentKey,RoleCode,AppUserKey,SinceUtc)
SELECT k.IncidentKey,r.Code,CASE r.Code WHEN N'LEAD' THEN p.Pm WHEN N'OPERATIONS' THEN p.Fac WHEN N'COMMUNICATIONS' THEN p.Reg ELSE p.Pm END,k.At
FROM @ins_ik k JOIN @ins_p p ON p.No=k.Prop CROSS JOIN (VALUES(N'LEAD'),(N'OPERATIONS'),(N'COMMUNICATIONS'),(N'RECORDS'))r(Code);
INSERT INTO app.IncidentTask(IncidentKey,PhaseCode,RoleCode,Title,CreatedAtUtc,DueDate,DoneByUserKey,DoneAtUtc)
SELECT k.IncidentKey,t.Phase,t.Role,t.Title,k.At,CASE WHEN t.Phase=N'AFTER' THEN CAST(DATEADD(DAY,14,k.At) AS DATE) END,CASE WHEN t.Role=N'OPERATIONS' THEN p.Fac ELSE p.Pm END,DATEADD(HOUR,t.Hours,k.At)
FROM @ins_ik k JOIN @ins_p p ON p.No=k.Prop
CROSS JOIN (VALUES(N'DURING',N'OPERATIONS',N'Make the affected area safe',1),(N'DURING',N'OPERATIONS',N'List affected units',3),(N'DURING',N'COMMUNICATIONS',N'Write the status line and have it approved',2),
  (N'DURING',N'RECORDS',N'Keep the log and note what was damaged',6),(N'AFTER',N'RECORDS',N'File the follow-up and check vendor contacts',110))t(Phase,Role,Title,Hours);
INSERT INTO app.IncidentLogEntry(IncidentKey,KindCode,BodyText,ByUserKey,AtUtc)
SELECT k.IncidentKey,e.Kind,CASE WHEN e.Kind=N'DECLARED' THEN i.Title ELSE e.Body END,CASE WHEN e.Kind IN(N'TASK',N'NOTE') THEN p.Fac ELSE p.Pm END,DATEADD(MINUTE,e.Mins,k.At)
FROM @ins_ik k JOIN @ins_inc i ON i.No=k.No JOIN @ins_p p ON p.No=k.Prop
CROSS JOIN (VALUES(N'DECLARED',N'',0),(N'ROLE',N'Roles were taken by the duty team',10),(N'TASK',N'Done: Make the affected area safe',60),(N'REPORT',N'Situation report 1 was filed',90),
  (N'STATUS',N'The status line was approved',130),(N'NOTE',N'The vendor arrived and started work',210),(N'TASK',N'Done: List affected units',240),(N'REPORT',N'Situation report 2 was filed',600),
  (N'STOOD_DOWN',N'The incident was stood down',1200),(N'REVIEW',N'The review was recorded and the incident closed',5760))e(Kind,Body,Mins);
INSERT INTO app.SituationReport(IncidentKey,ReportNumber,HappeningText,DoingText,NextText,ByUserKey,AtUtc)
SELECT k.IncidentKey,r.No,r.Happening,r.Doing,r.Nxt,p.Pm,DATEADD(MINUTE,r.Mins,k.At)
FROM @ins_ik k JOIN @ins_p p ON p.No=k.Prop
CROSS JOIN (VALUES(1,N'The problem is confirmed and limited to part of the building.',N'The area is made safe and the vendor is called.',N'Another report when the vendor has looked.',90),
  (2,N'The cause is found and service is coming back.',N'Affected units are being checked one by one.',N'Stand down once the checks are done.',600))r(No,Happening,Doing,Nxt,Mins);
INSERT INTO app.IncidentCheck(IncidentKey,AppUserKey,AskedAtUtc,AnsweredAtUtc)
SELECT k.IncidentKey,u.UserKey,k.At,DATEADD(MINUTE,u.Mins,k.At)
FROM @ins_ik k JOIN @ins_p p ON p.No=k.Prop CROSS APPLY(VALUES(p.Pm,6),(p.Fac,11),(p.Reg,25))u(UserKey,Mins);
INSERT INTO app.IncidentReview(IncidentKey,WentWellText,ToChangeText,PlaybookText,ByUserKey,AtUtc)
SELECT k.IncidentKey,N'Roles were taken quickly and the log was kept.',N'The first notice to staff could have gone sooner.',N'Keep a ready draft of the first notice for this kind of event.',p.Pm,DATEADD(DAY,4,k.At)
FROM @ins_ik k JOIN @ins_p p ON p.No=k.Prop;

/* ---- Day book, from about eleven weeks back to two weeks ahead ---- */
INSERT INTO app.DayEntry(PropertyKey,TypeCode,DutyCode,UnitCode,BodyText,DueDate,ByUserKey,CreatedAtUtc,AcknowledgedByUserKey,AcknowledgedAtUtc,DoneByUserKey,DoneAtUtc)
SELECT p.PropertyKey,t.TypeCode,t.Duty,CASE WHEN t.TypeCode=N'PROMISE' THEN CONCAT(CHAR(65+n.n%3),N'-',200+(n.n*7+p.No)%30) END,t.Body,d.Due,p.Pm,c.At,
  CASE WHEN t.TypeCode=N'HANDOVER' AND d.Due<@ins_today THEN p.Fac END,CASE WHEN t.TypeCode=N'HANDOVER' AND d.Due<@ins_today THEN DATEADD(HOUR,3,c.At) END,
  CASE WHEN d.Due<@ins_today AND (n.n+p.No)%13<>0 THEN p.Fac END,CASE WHEN d.Due<@ins_today AND (n.n+p.No)%13<>0 THEN DATEADD(HOUR,16,CAST(d.Due AS DATETIME2(3))) END
FROM @ins_p p JOIN @ins_n n ON n.n<36
JOIN (VALUES(0,N'PROMISE',N'MAINTENANCE',N'Told the unit the heater is looked at before the afternoon.'),(1,N'HANDOVER',N'FRONT_DESK',N'Parcels are waiting behind the desk.'),
  (2,N'NOTE',N'MAINTENANCE',N'Laundry dryer two is slow, a part is on order.'),(3,N'PROMISE',N'MAINTENANCE',N'Said the window latch is fixed this week.'),
  (4,N'NOTE',N'COMMUNITY',N'Common room is booked for the study evening.'),(5,N'HANDOVER',N'MAINTENANCE',N'The loading door sticks in the cold, lift and push.'),
  (6,N'NOTE',N'LEASING',N'Two walk-in visitors asked about spring rooms.'),(7,N'PROMISE',N'FRONT_DESK',N'A replacement fob is ready at the desk.'),
  (8,N'NOTE',N'FRONT_DESK',N'Spare keys counted and signed for.'),(9,N'HANDOVER',N'COMMUNITY',N'Quiet hours reminder to post on floor two.'))t(No,TypeCode,Duty,Body) ON t.No=(n.n+p.No*3)%10
CROSS APPLY(SELECT DATEADD(DAY,n.n*5/2-73,@ins_today) AS Due) d
CROSS APPLY(SELECT DATEADD(HOUR,9+n.n%8,CAST(CASE WHEN d.Due>@ins_today THEN DATEADD(DAY,-1,@ins_today) ELSE DATEADD(DAY,-1,d.Due) END AS DATETIME2(3))) AS At) c;

DECLARE @ins_chk TABLE(Title NVARCHAR(120) NOT NULL, Cadence NVARCHAR(8) NOT NULL, Duty NVARCHAR(20) NOT NULL);
INSERT INTO @ins_chk VALUES(N'Check the parcel shelf and log what waits',N'DAILY',N'FRONT_DESK'),(N'Look over stairwell and exit lights',N'DAILY',N'MAINTENANCE'),(N'Review the week''s move-ins and keys',N'WEEKLY',N'FRONT_DESK');
INSERT INTO app.Checklist(PropertyKey,Title,CadenceCode,DutyCode,StartDate,AddedByUserKey)
SELECT p.PropertyKey,c.Title,c.Cadence,c.Duty,DATEADD(DAY,-90,@ins_today),p.Pm FROM @ins_p p CROSS JOIN @ins_chk c
WHERE NOT EXISTS(SELECT 1 FROM app.Checklist k WHERE k.PropertyKey=p.PropertyKey AND k.Title=c.Title);
INSERT INTO app.ChecklistTick(ChecklistKey,PeriodDate,ByUserKey,AtUtc)
SELECT k.ChecklistKey,d.Period,p.Pm,DATEADD(HOUR,17,CAST(d.Period AS DATETIME2(3)))
FROM @ins_p p JOIN app.Checklist k ON k.PropertyKey=p.PropertyKey JOIN @ins_chk c ON c.Title=k.Title
JOIN @ins_n n ON n.n>=1 AND ((c.Cadence=N'DAILY' AND n.n<=75) OR (c.Cadence=N'WEEKLY' AND n.n<=12))
CROSS APPLY(SELECT CASE WHEN c.Cadence=N'DAILY' THEN DATEADD(DAY,-n.n,@ins_today) ELSE DATEADD(DAY,-n.n*7-DATEDIFF(DAY,'20000103',@ins_today)%7,@ins_today) END AS Period) d
WHERE (n.n+p.No*5)%11<>0;

/* ---- Field checks by unit code ---- */
DECLARE @ins_fc TABLE(Kind NVARCHAR(12) NOT NULL, Item NVARCHAR(20) NOT NULL);
INSERT INTO @ins_fc SELECT k.Kind,i.Item FROM (VALUES(N'MOVE_OUT'),(N'MOVE_IN'))k(Kind)
  CROSS JOIN (VALUES(N'ENTRY_DOOR'),(N'WALLS'),(N'FLOOR'),(N'BED'),(N'DESK_CHAIR'),(N'KITCHEN'),(N'BATHROOM'),(N'SMOKE_ALARM'))i(Item);
INSERT INTO @ins_fc VALUES(N'INSPECTION',N'SMOKE_ALARM'),(N'INSPECTION',N'EXTINGUISHER'),(N'INSPECTION',N'WINDOWS'),(N'INSPECTION',N'ELECTRICAL'),(N'INSPECTION',N'PLUMBING'),(N'INSPECTION',N'HEATING'),
 (N'PEST',N'KITCHEN'),(N'PEST',N'BATHROOM'),(N'PEST',N'BEDROOMS'),(N'PEST',N'ENTRY'),(N'PEST',N'BINS'),(N'WATER',N'KITCHEN_SINK'),(N'WATER',N'BATHROOM_SINK'),(N'WATER',N'SHOWER'),(N'WATER',N'TOILET'),(N'WATER',N'CEILINGS');
DECLARE @ins_newfc TABLE(FieldCheckKey BIGINT NOT NULL, Kind NVARCHAR(12) NOT NULL);
INSERT INTO app.FieldCheck(PropertyKey,UnitKey,KindCode,ByUserKey,BusinessDate,CreatedAtUtc)
OUTPUT inserted.FieldCheckKey,inserted.KindCode INTO @ins_newfc
SELECT p.PropertyKey,u.UnitKey,CHOOSE(1+(n.n+p.No)%5,N'MOVE_OUT',N'INSPECTION',N'WATER',N'PEST',N'MOVE_IN'),p.Fac,d.Day,DATEADD(HOUR,14,CAST(d.Day AS DATETIME2(3)))
FROM @ins_p p JOIN @ins_n n ON n.n<30
CROSS APPLY(SELECT DATEADD(DAY,-(n.n*4+1+p.No%3),@ins_today) AS Day) d
JOIN (SELECT x.PropertyKey,x.UnitKey,ROW_NUMBER() OVER(PARTITION BY x.PropertyKey ORDER BY x.UnitCode)-1 AS Rn FROM dw.DimUnit x) u ON u.PropertyKey=p.PropertyKey AND u.Rn=n.n
WHERE p.No IN(1,2,5,7);
INSERT INTO app.FieldCheckItem(FieldCheckKey,ItemCode,ConditionCode)
SELECT f.FieldCheckKey,c.Item,
  CASE WHEN (f.FieldCheckKey+LEN(c.Item))%9=0 THEN CASE WHEN f.Kind IN(N'PEST',N'WATER') THEN N'SIGNS' ELSE N'WORN' END
       WHEN (f.FieldCheckKey+LEN(c.Item)*3)%31=0 THEN CASE WHEN f.Kind IN(N'PEST',N'WATER') THEN N'ACTIVE' ELSE N'DAMAGED' END
       WHEN f.Kind IN(N'PEST',N'WATER') THEN N'CLEAR' ELSE N'GOOD' END
FROM @ins_newfc f JOIN @ins_fc c ON c.Kind=f.Kind;

/* ---- Heads-ups: a year of them, the older ones closed with what happened ---- */
INSERT INTO app.HeadsUp(PropertyKey,DutyCode,NoteText,ExpectedDate,RaisedByUserKey,RaisedAtUtc,OwnerUserKey,OutcomeCode,ClosedByUserKey,ClosedAtUtc)
SELECT p.PropertyKey,t.Duty,t.Note,d.Expected,p.Pm,DATEADD(DAY,-r.Ago,DATEADD(HOUR,11,@ins_t)),CASE WHEN t.Duty=N'MAINTENANCE' THEN p.Fac ELSE p.Pm END,
  CASE WHEN d.Expected<DATEADD(DAY,-2,@ins_today) THEN CHOOSE(1+(n.n+p.No)%3,N'PREVENTED',N'HAPPENED',N'DID_NOT_HAPPEN') END,
  CASE WHEN d.Expected<DATEADD(DAY,-2,@ins_today) THEN p.Pm END,CASE WHEN d.Expected<DATEADD(DAY,-2,@ins_today) THEN DATEADD(HOUR,12,CAST(DATEADD(DAY,1,d.Expected) AS DATETIME2(3))) END
FROM @ins_p p JOIN @ins_n n ON n.n<8
JOIN (VALUES(0,N'MAINTENANCE',N'A hard freeze is forecast, exposed pipes may need attention.'),(1,N'FRONT_DESK',N'Many arrivals may land outside office hours.'),
  (2,N'MAINTENANCE',N'The boiler service is due and parts are slow.'),(3,N'LEASING',N'A nearby property is opening new beds this month.'),
  (4,N'TURNS',N'The cleaning firm may be short in the changeover week.'),(5,N'MAINTENANCE',N'Heavy rain may test the roof drains.'),
  (6,N'COMMUNITY',N'Exam week: expect noise questions.'),(7,N'VENDOR',N'The elevator contract ends soon.'))t(No,Duty,Note) ON t.No=(n.n+p.No)%8
CROSS APPLY(SELECT n.n*40+4+p.No AS Ago) r
CROSS APPLY(SELECT DATEADD(DAY,12+(n.n+p.No)%10-r.Ago,@ins_today) AS Expected) d;

/* ---- Staff announcements and who confirmed ---- */
DECLARE @ins_ann TABLE(No INT NOT NULL PRIMARY KEY, Prop INT NULL, Title NVARCHAR(80) NOT NULL, Ago INT NOT NULL, State NVARCHAR(10) NOT NULL);
INSERT INTO @ins_ann VALUES
 (1,NULL,N'Holiday cover rota is posted',12,N'PUBLISHED'),(2,NULL,N'Updated incident contact list',45,N'PUBLISHED'),(3,NULL,N'Fee schedule refresh for spring',78,N'PUBLISHED'),
 (4,NULL,N'Month close dates for the new quarter',110,N'PUBLISHED'),(5,NULL,N'Parcel handling reminder',170,N'PUBLISHED'),(6,NULL,N'Summer turn kickoff dates',240,N'PUBLISHED'),
 (7,1,N'Loading door repair this week',6,N'PUBLISHED'),(8,1,N'New key sign-out sheet at Harborstone',34,N'PUBLISHED'),(9,5,N'Boiler works on two mornings',9,N'PUBLISHED'),
 (10,5,N'Corridor painting schedule',58,N'PUBLISHED'),(11,2,N'Gate code process has changed',27,N'PUBLISHED'),(12,3,N'Elevator inspection day',19,N'PUBLISHED'),
 (13,4,N'Winter walk-through plan',15,N'PUBLISHED'),(14,6,N'Tour route moved while works run',41,N'PUBLISHED'),(15,7,N'Submeter readings on Fridays',66,N'PUBLISHED'),
 (16,NULL,N'Draft note about the parking rules',3,N'RETURNED'),(17,5,N'Old laundry hours notice',130,N'WITHDRAWN'),(18,NULL,N'Spring training sign-up',4,N'PENDING');
INSERT INTO app.Announcement(AudienceCode,ScopeTypeCode,PropertyKey,Title,BodyText,EffectiveDate,ExpiryDate,NeedsConfirm,StateCode,ByUserKey,CreatedAtUtc,DecidedByUserKey,DecidedAtUtc)
SELECT N'STAFF',CASE WHEN a.Prop IS NULL THEN N'COMPANY' ELSE N'PROPERTY' END,p.PropertyKey,a.Title,CONCAT(a.Title,N'. Please read the details and confirm once you have.'),
  DATEADD(DAY,-a.Ago,@ins_today),DATEADD(DAY,45-a.Ago,@ins_today),1,a.State,ISNULL(p.Pm,@ins_coo),DATEADD(DAY,-a.Ago,DATEADD(HOUR,9,@ins_t)),
  CASE WHEN a.State IN(N'PUBLISHED',N'RETURNED') THEN CASE WHEN a.Prop IS NULL THEN @ins_cfo ELSE p.Reg END END,
  CASE WHEN a.State IN(N'PUBLISHED',N'RETURNED') THEN DATEADD(DAY,-a.Ago,DATEADD(HOUR,11,@ins_t)) END
FROM @ins_ann a LEFT JOIN @ins_p p ON p.No=a.Prop;
INSERT INTO app.Acknowledgement(AnnouncementKey,AppUserKey,PropertyKey,AskedAtUtc,ConfirmedAtUtc)
SELECT n.AnnouncementKey,u.UserKey,n.PropertyKey,n.DecidedAtUtc,CASE WHEN (a.No+u.Seq)%4<>0 AND a.Ago>2 THEN DATEADD(HOUR,4+u.Seq,n.DecidedAtUtc) END
FROM @ins_ann a JOIN app.Announcement n ON n.Title=a.Title
JOIN (SELECT v.Prop,x.UserKey,x.Seq FROM (SELECT p.No AS Prop,p.Pm,p.Fac,p.Reg FROM @ins_p p) v CROSS APPLY(VALUES(v.Pm,1),(v.Fac,2),(v.Reg,3))x(UserKey,Seq)
      UNION ALL SELECT 0,p.Pm,p.No FROM @ins_p p UNION ALL SELECT 0,@ins_cfo,8) u ON u.Prop=ISNULL(a.Prop,0)
WHERE a.State=N'PUBLISHED' AND u.UserKey<>n.ByUserKey;

/* ---- Resident notices (not at E-001, where the demonstration residents live) ---- */
INSERT INTO app.ResidentNotice(PropertyKey,TemplateCode,AudienceKind,TitleText,BodyText,StateCode,ByUserKey,CreatedAtUtc,DecidedByUserKey,DecidedAtUtc,SentCount)
SELECT p.PropertyKey,t.Template,N'PROPERTY',t.Title,t.Body,s.State,p.Pm,DATEADD(DAY,-d.Ago,DATEADD(HOUR,10,@ins_t)),
  CASE WHEN s.State IN(N'PUBLISHED',N'RETURNED') THEN p.Reg END,CASE WHEN s.State IN(N'PUBLISHED',N'RETURNED') THEN DATEADD(DAY,-d.Ago,DATEADD(HOUR,13,@ins_t)) END,
  CASE WHEN s.State=N'PUBLISHED' THEN 120+(n.n*17+p.No*11)%200 END
FROM @ins_p p JOIN @ins_n n ON n.n<8
JOIN (VALUES(0,N'ENTRY',N'Planned entry to units',N'Staff will visit units for a routine check. You will be told the day ahead.'),(1,N'OUTAGE',N'Planned water shut-off',N'Water will be off for a short time while a repair is made.'),
  (2,N'MOVEIN',N'Arrival day information',N'Arrival slots are open. Choose a time that suits you.'),(3,N'RENEWAL',N'Renewal window is open',N'You can look at renewal choices in your account.'))t(No,Template,Title,Body) ON t.No=(n.n+p.No)%4
CROSS APPLY(SELECT n.n*31+1+p.No AS Ago) d
CROSS APPLY(SELECT CASE WHEN n.n=0 AND p.No=5 THEN N'PENDING' WHEN (n.n+p.No)%9=0 THEN N'RETURNED' WHEN (n.n+p.No)%13=0 THEN N'WITHDRAWN' ELSE N'PUBLISHED' END AS State) s
WHERE p.No IN(2,5,7);

/* ---- Decision requests with views and votes; open ones of several ages feed Approvals ---- */
DECLARE @ins_dr TABLE(No INT NOT NULL PRIMARY KEY, Prop INT NOT NULL, Title NVARCHAR(160) NOT NULL, Decider NVARCHAR(4) NOT NULL, Committee BIT NOT NULL, Status NVARCHAR(10) NOT NULL, Asked INT NOT NULL, Need INT NOT NULL);
INSERT INTO @ins_dr VALUES
 (1,1,N'Replace the laundry dryers this spring',N'COO',0,N'OPEN',1,-9),(2,5,N'Bring corridor painting forward',N'COO',0,N'OPEN',5,-4),(3,2,N'Extend front desk hours for arrivals',N'REG',0,N'OPEN',9,-2),
 (4,7,N'Fund submeters in the second building',N'CFO',1,N'OPEN',14,-6),(5,3,N'Change the landscaping contractor',N'COO',0,N'OPEN',19,1),(6,6,N'Offer a renewal gift in the slow floor plans',N'REG',1,N'OPEN',24,3),
 (7,4,N'Add a second cleaning firm for August',N'COO',0,N'OPEN',33,-12),(8,1,N'Move the study room to the ground floor',N'REG',0,N'OPEN',46,-15),(9,5,N'Approve the chiller design review',N'CFO',1,N'OPEN',3,-20),
 (10,1,N'Pilot evening tours in January',N'COO',0,N'RETURNED',11,-7),(11,6,N'Raise the pet fee for new leases',N'CFO',0,N'RETURNED',27,-1),(12,2,N'Buy a floor machine for turns',N'REG',0,N'WITHDRAWN',52,30),
 (13,3,N'Close the pool a week early',N'REG',0,N'WITHDRAWN',120,100),(14,1,N'Renew the pest control contract',N'COO',0,N'DECIDED',40,28),(15,1,N'Add lighting to the rear path',N'COO',1,N'DECIDED',75,60),
 (16,5,N'Replace third floor radiator valves',N'COO',0,N'DECIDED',62,49),(17,5,N'Keep the night patrol through spring',N'CFO',1,N'DECIDED',104,90),(18,5,N'Order turn paint in one batch',N'REG',0,N'DECIDED',150,138),
 (19,2,N'Refresh the lobby furniture',N'REG',0,N'DECIDED',170,151),(20,2,N'Switch parcel lockers supplier',N'COO',0,N'DECIDED',215,196),(21,3,N'Fix the elevator now or at summer',N'CFO',1,N'DECIDED',88,70),
 (22,3,N'Hold rent on studios for renewals',N'COO',0,N'DECIDED',255,240),(23,4,N'Add a bike cage behind building one',N'REG',0,N'DECIDED',130,115),(24,4,N'Move the shuttle stop request forward',N'COO',0,N'DECIDED',300,281),
 (25,6,N'Extend the model unit hours',N'REG',0,N'DECIDED',95,82),(26,6,N'Spend on a campus event stand',N'CFO',0,N'DECIDED',190,172),(27,7,N'Re-tender roof drain works',N'COO',1,N'DECIDED',142,120),
 (28,7,N'Trial a shared night technician',N'COO',0,N'DECIDED',320,300);
DECLARE @ins_drk TABLE(No INT NOT NULL PRIMARY KEY, Requester BIGINT NOT NULL, Decider BIGINT NOT NULL, PropertyKey BIGINT NOT NULL, Reg BIGINT NOT NULL);
INSERT INTO @ins_drk SELECT d.No,p.Pm,CASE d.Decider WHEN N'COO' THEN @ins_coo WHEN N'CFO' THEN @ins_cfo ELSE p.Reg END,p.PropertyKey,p.Reg FROM @ins_dr d JOIN @ins_p p ON p.No=d.Prop;
INSERT INTO app.Decision(DecidedByUserKey,PropertyKey,Title,Detail,DecidedDate)
SELECT k.Decider,k.PropertyKey,d.Title,N'Go ahead with the recommended option and look again after one term.',DATEADD(DAY,-d.Need,@ins_today)
FROM @ins_dr d JOIN @ins_drk k ON k.No=d.No WHERE d.Status=N'DECIDED';
INSERT INTO app.DecisionRequest(Title,QuestionText,OptionsText,RecommendedOption,RecommendationText,RequestedByUserKey,DeciderUserKey,PropertyKey,NeededByDate,ReviewDate,IsCommittee,StatusCode,RequestedAtUtc,
  ChosenOption,ReasonText,DecidedByUserKey,DecidedAtUtc,DecisionKey)
SELECT d.Title,CONCAT(d.Title,N'?'),N'Go ahead'+NCHAR(10)+N'Do a smaller version first'+NCHAR(10)+N'Leave it as it is',1+d.No%2,N'The site figures and the team''s view point this way.',k.Requester,k.Decider,k.PropertyKey,
  DATEADD(DAY,-d.Need,@ins_today),DATEADD(DAY,120-d.Need,@ins_today),d.Committee,d.Status,DATEADD(DAY,-d.Asked,DATEADD(HOUR,10,@ins_t)),
  CASE WHEN d.Status=N'DECIDED' THEN 1+d.No%2 END,CASE WHEN d.Status=N'DECIDED' THEN N'The recommended option fits the budget and the timing.' END,
  CASE WHEN d.Status=N'DECIDED' THEN k.Decider END,CASE WHEN d.Status=N'DECIDED' THEN DATEADD(DAY,-d.Need,DATEADD(HOUR,15,@ins_t)) END,x.DecisionKey
FROM @ins_dr d JOIN @ins_drk k ON k.No=d.No
LEFT JOIN app.Decision x ON d.Status=N'DECIDED' AND x.Title=d.Title AND x.PropertyKey=k.PropertyKey;
INSERT INTO app.DecisionView(DecisionRequestKey,AppUserKey,RoleCode,RespondByDate,ResponseCode,OptionNo,NoteText,RespondedAtUtc)
SELECT r.DecisionRequestKey,u.UserKey,CASE WHEN d.Committee=1 THEN N'VOTER' ELSE N'CONSULTED' END,DATEADD(DAY,-d.Need-1,@ins_today),a.Code,
  CASE WHEN a.Code IN(N'AGREE',N'VOTE') THEN CASE WHEN (d.No+u.Seq)%4=0 THEN 3 ELSE 1+d.No%2 END END,
  CASE WHEN a.Code IN(N'AGREE',N'VOTE') THEN N'Fine from my side, with the timing watched.' WHEN a.Code=N'DISAGREE' THEN N'I would wait for another month of figures.' END,
  CASE WHEN a.Code IS NOT NULL THEN DATEADD(DAY,-d.Asked,DATEADD(HOUR,12+u.Seq*2,@ins_t)) END
FROM @ins_dr d JOIN @ins_drk k ON k.No=d.No JOIN app.DecisionRequest r ON r.Title=d.Title AND r.PropertyKey=k.PropertyKey
CROSS APPLY(VALUES(@ins_cfo,1),(@ins_coo,2),(@ins_asset,3),(k.Reg,4))u(UserKey,Seq)
CROSS APPLY(SELECT CASE WHEN d.Status IN(N'OPEN',N'RETURNED') AND (d.No+u.Seq)%2=0 THEN NULL
   WHEN d.Asked<2 THEN NULL WHEN (d.No+u.Seq)%7=0 THEN CASE WHEN d.Committee=1 THEN N'ABSTAIN' ELSE N'NO_VIEW' END
   WHEN d.Committee=1 THEN N'VOTE' WHEN (d.No+u.Seq)%5=0 THEN N'DISAGREE' ELSE N'AGREE' END AS Code) a
WHERE u.UserKey<>k.Decider AND u.UserKey<>k.Requester AND (u.Seq<4 OR d.Committee=1);
INSERT INTO app.DecisionEvent(DecisionRequestKey,AppUserKey,KindCode,NoteText,AtUtc)
SELECT r.DecisionRequestKey,CASE WHEN e.Kind IN(N'ASKED',N'ANSWERED',N'WITHDRAWN') THEN k.Requester ELSE k.Decider END,e.Kind,e.Note,
  CASE e.Kind WHEN N'ASKED' THEN DATEADD(DAY,-d.Asked,DATEADD(HOUR,10,@ins_t)) WHEN N'DECIDED' THEN DATEADD(DAY,-d.Need,DATEADD(HOUR,15,@ins_t))
    WHEN N'WITHDRAWN' THEN DATEADD(DAY,-d.Asked+3,DATEADD(HOUR,15,@ins_t)) ELSE DATEADD(DAY,-d.Asked/2,DATEADD(HOUR,14,@ins_t)) END
FROM @ins_dr d JOIN @ins_drk k ON k.No=d.No JOIN app.DecisionRequest r ON r.Title=d.Title AND r.PropertyKey=k.PropertyKey
CROSS APPLY(VALUES(N'ASKED',CAST(NULL AS NVARCHAR(600))),
  (CASE WHEN d.Status=N'RETURNED' THEN N'RETURNED' END,N'Please add the cost of the smaller version.'),
  (CASE WHEN d.Status=N'DECIDED' THEN N'DECIDED' END,N'The recommended option fits the budget and the timing.'),
  (CASE WHEN d.Status=N'WITHDRAWN' THEN N'WITHDRAWN' END,N'No longer needed.'))e(Kind,Note)
WHERE e.Kind IS NOT NULL;
INSERT INTO app.MeetingTopic(MeetingPackKey,Title,SourceCode,StateCode,Position,CarriedCount,AddedByUserKey,AddedAtUtc,ClosedOn)
SELECT m.MeetingPackKey,v.Title,N'MANUAL',v.State,10+v.No,v.No%2,@ins_rm,DATEADD(DAY,-v.Ago,@ins_t),CASE WHEN v.State=N'DONE' THEN DATEADD(DAY,30-v.Ago,@ins_today) END
FROM app.MeetingPack m
CROSS JOIN (VALUES(1,N'Summer turn lessons',N'DONE',200),(2,N'Renewal answers by floor plan',N'DONE',170),(3,N'Utility use since the autumn',N'DONE',120),(4,N'Vendor attendance on urgent calls',N'DONE',95),
  (5,N'Winter readiness walk',N'DONE',60),(6,N'Arrival day staffing',N'ACCEPTED',12),(7,N'Spring tour calendar',N'ACCEPTED',8),(8,N'Elevator repair timing',N'PROPOSED',4))v(No,Title,State,Ago)
WHERE m.Title=N'East monthly review';

/* ---- Handovers, saved answers, roll-outs and owner publications ---- */
INSERT INTO app.HandoverPack(PropertyKey,DutyCode,FromUserKey,ToUserKey,NoteText,StatusCode,ReasonText,CreatedByUserKey,CreatedAtUtc,AnsweredAtUtc)
SELECT p.PropertyKey,v.Duty,p.Pm,CASE WHEN v.ToReg=1 THEN p.Reg ELSE p.Fac END,v.Note,v.Status,CASE WHEN v.Status=N'RETURNED' THEN N'Please keep it until the works are done.' END,p.Pm,
  DATEADD(DAY,-v.Ago,DATEADD(HOUR,10,@ins_t)),CASE WHEN v.Status<>N'OFFERED' THEN DATEADD(DAY,1-v.Ago,DATEADD(HOUR,15,@ins_t)) END
FROM (VALUES(5,N'TURNS',0,N'OFFERED',2,N'The painting order is the open item.'),(5,N'MAINTENANCE',0,N'ACCEPTED',48,N'Covering while I am on leave.'),(2,N'LEASING',1,N'RETURNED',37,N'Spring tours from next month.'),
  (3,N'MAINTENANCE',0,N'ACCEPTED',92,N'The elevator contractor visits on Fridays.'),(4,N'COMMUNITY',1,N'WITHDRAWN',63,N'Event planning for the term.'),(6,N'RENEWALS',1,N'ACCEPTED',130,N'Renewal answers are tracked weekly.'),
  (7,N'UTILITIES',0,N'ACCEPTED',180,N'Submeter readings every Friday.'),(1,N'VENDOR',0,N'ACCEPTED',150,N'Contract dates are in the calendar.'))v(Prop,Duty,ToReg,Status,Ago,Note)
JOIN @ins_p p ON p.No=v.Prop;
INSERT INTO app.KnowledgeNote(Title,QuestionText,AnswerText,PropertyKey,DutyCode,SourceTypeCode,OwnerUserKey,ReviewDate,StatusCode,CreatedByUserKey,CreatedAtUtc,UpdatedAtUtc)
SELECT v.Title,CONCAT(v.Title,N'?'),v.Answer,p.PropertyKey,v.Duty,N'SCRATCH',ISNULL(p.Pm,@ins_coo),DATEADD(DAY,v.Review,@ins_today),N'CURRENT',ISNULL(p.Pm,@ins_coo),
  DATEADD(DAY,v.Review-180,DATEADD(HOUR,11,@ins_t)),DATEADD(DAY,v.Review-180,DATEADD(HOUR,11,@ins_t))
FROM (VALUES(1,CAST(NULL AS INT),N'VENDOR',N'How do we check a contractor is insured',N'Open the vendor record and read the cover date before booking.',-5),
  (2,NULL,N'CLOSE',N'What counts as a late close task',N'A task past its due date with no completion date.',6),(3,NULL,N'RENEWALS',N'When do renewal offers go out',N'The campaign dates are on the cycle page.',14),
  (4,NULL,N'SAFETY',N'Who declares an incident',N'The property manager, facilities lead, regional manager or COO.',31),(5,5,N'MAINTENANCE',N'Where is the boiler reset',N'In the plant room, left of the door, under the red tag.',44),
  (6,5,N'TURNS',N'How are late turns moved',N'Move the resident to a ready unit and record it on the turn board.',63),(7,2,N'FRONT_DESK',N'What happens to unclaimed parcels',N'They are logged and returned after two weeks.',80),
  (8,3,N'MAINTENANCE',N'How to call out the elevator firm',N'Use the reference on the contract and log the call time.',97),(9,4,N'COMMUNITY',N'How is the common room booked',N'Through the desk, at most two weeks ahead.',115),
  (10,6,N'LEASING',N'Which units are shown on tours',N'The model unit first, then a ready unit of the asked plan.',140),(11,7,N'UTILITIES',N'When are submeters read',N'Fridays before noon.',160),
  (12,1,N'FRONT_DESK',N'How are spare keys signed out',N'By unit code on the sheet in the locked cabinet.',21),(13,NULL,N'DATA',N'What does a partial feed mean',N'Some rows have not arrived, figures say so and wait.',52),
  (14,NULL,N'PARTNER',N'When does the partner pack go',N'After second approval, by the end of the month after the quarter.',-12))v(No,Prop,Duty,Title,Answer,Review)
LEFT JOIN @ins_p p ON p.No=v.Prop;
DECLARE @ins_ro TABLE(No INT NOT NULL PRIMARY KEY, Code NVARCHAR(60) NOT NULL, Title NVARCHAR(200) NOT NULL, Ago INT NOT NULL, DueIn INT NOT NULL);
INSERT INTO @ins_ro VALUES(1,N'PB-INS-LIGHTS',N'Replace failed exit light batteries',21,10),(2,N'PB-INS-KEYS',N'Count spare keys and fobs',55,-20),(3,N'PB-INS-DRAINS',N'Clear roof and yard drains before the wet season',120,-75);
INSERT INTO app.RollOut(Title,DescriptionText,PriorityCode,DueDate,InitiativeCode,LeadUserKey,CreatedByUserKey,CreatedAtUtc)
SELECT r.Title,CONCAT(r.Title,N' and record what was found.'),N'MEDIUM',DATEADD(DAY,r.DueIn,@ins_today),r.Code,@ins_coo,@ins_coo,DATEADD(DAY,-r.Ago,DATEADD(HOUR,9,@ins_t)) FROM @ins_ro r;
INSERT INTO app.ActionItem(ActionCode,PropertyKey,AssignedToUserKey,CreatedByUserKey,Title,Description,PriorityCode,StatusCode,DueDate,CreatedAtUtc,CompletedAtUtc,InitiativeCode)
SELECT CONCAT(N'INS-ACT-RO',r.No,N'-',p.No),p.PropertyKey,p.Pm,@ins_coo,r.Title,CONCAT(r.Title,N' and record what was found.'),N'MEDIUM',s.Status,DATEADD(DAY,r.DueIn,@ins_today),
  DATEADD(DAY,-r.Ago,DATEADD(HOUR,9,@ins_t)),CASE WHEN s.Status=N'COMPLETED' THEN DATEADD(DAY,-(r.Ago/2)+p.No%4,DATEADD(HOUR,15,@ins_t)) END,r.Code
FROM @ins_ro r CROSS JOIN @ins_p p
CROSS APPLY(SELECT CASE WHEN r.No=3 OR (r.No+p.No)%3=0 THEN N'COMPLETED' WHEN (r.No+p.No)%3=1 THEN N'IN_PROGRESS' ELSE N'OPEN' END AS Status) s;
DECLARE @ins_pub TABLE(PublicationKey BIGINT NOT NULL, Ago INT NOT NULL);
DECLARE @ins_vehicle BIGINT=(SELECT OwnershipVehicleKey FROM dw.DimOwnershipVehicle WHERE VehicleCode=N'OV-FUND');
INSERT INTO app.Publication(KindCode,OwnershipVehicleKey,Title,BodyText,AsOfDate,ReplyByDate,PublishedByUserKey,PublishedAtUtc,AcknowledgedByUserKey,AcknowledgedAtUtc)
OUTPUT inserted.PublicationKey,DATEDIFF(DAY,inserted.PublishedAtUtc,@ins_t) INTO @ins_pub
SELECT N'OWNER',@ins_vehicle,v.Title,CONCAT(v.Title,N'. Ask here if anything needs another cut.'),DATEADD(DAY,-v.Ago,@ins_today),DATEADD(DAY,14-v.Ago,@ins_today),@ins_legal,DATEADD(DAY,-v.Ago,DATEADD(HOUR,10,@ins_t)),
  CASE WHEN v.Ago>25 THEN @ins_investor END,CASE WHEN v.Ago>25 THEN DATEADD(DAY,3-v.Ago,DATEADD(HOUR,9,@ins_t)) END
FROM (VALUES(N'Third quarter summary',55),(N'Capital works update',84),(N'Insurance renewal dates',113),(N'Second quarter summary',146),(N'Loan test dates',190),(N'First quarter summary',237),(N'Year-end summary',320),(N'Meeting dates for the new year',18))v(Title,Ago);
INSERT INTO app.PublicationNote(PublicationKey,SideCode,AuthorUserKey,NoteText,CreatedAtUtc)
SELECT x.PublicationKey,v.Side,CASE WHEN v.Side=N'OWNER' THEN @ins_investor ELSE @ins_legal END,v.Note,DATEADD(DAY,-x.Ago,DATEADD(HOUR,v.Hours,@ins_t))
FROM @ins_pub x CROSS JOIN (VALUES(N'OWNER',N'Can the next one show the change since last quarter?',34),(N'CAMPUS',N'Yes, it will be added from the next issue.',58))v(Side,Note,Hours)
WHERE x.Ago>20;

/* ---- Review records: eight of each kind, on the demonstration properties, with their history, lines and evidence.
   P waits for a second person and is then approved or rejected; O opens and is later done; D is recorded as done. No subject code, so no review row changes. ---- */
DECLARE @ins_rk TABLE(No INT IDENTITY(1,1) PRIMARY KEY, Review NVARCHAR(30) NOT NULL, Kind NVARCHAR(40) NOT NULL, Mode NCHAR(1) NOT NULL, Title NVARCHAR(130) NOT NULL, Amount DECIMAL(19,4) NULL, Choice NVARCHAR(40) NULL);
INSERT INTO @ins_rk(Review,Kind,Mode,Title,Amount,Choice) VALUES
 (N'contracts',N'PURCHASE_REQUEST',N'P',N'Purchase request for site supplies',4200,N'MAINTENANCE'),(N'contracts',N'CONTRACT_RENEWAL',N'O',N'Contract renewal to decide',NULL,N'TENDER'),
 (N'utilities',N'INVESTIGATION',N'O',N'Check a jump in utility use',NULL,NULL),(N'market',N'RENT_SURVEY',N'D',N'Comparable property survey',1040,NULL),
 (N'experience',N'CAMPAIGN_PLAN',N'O',N'Campaign for the next leasing window',3500,N'SEARCH'),(N'renewals',N'RENEWAL_PRICE',N'P',N'Another renewal price proposed',985,NULL),
 (N'assurance',N'BACKBILL',N'P',N'Ask to bill a missed charge',180,NULL),(N'screening',N'DOCUMENT_REQUEST',N'O',N'Document asked from an applicant file',NULL,N'PROOF_OF_INCOME'),
 (N'changes',N'RELET_OFFER',N'O',N'Re-let offer for a freed bed',NULL,NULL),(N'assignments',N'UNIT_HOLD',N'O',N'Unit held while works finish',NULL,NULL),
 (N'deposits',N'DEPOSIT_STATEMENT',N'P',N'Deposit statement to check',350,NULL),(N'payments',N'AID_PLAN',N'P',N'Payment plan around an aid day',NULL,NULL),
 (N'addons',N'ADDON_PRICE',N'P',N'Add-on price proposal',65,N'PARKING'),(N'shortstays',N'STAY_ENQUIRY',N'O',N'Summer group enquiry',40,NULL),
 (N'movedays',N'MOVE_ISSUE',N'O',N'Arrival day fault raised',NULL,NULL),(N'leads',N'LEAD_FOLLOW_UP',N'O',N'Follow-up asked on a waiting lead',NULL,NULL),
 (N'people',N'OVERTIME',N'P',N'Overtime for the changeover week',24,N'MAINTENANCE_TECH'),(N'risk',N'CORRECTIVE',N'O',N'Corrective action after an inspection',NULL,NULL),
 (N'tax',N'TAX_APPEAL',N'P',N'Property tax appeal proposal',12500,NULL),(N'cash',N'CASH_MISS',N'D',N'Why the week differed from plan',NULL,NULL),
 (N'deals',N'DILIGENCE_TASK',N'O',N'Diligence item assigned',NULL,NULL),(N'agreements',N'OWNER_ANSWER',N'D',N'Owner request answered',NULL,NULL),
 (N'emergencies',N'DRILL',N'D',N'Drill recorded',NULL,NULL),(N'energy',N'REDUCTION_PLAN',N'O',N'Plan to cut energy use',NULL,NULL),
 (N'licences',N'LICENCE_RENEWAL',N'O',N'Licence renewal started',NULL,NULL),(N'condition',N'TREATMENT',N'O',N'Pest treatment to schedule',NULL,NULL),
 (N'openings',N'ITEM_CLOSED',N'D',N'Opening item closed with evidence',NULL,NULL),(N'fees',N'FEE_PROPOSAL',N'P',N'Fee proposal',25,NULL),
 (N'requests',N'REQUEST_ESCALATION',N'O',N'Resident request escalated',NULL,NULL),(N'programmes',N'EVENT_PLAN',N'O',N'Community event planned',NULL,NULL),
 (N'reputation',N'REVIEW_RESPONSE',N'O',N'Public review awaiting a response',NULL,NULL),(N'conduct',N'CONDUCT_FOLLOW_UP',N'O',N'Follow-up set on a coded concern',NULL,NULL),
 (N'accommodations',N'ADJUSTMENT_DATE',N'O',N'Adjustment to schedule',NULL,NULL),(N'network',N'PROVIDER_TICKET',N'O',N'Ticket opened with the internet provider',NULL,NULL),
 (N'access',N'SITE_FAULT',N'O',N'Door or camera fault raised',NULL,NULL),(N'access',N'KEY_CHARGE',N'P',N'Key replacement charge to approve',45,NULL),
 (N'sharedservices',N'CHANGE_TRIAL',N'O',N'Trial of a local change',NULL,NULL),(N'controls',N'CONTROL_FIX',N'P',N'Control fix to sign off',NULL,NULL),
 (N'supplychain',N'PART_ORDER',N'O',N'Parts reorder',30,NULL),(N'supplychain',N'WARRANTY_CLAIM',N'O',N'Warranty claim sent',NULL,NULL),
 (N'campus',N'EVENT_COVER',N'O',N'Cover planned for a campus event',NULL,NULL),(N'close',N'VARIANCE_NOTE',N'D',N'Variance explained',NULL,NULL);

DECLARE @ins_rr TABLE(ReviewRecordKey BIGINT NOT NULL PRIMARY KEY, Ago INT NOT NULL, Mode NCHAR(1) NOT NULL, Status NVARCHAR(20) NOT NULL, ByKey BIGINT NOT NULL, DecideKey BIGINT NOT NULL);
DECLARE @ins_src TABLE(Title NVARCHAR(160) NOT NULL PRIMARY KEY, Review NVARCHAR(30) NOT NULL, Kind NVARCHAR(40) NOT NULL, Mode NCHAR(1) NOT NULL, Status NVARCHAR(20) NOT NULL, Ago INT NOT NULL,
  PropertyKey BIGINT NOT NULL, Amount DECIMAL(19,4) NULL, Choice NVARCHAR(40) NULL, ByKey BIGINT NOT NULL, DecideKey BIGINT NOT NULL);
INSERT INTO @ins_src
SELECT CONCAT(k.Title,N' (',p.Name,N', ',n.n+1,N')'),k.Review,k.Kind,k.Mode,
  CASE k.Mode WHEN N'D' THEN N'DONE' WHEN N'O' THEN CASE WHEN n.n<3 THEN N'OPEN' ELSE N'DONE' END ELSE CASE WHEN n.n<2 THEN N'PENDING' WHEN (k.No+n.n)%5=0 THEN N'REJECTED' ELSE N'APPROVED' END END,
  2+n.n*n.n*7+n.n*12+(k.No%9),p.PropertyKey,CASE WHEN k.Amount IS NOT NULL THEN k.Amount*(1+((k.No+n.n)%5)*0.1) END,k.Choice,p.Pm,CASE WHEN (k.No+n.n)%2=0 THEN @ins_coo ELSE p.Reg END
FROM @ins_rk k JOIN @ins_n n ON n.n<8 JOIN @ins_p p ON p.No=1+(k.No+n.n*3)%7;
INSERT INTO app.ReviewRecord(ReviewCode,KindCode,PropertyKey,Title,Amount,TargetDate,ChoiceCode,Note,StatusCode,RequestedByUserKey,RequestedDate,DecidedByUserKey,DecidedDate,UpdatedAtUtc)
SELECT s.Review,s.Kind,s.PropertyKey,s.Title,s.Amount,CASE WHEN s.Status IN(N'OPEN',N'PENDING') THEN DATEADD(DAY,21-s.Ago,@ins_today) END,s.Choice,N'Demonstration record (synthetic).',s.Status,s.ByKey,
  DATEADD(DAY,-s.Ago,@ins_today),CASE WHEN s.Status IN(N'APPROVED',N'REJECTED') THEN s.DecideKey END,CASE WHEN s.Status IN(N'APPROVED',N'REJECTED') THEN DATEADD(DAY,CASE WHEN s.Ago>6 THEN 5 ELSE 1 END-s.Ago,@ins_today) END,
  DATEADD(DAY,CASE WHEN s.Status IN(N'OPEN',N'PENDING') OR s.Ago<=6 THEN 0 ELSE 5 END-s.Ago,DATEADD(HOUR,14,@ins_t))
FROM @ins_src s;
INSERT INTO @ins_rr
SELECT r.ReviewRecordKey,s.Ago,s.Mode,s.Status,s.ByKey,s.DecideKey FROM @ins_src s JOIN app.ReviewRecord r ON r.Title=s.Title AND r.ReviewCode=s.Review AND r.KindCode=s.Kind;
INSERT INTO app.ReviewRecordEvent(ReviewRecordKey,FromStatusCode,ToStatusCode,ByUserKey,AtUtc,BusinessDate,Note)
SELECT r.ReviewRecordKey,CAST(NULL AS NVARCHAR(20)),CASE r.Mode WHEN N'P' THEN N'PENDING' WHEN N'O' THEN N'OPEN' ELSE N'DONE' END,r.ByKey,DATEADD(DAY,-r.Ago,DATEADD(HOUR,10,@ins_t)),DATEADD(DAY,-r.Ago,@ins_today),N'Recorded.'
FROM @ins_rr r
UNION ALL
SELECT r.ReviewRecordKey,CASE r.Mode WHEN N'P' THEN N'PENDING' ELSE N'OPEN' END,r.Status,CASE WHEN r.Mode=N'P' THEN r.DecideKey ELSE r.ByKey END,
  DATEADD(DAY,CASE WHEN r.Ago>6 THEN 5 ELSE 0 END-r.Ago,DATEADD(HOUR,14,@ins_t)),DATEADD(DAY,CASE WHEN r.Ago>6 THEN 5 ELSE 0 END-r.Ago,@ins_today),
  CASE r.Status WHEN N'REJECTED' THEN N'Not this time, bring it back with more detail.' WHEN N'APPROVED' THEN N'Agreed.' ELSE N'Completed.' END
FROM @ins_rr r WHERE r.Mode<>N'D' AND r.Status NOT IN(N'OPEN',N'PENDING');
INSERT INTO app.ReviewRecordLine(ReviewRecordKey,Description,Amount,AddedByUserKey,AddedAtUtc)
SELECT r.ReviewRecordKey,v.Description,CAST(ROUND(x.Amount*v.Share,2) AS DECIMAL(19,4)),r.ByKey,DATEADD(DAY,-r.Ago,DATEADD(HOUR,11,@ins_t))
FROM @ins_rr r JOIN app.ReviewRecord x ON x.ReviewRecordKey=r.ReviewRecordKey CROSS JOIN (VALUES(N'Materials',0.6),(N'Labour',0.4))v(Description,Share)
WHERE r.Mode=N'P' AND x.Amount IS NOT NULL;
INSERT INTO app.ReviewRecordEvidence(ReviewRecordKey,Title,ReferenceCode,AddedByUserKey,AddedAtUtc)
SELECT r.ReviewRecordKey,N'Supporting note',CONCAT(N'EV-INS-',r.ReviewRecordKey),r.ByKey,DATEADD(DAY,-r.Ago,DATEADD(HOUR,12,@ins_t))
FROM @ins_rr r WHERE r.Mode=N'P' OR r.ReviewRecordKey%4=0;
;
  PRINT 'Campus Insights visual density seed (VP0D) done.';
 END
 ELSE PRINT 'Campus Insights visual density seed (VP0D) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 125-visual-density.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
