/*
Campus Insights - Campus Living community life seed (Campus Living CL10b) (db/seed/36-living-community-life.sql)
Run after db/01-schema.sql and seed 35 (it needs the two households). All people, places and codes are fictional.
For every property that has a demonstration resident it adds six events (one already past, one nearly full, with dietary tags offered), five announcements (one pinned, one old), five approved
board posts by neighbours (lost, found, swap, ask, free) and five clubs. Dates are day offsets from the as-of date so the story stays current. Neighbours' places and club members are counts, not people.
It also adds two packing claims for Ines (Maya's home) and two for Noor (Mateo's home), and four bills: Ines paid two, Noor paid one and Mateo paid one. Nothing is claimed or joined by a demonstration
resident, so each can try it.
One atomic transaction. It skips itself when already loaded.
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
 IF (SELECT COUNT(*) FROM app.ResidentHousehold)<>2 RAISERROR(N'Load the two households first (seed 35).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.CommunityEvent)
 BEGIN
  INSERT INTO app.CommunityEvent(PropertyKey,KindCode,Title,DetailText,PlaceText,OffsetDays,StartMinute,DurationMinutes,Capacity,SeedGoing,DietOffered)
  SELECT p.PropertyKey,e.Kind,e.Title,e.Detail,e.Place,e.Offs,e.StartMin,e.Dur,e.Cap,e.Going,e.Diet
  FROM(SELECT DISTINCT a.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey)p CROSS JOIN(VALUES
   (N'SOCIAL',N'Welcome back pizza night',N'Meet your neighbours over pizza. Bring a friend from the building.',N'Courtyard',2,1080,90,40,22,N'VEGETARIAN,VEGAN,GLUTEN_FREE'),
   (N'STUDY',N'Finals quiet study session',N'Silent tables, tea and a snack break at the half hour.',N'Library lounge',4,1140,180,30,11,CAST(NULL AS NVARCHAR(100))),
   (N'WELLNESS',N'Sunrise yoga',N'A gentle class for every level. Mats are provided.',N'Roof terrace',6,450,45,12,11,CAST(NULL AS NVARCHAR(100))),
   (N'CULTURE',N'Winter lights walk',N'An easy evening walk to see the lights, then hot chocolate.',N'Meet at the lobby',9,1050,90,NULL,14,CAST(NULL AS NVARCHAR(100))),
   (N'FOOD',N'Potluck dinner',N'Bring a dish from home and tell us what is in it.',N'Common kitchen',12,1110,120,25,9,N'VEGETARIAN,VEGAN,HALAL,KOSHER,NUT_FREE'),
   (N'SOCIAL',N'Quiz night',N'Teams of four. Prizes for the best team name.',N'Games room',-3,1200,90,NULL,18,CAST(NULL AS NVARCHAR(100))))
  e(Kind,Title,Detail,Place,Offs,StartMin,Dur,Cap,Going,Diet);

  INSERT INTO app.PropertyAnnouncement(PropertyKey,CategoryCode,Title,BodyText,OffsetDays,Pinned)
  SELECT p.PropertyKey,a.Cat,a.Title,a.Body,a.Offs,a.Pinned
  FROM(SELECT DISTINCT a.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey)p CROSS JOIN(VALUES
   (N'MAINTENANCE',N'Hot water off for pipe work',N'Hot water will be off in Block B on Thursday from 9:00 to 12:00 while pipes are checked.',-1,0),
   (N'EVENT',N'Sunrise yoga is back',N'Join us on the roof terrace. Details are under Events.',-3,0),
   (N'SAFETY',N'Fire alarm test',N'We test the alarms on the first Monday of each month at 10:00. No action is needed.',-6,1),
   (N'COMMUNITY',N'Quiet hours during finals',N'Please keep corridors quiet after 22:00 while exams are on. Thank you.',-12,0),
   (N'NOTICE',N'Package room hours',N'The package room is open 08:00 to 20:00 every day.',-40,0))
  a(Cat,Title,Body,Offs,Pinned);

  INSERT INTO app.BoardPost(PropertyKey,AuthorProfileKey,CategoryCode,Title,BodyText,StateCode,OffsetDays)
  SELECT p.PropertyKey,NULL,b.Cat,b.Title,b.Body,N'PUBLISHED',b.Offs
  FROM(SELECT DISTINCT a.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey)p CROSS JOIN(VALUES
   (N'ASK',N'Anyone heading to the airport?',N'Looking to share a ride to the airport on the afternoon of the 20th. Reply here if you are going.',-1),
   (N'FOUND',N'Blue scarf found',N'Left in the laundry room on Sunday. Ask at the front desk to collect it.',-2),
   (N'LOST',N'Lost: grey water bottle',N'Last seen near the gym. It has a green lid and a small dent.',-4),
   (N'SWAP',N'Swap a desk lamp for a fan',N'I have a desk lamp that works well and would like a small fan for the summer.',-5),
   (N'FREE',N'Free: moving boxes',N'Flat-packed boxes in the bike store. Take what you need.',-7))
  b(Cat,Title,Body,Offs);

  INSERT INTO app.Club(PropertyKey,ClubCode,Name,Blurb,MeetsText,SeedMembers)
  SELECT p.PropertyKey,c.Code,c.Name,c.Blurb,c.Meets,c.Seed
  FROM(SELECT DISTINCT a.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey=rp.ResidentAccountKey)p CROSS JOIN(VALUES
   (N'CHESS',N'Chess and board games',N'Casual games for beginners and regulars. Boards and snacks are provided.',N'Thursdays at 19:00, games room',9),
   (N'RUN',N'Running club',N'Easy loops of 3 to 5 kilometres. All paces are welcome.',N'Tuesdays and Saturdays at 07:00, lobby',14),
   (N'COOK',N'Cooking together',N'Cook one recipe as a group and eat it together.',N'Alternate Sundays, common kitchen',11),
   (N'FILM',N'Film night',N'A film chosen by vote, with popcorn.',N'Fridays at 20:00, lounge',17),
   (N'GARDEN',N'Courtyard garden',N'Look after the herb beds and the planters.',N'Saturdays at 11:00, courtyard',6))
  c(Code,Name,Blurb,Meets,Seed);

  INSERT INTO app.HouseholdPackingClaim(ResidentHouseholdKey,ItemCode,HouseholdMemberKey)
  SELECT h.ResidentHouseholdKey,v.ItemCode,m.HouseholdMemberKey
  FROM(VALUES(N'Maya''s home',N'Ines',N'KETTLE'),(N'Maya''s home',N'Ines',N'TOASTER'),(N'Mateo''s home',N'Noor',N'VACUUM'),(N'Mateo''s home',N'Noor',N'MICROWAVE'))v(Label,FirstName,ItemCode)
  JOIN app.ResidentHousehold h ON h.HouseholdLabel=v.Label
  JOIN app.HouseholdMember m ON m.ResidentHouseholdKey=h.ResidentHouseholdKey AND m.FirstName=v.FirstName;

  INSERT INTO app.HouseholdBill(ResidentHouseholdKey,KindCode,Amount,PaidByMemberKey,OffsetDays)
  SELECT h.ResidentHouseholdKey,v.Kind,v.Amount,m.HouseholdMemberKey,v.Offs
  FROM(VALUES(N'Maya''s home',N'Ines',N'INTERNET',60.00,-12),(N'Maya''s home',N'Ines',N'GROCERIES',34.50,-5),(N'Mateo''s home',N'Noor',N'ELECTRIC',82.40,-9),(N'Mateo''s home',N'Mateo',N'INTERNET',55.00,-6))v(Label,FirstName,Kind,Amount,Offs)
  JOIN app.ResidentHousehold h ON h.HouseholdLabel=v.Label
  JOIN app.HouseholdMember m ON m.ResidentHouseholdKey=h.ResidentHouseholdKey AND m.FirstName=v.FirstName;
 END
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH
GO
SET NOEXEC OFF;
GO
