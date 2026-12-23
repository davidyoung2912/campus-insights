/*
Campus Insights - put a season's changes back by hand (db/sim-reset.sql), if the app cannot. The same procedure the app calls (app.usp_SimReset, db/sim-procedures.sql): it replays the
journal backwards in one transaction and shows PASS or FAIL after comparing row counts and totals with those at the start. It changes nothing if no season is held.
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO
IF EXISTS(SELECT 1 FROM app.SimRun WHERE ActiveSlot=1) EXEC app.usp_SimReset;
ELSE PRINT 'No season is held. Nothing was changed.';
GO
