/*
Campus Insights - Campus Living touchpoints seed (Campus Living CL4) (db/seed/10-touchpoints.sql)
Run after db/01-schema.sql and db/seed/09-living.sql (it needs the six demonstration residents). All people and figures are fictional.
Adds 33 touchpoints for the six residents so every page has something to show and every kind and status appears: notices, status updates, requests, acknowledgements and pulses,
open, answered, disputed, declined, closed, expired and withdrawn. An issue or due date is a day offset from today, like the residents' leases, so the stories stay current.
Each template, kind and category agrees with Domain/TouchpointCatalog.cs and each acknowledgement's wording with Domain/AckCatalog.cs; src/gates/touchpoints.test.ts checks this.
Event times are the seed time moved by the issue offset. One atomic transaction. It skips itself when already loaded.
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
 IF (SELECT COUNT(*) FROM app.ResidentProfile)<>6 RAISERROR(N'Load the six demonstration residents first (seed 09).',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.ResidentTouchpoint)
 BEGIN
  INSERT INTO app.ResidentTouchpoint(ResidentProfileKey,TemplateCode,KindCode,CategoryCode,StageCode,TitleText,BodyText,AckCode,AckVersion,StatusCode,IssuedOffsetDays,DueOffsetDays,ExtensionCount,ResponseText,ResponseRating)
  SELECT rp.ResidentProfileKey,v.TemplateCode,v.KindCode,v.CategoryCode,v.StageCode,v.TitleText,v.BodyText,v.AckCode,v.AckVersion,v.StatusCode,v.IssuedOffsetDays,v.DueOffsetDays,v.ExtensionCount,v.ResponseText,v.ResponseRating
  FROM(VALUES
   (N'demo.living.prearrival',N'REQ_INSURANCE',N'REQUEST',N'ACTION',N'PRE_ARRIVAL',N'Add your renter insurance',N'Add your policy reference code and the dates it covers before you move in. Only the reference code is kept here, never the policy document.',NULL,NULL,N'DELIVERED',-6,8,0,NULL,NULL),
   (N'demo.living.prearrival',N'REQ_GUARANTOR',N'REQUEST',N'ACTION',N'PRE_ARRIVAL',N'Confirm your guarantor',N'Your guarantor still has steps to finish. Ask them to complete the link they were sent, then mark this done.',NULL,NULL,N'SEEN',-9,5,0,NULL,NULL),
   (N'demo.living.prearrival',N'REQ_ARRIVAL_DETAILS',N'REQUEST',N'ACTION',N'PRE_ARRIVAL',N'Confirm your arrival details',N'You told us your arrival day and the number of people helping you move. Thank you.',NULL,NULL,N'ACTIONED',-14,-4,0,NULL,NULL),
   (N'demo.living.prearrival',N'REQ_PARKING_PERMIT',N'REQUEST',N'ACTION',N'PRE_ARRIVAL',N'Parking permit',N'Tell us if you will bring a car so a space can be set aside.',NULL,NULL,N'DECLINED',-12,-2,0,N'I will not have a car.',NULL),
   (N'demo.living.prearrival',N'NOTICE_MOVE_IN_WEEK',N'NOTICE',N'SERVICE',N'PRE_ARRIVAL',N'Your move-in week',N'Move-in is close. Your arrival window, the loading zone and the first-night checklist are all in the Arrival tab.',NULL,NULL,N'DELIVERED',-1,NULL,0,NULL,NULL),
   (N'demo.living.movein',N'ACK_INSPECTION_REPORT',N'ACKNOWLEDGEMENT',N'ACTION',N'MOVE_IN',N'Confirm your move-in inspection',N'Two items are logged: a scuffed closet door and a loose bathroom shelf. Read the report, then confirm it or dispute an item.',N'INSPECTION_REPORT',N'1',N'SEEN',-1,6,0,NULL,NULL),
   (N'demo.living.movein',N'NOTICE_WELCOME_GUIDE',N'NOTICE',N'SERVICE',N'MOVE_IN',N'Wi-Fi and building guide',N'How to join the Wi-Fi, where the laundry room is, and who to call after hours.',NULL,NULL,N'DELIVERED',-2,NULL,0,NULL,NULL),
   (N'demo.living.movein',N'STATUS_REPAIR',N'STATUS_UPDATE',N'SERVICE',N'MOVE_IN',N'Two inspection items sent to maintenance',N'The scuffed closet door and the loose bathroom shelf are with maintenance. We will update you when they are booked.',NULL,NULL,N'SEEN',-1,NULL,0,NULL,NULL),
   (N'demo.living.movein',N'PULSE_SETTLED_IN',N'PULSE',N'SERVICE',N'MOVE_IN',N'Settled in?',N'How is your first few days going? One tap is enough.',NULL,NULL,N'DELIVERED',0,NULL,0,NULL,NULL),
   (N'demo.living.movein',N'NOTICE_MOVE_IN_WEEK',N'NOTICE',N'SERVICE',N'MOVE_IN',N'Your keys are ready',N'Your keys are ready at the front desk. You collected them on move-in day.',NULL,NULL,N'CLOSED',-3,NULL,0,NULL,NULL),
   (N'demo.living.daily',N'STATUS_REPAIR',N'STATUS_UPDATE',N'SERVICE',N'DAILY',N'Repair in progress: parts ordered',N'Your kitchen tap repair is waiting for a part. It is expected within three working days.',NULL,NULL,N'DELIVERED',-1,NULL,0,NULL,NULL),
   (N'demo.living.daily',N'REQ_PERMISSION_TO_ENTER',N'REQUEST',N'ACTION',N'DAILY',N'Can maintenance enter when you are out?',N'The repairer needs to come in. Tell us whether they may enter if you are not home, and whether you have a pet.',NULL,NULL,N'DELIVERED',-1,2,0,NULL,NULL),
   (N'demo.living.daily',N'STATUS_PACKAGE',N'STATUS_UPDATE',N'SERVICE',N'DAILY',N'A package is waiting',N'One package is waiting at the front desk. Bring your photo card when you collect it.',NULL,NULL,N'DELIVERED',0,NULL,0,NULL,NULL),
   (N'demo.living.daily',N'NOTICE_OUTAGE',N'NOTICE',N'URGENT',N'DAILY',N'Water shut-off on Thursday, 9:00 to 12:00',N'Water to the building will be off for planned pipe work. Please fill a bottle in advance.',NULL,NULL,N'SEEN',-2,NULL,0,NULL,NULL),
   (N'demo.living.daily',N'NOTICE_OUTAGE',N'NOTICE',N'URGENT',N'DAILY',N'Water shut-off on Tuesday',N'This notice was sent for the wrong day and has been withdrawn. The correct notice follows.',NULL,NULL,N'WITHDRAWN',-4,NULL,0,NULL,NULL),
   (N'demo.living.daily',N'NOTICE_RENT_REMINDER',N'NOTICE',N'ACTION',N'DAILY',N'Rent is due in 4 days',N'Your rent is due in 4 days. You can see what you owe on the Pay tab.',NULL,NULL,N'DELIVERED',-1,NULL,0,NULL,NULL),
   (N'demo.living.daily',N'PULSE_REPAIR',N'PULSE',N'SERVICE',N'DAILY',N'How was your repair?',N'Your bathroom light was fixed last week. How did it go?',NULL,NULL,N'ANSWERED',-12,NULL,0,NULL,5),
   (N'demo.living.daily',N'PULSE_REPAIR',N'PULSE',N'SERVICE',N'DAILY',N'How was your repair?',N'Your door-lock repair was completed. How did it go?',NULL,NULL,N'SKIPPED',-30,NULL,0,NULL,NULL),
   (N'demo.living.community',N'ACK_FIRE_ALARM_TEST',N'ACKNOWLEDGEMENT',N'SERVICE',N'COMMUNITY',N'Fire-alarm test on Wednesday',N'The building fire alarm will be tested on Wednesday between 10:00 and 11:00. The alarm will sound but you do not need to leave.',N'FIRE_ALARM_TEST',N'1',N'DELIVERED',-1,6,0,NULL,NULL),
   (N'demo.living.community',N'REQ_ROOMMATE_AGREEMENT',N'REQUEST',N'ACTION',N'COMMUNITY',N'Finish your roommate agreement',N'Two of your four roommates have filled in their part. Add yours so the group can agree house rules.',NULL,NULL,N'SEEN',-5,9,0,NULL,NULL),
   (N'demo.living.community',N'NOTICE_EVENT',N'NOTICE',N'COMMUNITY',N'COMMUNITY',N'Movie night on Friday',N'Movie night in the common room on Friday at 19:00. Free popcorn.',NULL,NULL,N'DELIVERED',-2,NULL,0,NULL,NULL),
   (N'demo.living.community',N'NOTICE_EVENT',N'NOTICE',N'COMMUNITY',N'COMMUNITY',N'Board games on Saturday',N'Board games in the lounge on Saturday at 15:00. Bring a friend.',NULL,NULL,N'DELIVERED',-1,NULL,0,NULL,NULL),
   (N'demo.living.community',N'ACK_FREEZE_CHECKLIST',N'ACKNOWLEDGEMENT',N'URGENT',N'COMMUNITY',N'Freeze warning: what to do tonight',N'A hard freeze is forecast. Read the checklist and confirm you will follow it.',N'FREEZE_CHECKLIST',N'1',N'ACKNOWLEDGED',-20,-17,0,NULL,NULL),
   (N'demo.living.community',N'ACK_FIRE_ALARM_TEST',N'ACKNOWLEDGEMENT',N'SERVICE',N'COMMUNITY',N'Fire-alarm test last month',N'You did not answer this notice. It has closed. It was not treated as agreed.',N'FIRE_ALARM_TEST',N'1',N'EXPIRED',-45,-38,0,NULL,NULL),
   (N'demo.living.renewal',N'REQ_RENEWAL_DECISION',N'REQUEST',N'ACTION',N'RENEWAL',N'Decide on your early renewal offer',N'Your early-bird offer closes in 9 days. Tell us whether you will stay, transfer or move out.',NULL,NULL,N'DELIVERED',-5,9,0,NULL,NULL),
   (N'demo.living.renewal',N'STATUS_RENEWAL_GROUP',N'STATUS_UPDATE',N'ACTION',N'RENEWAL',N'Two of three roommates have decided',N'Your group is nearly there. Individual answers are not shown to the group.',NULL,NULL,N'SEEN',-2,NULL,0,NULL,NULL),
   (N'demo.living.renewal',N'NOTICE_OUTAGE',N'NOTICE',N'URGENT',N'RENEWAL',N'Lift service on Monday',N'The lift is out of service on Monday morning for its yearly check.',NULL,NULL,N'CLOSED',-10,NULL,0,NULL,NULL),
   (N'demo.living.moveout',N'ACK_MOVE_OUT_CHARGE',N'ACKNOWLEDGEMENT',N'ACTION',N'MOVE_OUT',N'Cleaning charge: kitchen',N'A standard kitchen clean is charged at $85.00. Check the line and confirm it, or dispute it with a reason.',N'MOVE_OUT_CHARGE',N'1',N'DELIVERED',-2,8,0,NULL,NULL),
   (N'demo.living.moveout',N'ACK_MOVE_OUT_CHARGE',N'ACKNOWLEDGEMENT',N'ACTION',N'MOVE_OUT',N'Carpet cleaning charge',N'A carpet cleaning charge of $60.00 was added to your deposit statement.',N'MOVE_OUT_CHARGE',N'1',N'DISPUTED',-9,1,0,N'The stain was in the report from move-in, and my inspection photos show it.',NULL),
   (N'demo.living.moveout',N'STATUS_DEPOSIT',N'STATUS_UPDATE',N'SERVICE',N'MOVE_OUT',N'Deposit tracker: inspection booked',N'Your move-out inspection is booked. The deposit statement follows within 14 days of it.',NULL,NULL,N'SEEN',-3,NULL,0,NULL,NULL),
   (N'demo.living.moveout',N'REQ_KEY_RETURN',N'REQUEST',N'ACTION',N'MOVE_OUT',N'Schedule your key return',N'Pick a time to hand your keys back at the front desk before your lease ends.',NULL,NULL,N'DELIVERED',-4,10,0,NULL,NULL),
   (N'demo.living.moveout',N'REQ_FORWARDING_ADDRESS',N'REQUEST',N'ACTION',N'MOVE_OUT',N'Give a forwarding address',N'Tell us where to send your deposit statement and any post that arrives after you leave.',NULL,NULL,N'DELIVERED',-4,12,0,NULL,NULL),
   (N'demo.living.moveout',N'STATUS_DEPOSIT',N'STATUS_UPDATE',N'SERVICE',N'MOVE_OUT',N'Deposit tracker: notice received',N'We received your notice to leave. Thank you.',NULL,NULL,N'CLOSED',-20,NULL,0,NULL,NULL)
  )v(Subject,TemplateCode,KindCode,CategoryCode,StageCode,TitleText,BodyText,AckCode,AckVersion,StatusCode,IssuedOffsetDays,DueOffsetDays,ExtensionCount,ResponseText,ResponseRating)
  JOIN app.AppUser u ON u.ExternalSubject=v.Subject JOIN app.ResidentProfile rp ON rp.AppUserKey=u.AppUserKey;
  IF (SELECT COUNT(*) FROM app.ResidentTouchpoint)<>33 RAISERROR(N'Not every touchpoint was loaded.',16,1);

  /* Every touchpoint was created and delivered by the system; one that has moved on has the event that moved it (a dismissed item is CLOSED, an expired one was closed by the system,
     a withdrawn one by staff, the rest by the resident). */
  INSERT INTO app.ResidentTouchpointEvent(ResidentTouchpointKey,EventCode,ChannelCode,ActorKindCode,OccurredAtUtc)
  SELECT t.ResidentTouchpointKey,e.EventCode,N'IN_APP',N'SYSTEM',DATEADD(MINUTE,e.Minutes+t.IssuedOffsetDays*1440,SYSUTCDATETIME())
  FROM app.ResidentTouchpoint t CROSS APPLY(VALUES(N'CREATED',0),(N'DELIVERED',1))e(EventCode,Minutes)
  UNION ALL
  SELECT t.ResidentTouchpointKey,CASE t.StatusCode WHEN N'CLOSED' THEN N'DISMISSED' ELSE t.StatusCode END,N'IN_APP',
         CASE t.StatusCode WHEN N'EXPIRED' THEN N'SYSTEM' WHEN N'WITHDRAWN' THEN N'STAFF' ELSE N'RESIDENT' END,
         DATEADD(MINUTE,180+t.IssuedOffsetDays*1440,SYSUTCDATETIME())
  FROM app.ResidentTouchpoint t WHERE t.StatusCode NOT IN(N'CREATED',N'DELIVERED');

  PRINT 'Campus Insights Campus Living touchpoints seed (CL4) done.';
 END
 ELSE PRINT 'Campus Insights Campus Living touchpoints seed (CL4) done. Skipped: already loaded.';
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @Err NVARCHAR(4000)=ERROR_MESSAGE();
 RAISERROR(N'Campus Insights seed 10-touchpoints.sql failed: %s',16,1,@Err);
END CATCH;
GO
SET NOEXEC OFF;
GO
