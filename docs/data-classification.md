# Data classification and offline policy

Status: written in Phase 6a (E18-S03). All data in Campus Insights is fictional and synthetic, but the product is built as if it were not, so the rules below are the ones a real deployment would need.

## Classes

| Class | Examples | Where it may live in the browser | Lifetime |
| --- | --- | --- | --- |
| **Public shell** | Built scripts, styles, fonts, icons, the entry page, the web manifest | Service-worker precache (versioned) | Until the next release replaces it |
| **Device settings** | Theme, contrast, motion, text size, last persona, which sign-in groups were left open, which choose-app sections are closed, tools pinned in the other apps’ drawers (codes only, per app), the last open Workbench drawer (its code only) | `localStorage`, only through `shared/data/deviceStorage.ts` | Until the person clears it |
| **Session** | Access token | Memory only. The refresh token is an httpOnly cookie the script cannot read | Tab lifetime / token expiry |
| **Business data** | KPIs, dashboards, property and lease figures, scope and workspace payloads, anything from `/api/v1` | In memory only (the query cache). Never in the service worker, `localStorage`, `sessionStorage`, IndexedDB or the Cache API | Cleared on sign-out and on reload |
| **Diagnostics** | Error class, route name, build version | In memory, no business values, no internal keys | Tab lifetime |

## Row-level working lists (expansion batch 1)

The collections, turn board and maintenance pages list rows, where earlier pages only counted. The rules:

- A resident account is a code and a unit label. No name, contact detail or document is stored.
- Every list is for one property in the reader's scope and needs the page's own permission (`COLLECTIONS.WORK`, `OPERATIONS.READ`).
- These rows are business data: in memory only, never exported by these pages, never given to Winston.
- A page sent to a colleague carries its address and an optional note, never figures. It goes only to someone in the same access domain, who sees it with their own access.

## Review records and restricted risk data (expansion batch 3)

- Staffing is held by role and property: no employee is named and no individual pay exists.
- Safety incidents, inspections and claims are codes, dates and amounts: no names, narratives or documents. Evidence is a reference code. Reading them needs `RISK.READ`.
- Resident survey results are counts and sums; move-out reasons are codes. No free text from residents.
- Vendors, lenders, competitors and campaigns are fictional.
- `app.ReviewRecordLine`, `app.ReviewRecordEvent` and `app.ReviewRecordEvidence` hold the same kind of short typed text (a line description, a note, a document's title) and a reference code, never a file or a link; they are shown under the record's own scope.
- `app.ReviewRecord` holds short text typed by signed-in people (a title or a note). It is shown only to people whose own scope reaches the property or project.

## Resident records (Campus Living)

- A resident reads only their own record. The server resolves "me" from the token (`app.fnResidentSelf`); no Living route carries a resident, account or lease identifier, and none is returned.
- A resident account is still a code and a unit. Residents have a fictional given name only: no surname, phone number, email beyond the demonstration sign-in name, or photograph.
- Lease phase, tabs and dates are business data: in memory only, never in the service worker or device storage. Kept on the device: display settings, which phase introduction was seen (from CL5), tip progress, and the Home arrangement and pinned page addresses (CL13); no figure or text from the record.
- Touchpoints (`app.ResidentTouchpoint` and its events) are resident records: the title and body as sent, the wording version of an acknowledgement, and a reason the resident typed when they disputed or declined (up to 500 characters, shown only to that resident; audit entries record its length, never its text). A pulse keeps a rating from 1 to 5. Notification choices and quiet hours are per resident. Nothing here is cached by the service worker or kept on the device; only the signed-in resident can read it.
- Move-in records (`app.ResidentChecklist`, `app.MoveInBooking`, `app.ResidentInspection`) are resident records: an item's status, a reference code the resident typed (a policy or guarantor reference or a simulated-portal receipt, 4 to 24 characters; never a document or its number), a booked slot with its fast-pass code, and inspection answers (condition, a note up to 200 characters, a sample-photo code, never an image). Audit entries carry item and area codes, never a code or note. Slots belong to a property. Nothing here is cached by the service worker.
- Move-out records (`app.ResidentMoveOutCheck|ResidentMoveOutBooking|ResidentDeposit|ResidentDepositLine`, CL12) are resident records. The forwarding address is personal data: only its owner reads it, no staff query selects it and it is never audited. Staff see units with booked times for their scope, never a name or amount.
- Renewal records (`app.ResidentRenewalOffer`, `app.ResidentRenewalDecision`, `app.HouseholdRenewalMark`, CL11) are resident records: the rents offered, what the resident says they intend, an optional coded reason for leaving and the wording version. Roommates see only that someone has answered. Staff see counts for their scope, never a resident, home or property; the audit entry carries the answer code, not the reason.
- "Privacy and my data" (CL13) builds a CSV of the resident's own record on the server, from the same reads as their pages. It leaves out pickup, fast-pass and guest pass codes, holds nothing about another resident and no identifier, is sent `no-store`, and its audit entry carries only the row count. Once downloaded, the file is the resident's to look after.
- The resident access domain holds `LIVING.*` and nothing else, and no other domain holds it; staff see resident-facing signals only through the touchpoint and request records (CL7), never the resident's own pages.

## Responsibility and exception owners (collaboration C0)

`app.Responsibility` and `app.ExceptionAssignment` hold which staff member answers for a duty or an exception, and a short reason when one is passed on. Internal: seen only by staff who can already see the property, never by an outside audience, never exported, never cached by the service worker. A reason is free text of at most 300 characters and must not name a resident or prospect.

## Communication hub (collaboration C1)

`comm.Event` and `comm.Delivery` record what happened and who was told, on which channel and why. Internal. An event carries a title and a short summary of the record it is about, so it follows that record's access: it is checked when made and again when opened, and delivery activity never shows message text. `comm.Preference`, `comm.StaffSetting` and `app.Mute` are a person's own choices. `app.Absence` says who is away and who covers, seen by staff who would hand that person work; it holds dates only, never a reason. Email, text, push and Slack rows are simulated: nothing is sent and no address is used.

### Simulated Slack (collaboration SL1)

SL3 adds: events from the other apps, whose cards carry a headline, a property, a reference and, for standing conditions, a count (never a resident, prospect, guarantor, unit or amount); direct messages that say only which kind of thing is waiting, with a reference and a link; a daily summary of counts by kind; and shares, where the sharer's name (staff) and their own note of at most 200 characters are the only free text, shown to them before sending and kept in `comm.SlackOutbox`, never in the audit log.

`comm.SlackInstallation`, `comm.SlackChannelBinding`, `comm.NotificationPolicy`, `comm.SlackOutbox` and `comm.SlackMessageReference` are internal and administrator-only. No token is stored, only the name of where one would be kept. A card carries only its kind, a property code and name, a severity, a short reference, the as-of time and an in-app link: never a title, a person, an amount or any free text. The `slacksim` tables hold what would have been sent and exist on demonstration databases only.

SL2 adds `comm.SlackUserLink` (which workspace member is which person; no email address), `comm.SlackLinkState` (a hash of a one-time value), `comm.SlackInbox` (a press cut down to ids and the button, never message text) and `comm.SlackInteractionReceipt` (who pressed what and what came of it). Internal. A person sees only their own link. The signing secret comes from user-secrets and is never stored or logged. `slacksim.Member` holds staff display names for the pretend workspace. Retention of the inbox and receipts is not set yet (untuned).

SL4 adds commands, shortcuts, modals, App Home, link previews and turn channels. A reply or App Home lists a kind of record, a property, a reference, a due date and a link: never a title or an approval's amount. Staff names appear only in the reply to `who handles`, which only the asker sees. A link preview is the same for everyone in a channel (kind and reference); the only-you line adds property and status after the record's own read rule. One message can be copied from Slack into a record's conversation when a person chooses it (at most 1000 characters); it is then internal free text like any other message. Nothing typed into a command or a modal is kept in `comm.SlackInbox` or the audit log. `slacksim.Screen` and `slacksim.OpenTrigger`, and typed messages in `slacksim.Message`, exist on demonstration databases only.

SL5 adds channels shared with a vendor or a university partner, simulated (`comm.SlackExternalShare`, internal and administrator or approver only). This is the one place where words may leave for another organisation: only a publication staff wrote for that audience (C9), and only when the approved data scope is `TEXT`. With `NOTICE` the card is a reference, a reply-by date and a link. Internal thread text, resident or prospect details, codes and evidence are never posted; nothing written in the channel is read. A second person approves, the share has an end date, and ending it removes unsent cards. A withdrawn publication rewrites its card without the words.

## Conversations (collaboration C2)

`app.HeadsUp`, `app.KnockOnAlert` and `ops.KnockOnRule` (early warning) hold what staff say may happen and what one team was told about another's problem. Internal. A heads-up's text is free text that may hold personal detail: it follows property access, is never copied into the audit log, a notice, Slack or a model, and is not counted by person. An alert holds only counts, codes and names of vendors, projects and data feeds; an answer to it is used only in totals by rule.

`app.Cycle`, `app.CycleStep`, `app.CycleTemplateStep`, `app.Commentary` and `app.PartnerPackBlock` (operating cycles and commentary) are Internal. A step holds who is to do it and when; time taken is reported by step, never by person. Commentary is free text that can restate restricted figures: money subjects and summaries above a property need finance access, the writer is shown who can read, and the words are never copied into a notice, Slack, the audit log or a model. Only locked blocks without money subjects can be chosen for a partner pack, and the pack's second approval covers them.

`app.Publication` and `app.PublicationNote` (collaboration C9) are the only staff text written for people outside: Confidential. A vendor or partner reads the publications of their own job or package, an owner those of a vehicle they hold. An owner publication may hold a frozen copy of an approved snapshot, shown in the preview before publishing. Titles and text never go to audit events, notices or Slack.

`app.MeetingAttendee`, `app.MeetingTopic`, `app.DecisionRequest`, `app.DecisionView` and `app.DecisionEvent` (meetings and decisions) are Internal. A decision request, its views and history are read only by the people named on it and the decider’s cover; the decision register keeps the choice and reason. Titles, questions, notes and reasons are typed by people: they stay in the app, and Slack events carry a generic title or are kept in the app only.

`app.Incident` and its children (`.IncidentProperty`, `.IncidentRole`, `.IncidentLogEntry`, `.SituationReport`, `.IncidentTask`, `.IncidentCheck`, `.IncidentReview`) and `app.ResidentNotice` (incident command and resident notices) are internal, except an approved status line and a published notice, which residents read. Log entries, reports, review text and notice parts are free text that may hold personal detail: they follow property access, are never copied into the audit log, a notification or Slack, and the screens ask staff to name units, not people. "Reachable and safe" stores one time per person per incident and no location.

`app.Room`, `.RoomThread`, `.Announcement`, `.Acknowledgement`, `.AnnouncementQuestion`, `.DayEntry`, `.Checklist` and `.ChecklistTick` hold place pages, announcements and who has confirmed them, and the site team's day book and checks. Internal. Titles, messages, questions, answers and day book entries are free text that may hold personal detail: each follows property access, none is copied into the audit log or a model, and coverage is shown by property, never by person. A day book entry names a unit, never a resident. Only a published staff announcement's title may reach Slack; a resident or family one reaches only the store those people already read.

`app.CaseFile`, `.CaseLink`, `.CaseParticipant`, `.CaseEvent`, `app.Blocker`, `app.FigureQuestion` and `.FigureQuestionTarget` hold the cases staff run, what work is waiting on, and questions on figures with their answers. Internal; titles, causes, notes, questions and answers are free text that may hold personal detail, so each follows the property and record access, and none is copied into the audit log, Slack or a model.

`comm.Thread`, `comm.Message`, `comm.MessageRevision`, `comm.Mention`, `comm.Reaction` and `comm.ThreadRead` hold what people write on records and charts, earlier wording, who was named and how far each person has read. Internal, and free text: it may hold personal detail, so it follows the access of its record, is never cached on the device, copied into a notice, the audit log, Slack or a model. A withdrawn message is kept and shown as withdrawn.

## Offline behaviour

- The app shell opens offline (navigations fall back to `index.html`), shows a persistent "You are offline" note, and loads no figures. Figures load again when the connection returns.
- API calls are never answered by the service worker (`/api/` is denied in the navigation fallback and there is no runtime caching rule). A failed call shows the widget's error state; it never shows an older copy.
- "Data as of" stays visible on every widget, so a figure always says when it was computed.
- Nothing is queued for later. There are no offline writes in this product.

## Updates

The worker uses `registerType: 'prompt'`: a new version downloads in the background and the update banner offers "Update now". Nothing reloads by itself, so a half-chosen filter is never lost. Old precaches are removed on activation.

## Enforcement

- `pwa.config.ts` is the one place the worker is configured. `src/gates/pwa.test.ts` fails if a `runtimeCaching` rule or an `importScripts` file appears, if `/api/` stops being denied, or if the precache patterns could match data files.
- Campus Living community assistant (LVP5): one half-done common-area inspection may be kept on the device, per account, holding the area, list version and fine-or-problem answers only. No typed text, photo or name; it is removed when sent or discarded and the server checks it again on submit. No API response is cached.
- Campus Living community manager (LVP6): aggregates with a minimum group of 5, and no resident name. An escalated callback shows a unit number; a recovery reason and a low-rating note are the resident's own words to the team. Nothing is kept on the device and no API response is cached.
- `deviceStorage.ts` is the only way to reach browser storage (checked by the architecture gate).
- The CSP allows only the app's own origin plus the configured API origin (`vite.config.ts`).

## Mycroft (M1 to M8)

- **Captured columns.** Mycroft copies only the columns listed on Mycroft, Sources: codes, dates, counts and amounts. Free text, personal data, resident records and Mycroft's own tables are never captured (`src/gates/mycroftCapture.test.ts` keeps the allow-list so).
- **Findings and evidence.** A finding holds a title and summary written from fixed templates and structured readings (metric, actual, threshold, numerator, denominator). It never copies a source row. A person sees it only through their audience row, inside their scope, with the permission its evidence needs.
- **Hint payload class.** A live hint is a finding's public id and a fixed kind code, nothing else: no figure, no text, no name. The browser reads the authorised view over REST after a hint, so a missed or forged hint reveals nothing.
- **Change feed.** `mycroft.ChangeFeed` rows name a person, a fixed kind and an entity's public id. The cursor a client holds is opaque; the console shows only counts and the age of the oldest row.
- **Administrator's console.** Settings hold fixed codes and booleans. Audit rows (`mycroft.AdminAudit`) name the person, an action code and a target code, never a value that is personal. Delivery lists show display names of staff the administrator already sees on findings; never an email address or an internal key.
- **AI payload class.** Mycroft sends nothing to a language model today. When narrative arrives (M9) the payload will be a finding's structured evidence, codes and numbers only: never source rows, comments, names or resident data. Winston's own tools are governed as above.
- **Offline.** No Mycroft response is cached by the service worker.

## Frozen snapshots

A snapshot stores the rows of one dashboard table as they were (property names and figures, never resident records or internal keys) in `app.PageSnapshot`. It is readable only by someone who may see every property it covers and holds the page's permission, and is immutable once kept.

## Sharing, decisions and following (R8)

- `app.AnnotationReply`, `app.Decision` and `app.Follow` hold what people write or choose. A reply is read by whoever can read its note; a decision with a property by everyone with that property, otherwise by its author; a follow only by its owner.
- A page collection and a shared saved view hold links and filters, never figures. Opening one applies the reader's own access.
- A saved DataScope analysis also keeps a description, intended use and notes that its readers see, and its earlier arrangements (the owner only). Shared with a team, it is readable, discussable and listed only for the holders of that role.
- Exports (action register, built reports, minutes, calendar) are built by the server for the caller and sent with `no-store`.
- On the device only, per user: the time of the last visit, the pinned compare properties (public ids) and kept report-builder choices. Pack commentary is typed into the page for printing and is not stored.

- Resident communications (`app.ResidentBroadcast`, CL7) record who on staff sent which catalogue template to which audience (kind and code, a property and a size), who approved it and when. They hold no resident name and no free text; audit entries carry codes and counts only. Not cached by the service worker.

## Industry expansion V2 data

All synthetic. Contact history and lost reasons (`dw.FactLeadContact`, `dw.FactLeadLoss`) hold codes and times against a prospect code: no names, addresses, phone numbers or message text. Read-only to the API, scoped by property, never cached by the service worker.

A review hand-off (V2m) writes one message to the holder of a duty at the property, only if they may open that review: the record's title, the property name and a link. Hand-offs about an account's money stay in the app; the others may post a simulated Slack card holding the property, a reference and a link, never the title.

Screening (`dw.FactApplicationCheck`) is restricted: its own permissions (`SCREENING.READ|WORK|APPROVE`), result and flag codes only, no document, score, income figure or personal detail.

### V2 entries from other apps (V2l)

Residents' asks (arrival, cancellation, roommate preferences, room change, add-ons), prospects' group enquiries and the desk's lost-lead reasons are `app.ReviewRecord` rows. A resident sees only their own; staff see those of properties in their scope. Notes and organisation names are not written to the audit log. All synthetic.

## Industry expansion V3 data

All synthetic. New facts are read-only to the API; what a person records is an `app.ReviewRecord` row. Never cached by the service worker.

Property tax (`dw.FactTaxAssessment`) holds assessed values, rates and appeal dates per property: no payment detail and no tax identifier.

Cash, reserves and hedges (`dw.FactCashWeek`, `dw.FactReserve`, `dw.FactRateHedge`): weekly totals and caps against a property and owning entity. No account number, bank or payment instruction, and the app moves no money.

Deals (`dw.FactDeal`, `FactDealStage`, `FactDealDiligence`, `FactComparableSale`) are restricted: their own permissions (`DEALS.READ|WORK|APPROVE`), fictional targets, no counterparty or person. Scoped by an anchor property.

Management agreements (`dw.FactAgreement*`, `FactServiceResult`, `FactOnboardingTask`, `FactOwnerRequest`): fictional owners, fees, service results and request topics as codes. No contract text or contact.

Emergencies (`dw.FactEmergencyEvent`, `FactEventDay`, `FactHazardExposure`, `FactContinuityPlan`): events, beds and amounts per property. No person affected is named, and the app sends no alert.

Energy (`dw.FactEnergyYear`, `FactWaste`, `FactEnergyProject`): building totals a year. No resident or unit consumption. Limits are fictional.

Licences and rules (`dw.FactLicence`, `FactTrainingCoverage`, `FactRuleChange`): dates and counts by role. No person is named and no training record is held.

Furniture and unit reports (`dw.FactFurniture`, `FactUnitIssue`): a unit code and coded report kinds. No resident, health detail or free text.

Openings (`dw.FactOpening*`, `FactPunchWeek`): programme items, forecasts, unit labels and counts of signed beds. No leaseholder is named.

Exception rules for the V3 reviews count records and facts per property; an exception holds a count and a property, never a deal name, owner or unit.

A technician's unit record holds a unit code, a kind and a short note that asks for no names or contact details. The late-openings read holds counts per property.

Hand-offs about deals, fee disputes and rate hedges stay in the app and post nothing to Slack.

Fees and listings (`dw.FactFee`, `FactListingCheck`, `FactDisclosureRule`): prices and counts by property. No resident is named. Disclosure rules are fictional.

Service requests (`dw.FactServiceRequest`): topic, channel and times. No resident and no message text.

Programmes (`dw.FactProgrammeEvent`): counts and cost by event. No resident is named.

Handover, saved answers and roll-outs (`app.HandoverPack`, `.KnowledgeNote`, `.CaseTemplateSaved`, `.RollOut`): internal, staff only. Notes, reasons, questions and answers are free text that may hold personal detail; they follow property access and are not copied into the audit log, Slack or a model, except that Winston may quote a saved answer to someone who can read it. Health measures are counts and lengths by property or kind, never by person.

Public reviews (`dw.FactPublicReview`, `FactReviewTheme`): invented star ratings and theme codes. No review text and no reviewer.

Conduct (`dw.FactConductCase`): restricted. Codes by building; no resident, narrative or health information. Counts only above one property. Sends nothing to Slack.

Accommodation requests (`dw.FactAccommodation`): restricted. Type, stage, dates and outcome code only; no diagnosis, document or reason. Sends nothing to Slack.

Network service (`dw.FactNetworkService`, `FactNetworkDay`, `FactNetworkTicket`): building-level samples and counts. No device, address or traffic is identified.

Access and security (`dw.FactSiteSpot`, `FactSiteFault`, `FactLockout`, `FactAccessKey`, `FactPatrolWeek`): places, times and counts. No person, unit or movement record; the plan is schematic.

Shared services (`dw.FactServiceWork`, `FactWorkStep`, `FactTeamQueue`): team and step totals. No person is recorded, so it cannot be used to watch an individual.

Controls (`dw.FactControl`, `FactControlTest`, `FactControlFinding`): restricted. Invented controls and counts; no person is named.

Stores and suppliers (`dw.FactStockItem`, `FactSupplierOrder`, `FactTurnKit`, `FactWarrantyCover`, `FactToolAsset`, `FactToolOutage`, `FactWaitingWork`): parts, invented suppliers and counts. No person is named.

Campus intelligence (`dw.FactCampusDate`, `FactHousingRule`, `FactAdmissionSignal`, `FactCampusBedYear`, `FactShuttleDay`, `FactShuttleHour`, `FactPropertyAccess`, `FactCampusEvent`, `FactCampusSafetyMonth`): campus and property level only. Nothing identifies or tracks a student.

V4 exception rules hold counts by property. None reads the conduct, accommodation or control tables.

An accommodation request from a resident holds what is asked (a coded choice) and an optional note, read only by accommodation roles. The form asks the resident to leave out medical details.

The opportunity board (V5a) holds nothing of its own: it shows lease codes, property names and amounts already on the source reviews, under each source's permission.

The benchmark workbench (V5d) shows property and region measures already on the finance and occupancy pages, under the same permissions.

Field checks (V5e) hold a unit code, item and condition codes, who checked and when. There are no photos, files or free text, and nothing about residents. They are read online only and are in no cache.
