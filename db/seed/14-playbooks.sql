/*
Campus Insights - playbooks seed (Phase 27 C5) (db/seed/14-playbooks.sql)
Run after db/01-schema.sql and seeds 01 to 13. Adds the playbooks Winston and the chart recommendation panel choose from. A playbook is the condition it answers, when it applies, the step in words,
the role that owns it and the measure to re-measure; the code selects, and nothing here predicts an improvement. Review days are untuned starting values. All text is fictional guidance for the demonstration.
Skips itself when already loaded, so it can be run on an existing database without a reset (after db/01-schema.sql, which adds app.Playbook).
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
 IF NOT EXISTS(SELECT 1 FROM app.Role WHERE RoleCode=N'REGIONAL_MANAGER') RAISERROR(N'Load the main synthetic seed (01) first.',16,1);
 IF NOT EXISTS(SELECT 1 FROM app.Playbook)
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'PACE-CONTRIBUTORS',N'PACE_GAP',N'ALWAYS',N'Check the properties that contribute most to the pace gap',
    N'For each of the three properties with the largest contribution, compare its net leased beds with last year at the same days before term start, and confirm the figures with the property team.',
    N'REGIONAL_MANAGER',N'LEA-012',14,N'The gap may be concentrated in a few properties rather than spread across the scope.',10),
   (N'PACE-FUNNEL',N'PACE_GAP',N'ALWAYS',N'Compare the leasing stage rates at the top contributors',
    N'At each of the three largest contributors, compare the lead to application and the application to lease rates with the rates across the same scope, and note which stage is lower.',
    N'LEASING_MANAGER',N'LEA-012',14,N'A lower rate at one stage may be where leases are being lost, which a stage review can confirm or rule out.',20),
   (N'PACE-LIKE-FOR-LIKE',N'PACE_GAP',N'NOT_LIKE_FOR_LIKE',N'Confirm the comparison is like for like',
    N'For each property whose target beds changed since last year, confirm the bed count and target used for both years before the gap is quoted to anyone.',
    N'ANALYST',N'LEA-012',7,N'A changed target can move the gap without any change in leasing.',30),
   (N'PACE-MISSING-SNAPSHOTS',N'PACE_GAP',N'HAS_EXCLUDED',N'Find the properties with no pace snapshot to compare',
    N'List the properties left out of the gap because a pace snapshot is missing now or at the matched day last year, and ask the data team when each snapshot will load.',
    N'ANALYST',N'LEA-012',7,NULL,40);
 END
 /* Phase 27 C8a: the funnel's stage conversion. Added on its own so a database that already holds the pace-gap playbooks gets these without a reset. One condition kind per stage. */
 IF NOT EXISTS(SELECT 1 FROM app.Playbook WHERE ConditionKind IN(N'STAGE_L2A',N'STAGE_A2L'))
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'STAGE-L2A-FOLLOWUP',N'STAGE_L2A',N'ALWAYS',N'Check how prospects are followed up at the properties furthest below the scope',
    N'At each of the three properties furthest below the scope''s lead to application rate, list the prospects past the 30-day window who never applied and note whether each was contacted, toured or sent an application link; confirm the counts with the property team.',
    N'LEASING_MANAGER',N'LEA-004',14,N'Prospects may be dropping out before an application is offered, which a follow-up check can confirm or rule out.',10),
   (N'STAGE-L2A-SOURCE',N'STAGE_L2A',N'ALWAYS',N'See whether the shortfall sits in one lead source',
    N'For the same properties, split the prospects who did not apply by first source and compare each source''s share with the scope''s, noting any source that is over-represented.',
    N'ANALYST',N'LEA-004',14,N'A source that brings many prospects who do not apply may account for part of the difference.',20),
   (N'STAGE-L2A-SAMPLE',N'STAGE_L2A',N'HAS_EXCLUDED',N'List the properties too small to compare',
    N'List the properties left out because fewer than 30 prospects have passed the 30-day window, and re-read their conversion when the cohort has grown.',
    N'ANALYST',N'LEA-004',7,NULL,30),
   (N'STAGE-A2L-STOPPED',N'STAGE_A2L',N'ALWAYS',N'Find where applications stop at the properties furthest below the scope',
    N'At each of the three properties furthest below the scope''s application to lease rate, list the applications past the 60-day window that did not reach an executed lease and note the stage each one stopped at.',
    N'LEASING_MANAGER',N'LEA-005',14,N'Applications may be stopping at one stage, which a stage-by-stage list can confirm or rule out.',10),
   (N'STAGE-A2L-AGING',N'STAGE_A2L',N'ALWAYS',N'Compare days in each application stage with the scope',
    N'For the same properties, compare the days applications wait in each stage with the scope''s days on the stage aging chart and note any stage where applications wait noticeably longer.',
    N'ANALYST',N'LEA-005',14,N'Longer waits in one stage may line up with the lower conversion, which does not show that the wait caused it.',20),
   (N'STAGE-A2L-SAMPLE',N'STAGE_A2L',N'HAS_EXCLUDED',N'List the properties too small to compare',
    N'List the properties left out because fewer than 30 applications have passed the 60-day window, and re-read their conversion when the cohort has grown.',
    N'ANALYST',N'LEA-005',7,NULL,30);
 END
 /* Phase 27 C8b: turn readiness. Added on its own so a database that already holds the earlier playbooks gets these without a reset. */
 IF NOT EXISTS(SELECT 1 FROM app.Playbook WHERE ConditionKind=N'TURN_READINESS')
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'TURN-WHERE-WAITING',N'TURN_READINESS',N'ALWAYS',N'Find which stage the late and at-risk turns are waiting in',
    N'At each of the three properties with the most late or at-risk turns above the scope''s share, list the late and at-risk units with the stage each is in and the days it has been there, and note which stage holds the most.',
    N'FACILITIES',N'OCC-010',7,N'Units may be queuing in one stage, which a stage-by-stage list can confirm or rule out.',10),
   (N'TURN-INSPECTION-VENDOR',N'TURN_READINESS',N'ALWAYS',N'Check failed inspections and vendor assignment on the late units',
    N'For the same properties, note for each late or at-risk unit how many inspections have failed and whether a vendor is assigned, and confirm both with the property team before changing any plan.',
    N'PROPERTY_MANAGER',N'OCC-010',7,N'Failed inspections or a missing vendor may be holding some units, which this check can confirm or rule out.',20),
   (N'TURN-SAMPLE',N'TURN_READINESS',N'HAS_EXCLUDED',N'List the properties with too few turns to compare',
    N'List the properties left out because they have fewer than 10 turns on the board, and read their share again when more turns are on the board.',
    N'ANALYST',N'OCC-010',7,NULL,30);
 END
 /* Phase 27 C8c: maintenance backlog age. Added on its own so a database that already holds the earlier playbooks gets these without a reset. */
 IF NOT EXISTS(SELECT 1 FROM app.Playbook WHERE ConditionKind=N'BACKLOG_AGE')
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'AGED-WHERE-SITS',N'BACKLOG_AGE',N'ALWAYS',N'Find which priorities hold the work orders over 30 days old',
    N'At each of the three properties with the most open work orders over 30 days old above the scope''s share, list those work orders with their priority, category and the day each opened, and note which priority holds the most.',
    N'FACILITIES',N'MNT-002',7,N'The older work may be concentrated in one priority or category, which a list by priority and category can confirm or rule out.',10),
   (N'AGED-HOLD-VENDOR',N'BACKLOG_AGE',N'ALWAYS',N'Check which old work orders are on hold or waiting on a vendor',
    N'For the same properties, note for each work order over 30 days old whether it is on hold and whether a vendor is assigned, and confirm the reason with the property team before reassigning any work.',
    N'PROPERTY_MANAGER',N'MNT-002',7,N'Work on hold or without a vendor may account for some of the older work orders, which this check can confirm or rule out.',20),
   (N'AGED-SAMPLE',N'BACKLOG_AGE',N'HAS_EXCLUDED',N'List the properties with too few open work orders to compare',
    N'List the properties left out because they have fewer than 20 open work orders, and read their share of work orders over 30 days old again when more are open.',
    N'ANALYST',N'MNT-002',7,NULL,30);
 END
 /* CRW6c: Campus Crew rework. Added on its own so a database that already holds the earlier playbooks gets these without a reset. */
 IF NOT EXISTS(SELECT 1 FROM app.Playbook WHERE ConditionKind=N'CREW_REWORK')
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'REWORK-WHAT-SENT-BACK',N'CREW_REWORK',N'ALWAYS',N'Find what the reviewed crew jobs were sent back for',
    N'At each of the three properties with the most crew jobs sent back above the scope''s share, list the sent-back jobs with the fixed reason recorded and the kind of work, and note which reason is most common.',
    N'FACILITIES',N'CRW-004',7,N'Most of the rework may share one reason or one kind of work, which a list by reason and category can confirm or rule out.',10),
   (N'REWORK-BRIEF-CHECK',N'CREW_REWORK',N'ALWAYS',N'Check whether the work was briefed and the checklist was clear',
    N'For the same properties, compare the job description and checklist given to the crew with the reason each job was sent back, and confirm with the property team whether the scope was clear before changing any instruction.',
    N'PROPERTY_MANAGER',N'CRW-004',7,N'An unclear brief may account for some of the rework, which this comparison can confirm or rule out.',20),
   (N'REWORK-SAMPLE',N'CREW_REWORK',N'HAS_EXCLUDED',N'List the properties with too few reviewed crew jobs to compare',
    N'List the properties left out because they have fewer than 8 reviewed crew jobs, and read their share sent back again when more jobs have been reviewed.',
    N'ANALYST',N'CRW-004',7,NULL,30);
 END
 /* Phase 27 C8d: NOI against budget. Added on its own so a database that already holds the earlier playbooks gets these without a reset. */
 IF NOT EXISTS(SELECT 1 FROM app.Playbook WHERE ConditionKind=N'NOI_BEHIND')
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'NOI-WHERE-SITS',N'NOI_BEHIND',N'ALWAYS',N'Find which category holds the NOI shortfall',
    N'For each of the three properties furthest behind its budget NOI, list the account categories with the largest negative effect on NOI for the month, and note whether revenue, concessions or operating expenses holds most of the shortfall.',
    N'FINANCE',N'FIN-007',7,N'The shortfall may sit mostly in one category, which a list by category can confirm or rule out.',10),
   (N'NOI-ACCOUNTS',N'NOI_BEHIND',N'ALWAYS',N'Open the accounts behind the two largest categories',
    N'For the two categories that lowered NOI most, open the account detail for the same month and list the accounts with the largest difference from budget, noting any account with no approved mapping and whether the month is closed.',
    N'ANALYST',N'FIN-007',7,N'Posting in a different month from the budget may account for part of the difference, which the account detail can confirm or rule out.',20),
   (N'NOI-SAMPLE',N'NOI_BEHIND',N'HAS_EXCLUDED',N'List the properties with too small a budget to compare',
    N'List the properties left out because their budget NOI for the month is under 50,000, and read their NOI against budget again over a longer period.',
    N'ANALYST',N'FIN-007',7,NULL,30);
 END
 /* Phase 27 C8e and C8f: marketing channel value and vendor value. Added on their own so a database that already holds the earlier playbooks gets these without a reset. */
 IF NOT EXISTS(SELECT 1 FROM app.Playbook WHERE ConditionKind=N'MARKETING_CHANNEL')
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'MKT-WHERE-SPENT',N'MARKETING_CHANNEL',N'ALWAYS',N'Compare the costliest channel''s leads with its leases',
    N'For each of the channels that cost more per lead and convert fewer prospects to leases than the scope, list its spend, prospects, applications and executed leases for the period and note where its prospects stop.',
    N'ANALYST',N'MKT-002',14,N'The extra spend may sit in a channel whose prospects mostly stop before an application, which the counts by stage can confirm or rule out.',10),
   (N'MKT-ATTRIBUTION',N'MARKETING_CHANNEL',N'ALWAYS',N'Check how much of each channel''s period has had time to lease',
    N'For the same channels, note how many of the period''s applications are still open and how recent they are, and read the lease share again once those applications have had time to decide.',
    N'LEASING_MANAGER',N'MKT-002',14,N'A channel that looks weak may have recent applications that have not yet become leases, which the application dates can confirm or rule out.',20),
   (N'MKT-SAMPLE',N'MARKETING_CHANNEL',N'HAS_EXCLUDED',N'List the channels with too few prospects to compare',
    N'List the channels left out because they have fewer than 30 prospects or no spend, and read their cost per lead and lease share again over a longer period.',
    N'ANALYST',N'MKT-002',14,NULL,30);
 END
 IF NOT EXISTS(SELECT 1 FROM app.Playbook WHERE ConditionKind=N'VENDOR_VALUE')
 BEGIN
  INSERT INTO app.Playbook(PlaybookCode,ConditionKind,TriggerCode,Title,StepText,OwnerRoleCode,ExpectedMetricCode,ReviewDays,HypothesisText,SortOrder) VALUES
   (N'VEND-WHAT-DONE',N'VENDOR_VALUE',N'ALWAYS',N'Compare the vendor''s work orders with the others',
    N'For each of the vendors that cost more per completed work order and finish fewer within target than the scope, list its completed work orders for the period by priority and category with the cost and whether each met its target.',
    N'FACILITIES',N'EXP-010',14,N'The extra cost may sit in a few large or high-priority jobs rather than in every job, which a list by priority and category can confirm or rule out.',10),
   (N'VEND-MISSED',N'VENDOR_VALUE',N'ALWAYS',N'List the vendor''s work orders that missed their target',
    N'For the same vendors, list the completed work orders that missed their target with the days late, and confirm with the property team whether the delay was waiting on access, parts or approval before raising it with the vendor.',
    N'PROPERTY_MANAGER',N'EXP-010',14,N'Some late completions may have waited on access or approval rather than on the vendor, which the property team can confirm or rule out.',20),
   (N'VEND-SAMPLE',N'VENDOR_VALUE',N'HAS_EXCLUDED',N'List the vendors with too few work orders to compare',
    N'List the vendors left out because they completed fewer than 10 work orders, and read their cost per work order and on-time share again over a longer period.',
    N'ANALYST',N'EXP-010',14,NULL,30);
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
