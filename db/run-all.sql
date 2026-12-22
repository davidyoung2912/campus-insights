/*
  Campus Insights - run everything from SSMS or Azure Data Studio (db/run-all.sql).
  Needs SQLCMD mode (SSMS: Query > SQLCMD Mode) and a query window connected to the CampusInsights database. The :r lines are paths relative to
  this file's folder; if your tool resolves them elsewhere, set the folder with :setvar below, or just run the files one at a time in this order:
      00-drop-all.sql (test databases only: destroys all data), 01-schema.sql, seed/01 to 15 in order, 02-verify.sql, mycroft-capture-sim.sql, mycroft-simulator.sql, then 03-roles.sql (optional). The list is db/reset-manifest.json.
  From a command line, prefer reset-db.ps1.
*/
:setvar DbFolder "."
:r $(DbFolder)/00-drop-all.sql
:r $(DbFolder)/01-schema.sql
:r $(DbFolder)/seed/01-synthetic-seed.sql
:r $(DbFolder)/seed/02-collaboration.sql
:r $(DbFolder)/seed/03-pricing-collections.sql
:r $(DbFolder)/seed/04-turns-maintenance.sql
:r $(DbFolder)/seed/05-supply-utilities.sql
:r $(DbFolder)/seed/06-market-experience.sql
:r $(DbFolder)/seed/07-capital-close.sql
:r $(DbFolder)/seed/08-people-risk.sql
:r $(DbFolder)/seed/09-living.sql
:r $(DbFolder)/seed/10-touchpoints.sql
:r $(DbFolder)/seed/11-resident-comms.sql
:r $(DbFolder)/seed/12-move-in.sql
:r $(DbFolder)/seed/13-mycroft.sql
:r $(DbFolder)/seed/14-playbooks.sql
:r $(DbFolder)/seed/15-constituents.sql
:r $(DbFolder)/seed/16-family-invitations.sql
:r $(DbFolder)/seed/17-family-tasks.sql
:r $(DbFolder)/seed/18-family-money.sql
:r $(DbFolder)/seed/19-family-movein.sql
:r $(DbFolder)/seed/20-vendors.sql
:r $(DbFolder)/seed/21-crew-jobs.sql
:r $(DbFolder)/seed/22-crew-field.sql
:r $(DbFolder)/seed/23-crew-review.sql
:r $(DbFolder)/seed/24-crew-batches.sql
:r $(DbFolder)/seed/25-leasing-content.sql
:r $(DbFolder)/seed/26-leasing-tours.sql
:r $(DbFolder)/seed/27-leasing-prospect.sql
:r $(DbFolder)/seed/28-leasing-funnel.sql
:r $(DbFolder)/seed/29-connect-agreements.sql
:r $(DbFolder)/seed/30-connect-packages.sql
:r $(DbFolder)/seed/31-connect-obligations.sql
:r $(DbFolder)/seed/32-connect-relay.sql
:r $(DbFolder)/seed/33-connect-room.sql
:r $(DbFolder)/seed/34-living-daily.sql
:r $(DbFolder)/seed/35-living-community.sql
:r $(DbFolder)/seed/36-living-community-life.sql
:r $(DbFolder)/seed/37-living-renewal.sql
:r $(DbFolder)/seed/38-living-moveout.sql
:r $(DbFolder)/seed/39-leasing-personas.sql
:r $(DbFolder)/seed/40-leasing-discovery.sql
:r $(DbFolder)/seed/41-leasing-applications.sql
:r $(DbFolder)/seed/42-leasing-parties.sql
:r $(DbFolder)/seed/43-leasing-support.sql
:r $(DbFolder)/seed/44-leasing-desk.sql
:r $(DbFolder)/seed/45-leasing-tour-day.sql
:r $(DbFolder)/seed/46-leasing-manager.sql
:r $(DbFolder)/seed/47-leasing-marketing.sql
:r $(DbFolder)/seed/48-living-personas.sql
:r $(DbFolder)/seed/49-living-resident-gaps.sql
:r $(DbFolder)/seed/50-living-household.sql
:r $(DbFolder)/seed/51-living-desk.sql
:r $(DbFolder)/seed/52-living-assistant.sql
:r $(DbFolder)/seed/53-living-manager.sql
:r $(DbFolder)/seed/54-family-personas.sql
:r $(DbFolder)/seed/55-family-sharing.sql
:r $(DbFolder)/seed/56-family-supporter.sql
:r $(DbFolder)/seed/57-family-delegate.sql
:r $(DbFolder)/seed/58-family-guarantor.sql
:r $(DbFolder)/seed/59-family-payer.sql
:r $(DbFolder)/seed/60-responsibility.sql
:r $(DbFolder)/seed/61-communication.sql
:r $(DbFolder)/seed/62-slack.sql
:r $(DbFolder)/seed/63-threads.sql
:r $(DbFolder)/seed/64-cases.sql
:r $(DbFolder)/02-verify.sql
:r $(DbFolder)/mycroft-capture-sim.sql
:r $(DbFolder)/mycroft-simulator.sql
:r $(DbFolder)/slack-sim.sql
:r $(DbFolder)/03-roles.sql
