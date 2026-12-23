import { cards, faqs, moments } from '../../domain/agents/types'
import { links, next, theme, walk, way } from '../../domain/collaboration/types'

/**
 * Collaboration told for the whole suite: a core feature of Campus One. Each app's own page is in features/about/domain/collaboration/. Everything labelled Built exists in
 * the demonstration; Slack is a simulation and nothing leaves the app. Kept honest by src/gates/aboutCollaboration.test.ts.
 */

export const SUITE_COLLAB_LEAD = 'Student housing is run by many people who rarely sit together: residents and their families, leasing and building teams, vendors, university partners, finance and asset staff. Campus One treats working together as part of the product, not as something that happens around it.'

export const SUITE_COLLAB_WHY: readonly string[] = [
  'One problem is often seen by five roles, and each sees only its own part.',
  'When everyone can see an exception, nobody is sure it is theirs.',
  'A chat tool that cannot see the record turns every conversation into a screenshot.',
  'Residents, vendors and partners get silence, or see more than they should.',
  'The same story is written again for every meeting and pack.',
  'Work stalls when someone is away, changes role or leaves.',
]

export const SUITE_COLLAB_MODEL: readonly { title: string; text: string }[] = [
  { title: '1. A record', text: 'Something real: a request, a unit, a finding, a figure, a job, an agreement.' },
  { title: '2. An owner', text: 'One person with a backup and a time to respond, chosen from people who already have access.' },
  { title: '3. A conversation', text: 'On that record, with an internal side and, where someone outside is involved, a separate shared side.' },
  { title: '4. One decision about who hears', text: 'Every app raises events; one set of rules decides who is told, how, and records that it happened.' },
  { title: '5. A next step', text: 'A blocker, a case, a decision or an action with a date, visible to whoever is waiting.' },
  { title: '6. A memory', text: 'What was learned is kept: saved answers, seen-before cases and hand-over packs.' },
]

export const SUITE_COLLAB_PRINCIPLES = cards([
  ['Every open item has one owner and a date', 'A person, with a named backup. A missed time escalates to one named person, not a crowd.'],
  ['Talk lives on the thing it is about', 'Every record and chart can be discussed where it is.'],
  ['Campus One is the record; Slack is a surface', 'A message or reaction never changes a record or approves anything by itself.'],
  ['Audiences stay apart', 'A resident, vendor or partner reads only what was addressed to them, in their own app. Internal talk can never move to their side.'],
  ['One event, one decision about who hears', 'No app sends its own notices around the hub.'],
  ['Interrupt only when someone must act', 'Everything else waits to be read, and says why it reached you.'],
  ['Say what is simulated', 'Every Slack, email, text and push surface says that nothing was sent.'],
  ['Describe work, never rank people', 'Measures are about ownership and flow. No presence history, no league tables.'],
])

export const SUITE_COLLAB_MOMENTS = moments([
  ['A leak in a bedroom', 'A resident emails, a desk relays it and a vendor is called from memory.', 'One record: owned at once, followed in the resident’s app, worked in Campus Crew, seen by the property team.'],
  ['Late turns', 'Leasing keeps selling beds that will not be ready.', 'A knock-on alert reaches leasing while there is still time.'],
  ['A university asks about a number', 'A spreadsheet is emailed and re-emailed.', 'One definition on both sides, a comment in the evidence room and one answer.'],
  ['A family member helps with move-in', 'Forwarded screenshots.', 'A delegate role the student gives, with only arrival-day information.'],
  ['A regional change', 'Head office announces and cannot tell who saw it.', 'One announcement, approved by a second person, confirmed by property.'],
  ['Someone leaves', 'Open work waits for someone to notice.', 'A hand-over pack that the successor accepts.'],
])

export const SUITE_COLLAB_THEMES = [
  theme('responsibility', 'Responsibility and routing', 'Nothing is everyone’s job.', [
    way('A map of who answers', 'Built', 'Duties by place with a primary and a backup.', ['Leasing, renewals, turns, maintenance, collections, front desk, community, vendors, data, partner and more', 'Only people with access can be named', 'Gaps are listed before an exception finds them']),
    way('Response times and escalation', 'Built', 'Owned exceptions and requests carry a time to respond by severity.', ['Starting values, untuned', 'A missed time moves to the backup, then one manager at a time', '“Not mine” returns it and is counted']),
    way('Cross-app hand-offs', 'Built', 'A duty can be addressed from any staff app.', ['Accept or return', 'Neither side sees the other’s screens', 'Front desk to maintenance without a phone call']),
  ]),
  theme('hub', 'One hub, one inbox', 'Events in, one decision about who hears.', [
    way('Communication hub', 'Built', 'Every app’s business events go through one catalogue with routing, deduplication and a delivery record.', ['An event is written with the change that caused it', 'Recipients are checked again when a message is opened', '“Was this person told?” can be answered without showing the message']),
    way('One inbox', 'Built', 'Needs me, Waiting on others, Coming up, For information.', ['Act from the row', 'Cover while away', 'Preferences by kind and channel; action items cannot be muted in the app']),
    way('Updates for residents, families, vendors and partners', 'Built', 'Constituent apps get plain status, not the staff inbox.', ['Made only from the person’s own records', 'No internal owner names', 'No staff talk']),
    way('Live hints', 'Built', 'A screen learns that something changed without being told what.', ['Hints carry no content', 'A change cursor means a missed hint loses nothing', 'Saving over a newer change is refused']),
  ]),
  theme('conversation', 'Conversations on everything', 'Internal and shared, never mixed.', [
    way('One thread system', 'Built', 'On exceptions, findings, actions, cases, review rows, properties and more.', ['Replies, mentions and questions with a date', 'A message can become an action', 'Edit and withdraw keep history']),
    way('Internal and shared sides', 'Built', 'Two separate sides, labelled as well as coloured.', ['A message is never moved from internal to shared', 'Resident, vendor, partner and applicant messages keep their own limits', 'A shared thread closes with its relationship']),
    way('Charts and figures', 'Built', 'Comment on a chart point, ask about a KPI, send a page with its filters.', ['The answer stays on the figure', 'The reader sees their own scope', 'A warning before sending to someone who cannot see it']),
    way('Places and announcements', 'Built', 'Standing pages for properties and duties, and announcements with read and confirm.', ['Membership follows access', 'Coverage by property, never by person', 'Two people for company-wide or outward']),
  ]),
  theme('problems', 'Solving things together', 'When one role cannot.', [
    way('Cases', 'Built', 'One lead, participants, stages, a timeline and an outcome.', ['Holds exceptions, findings, actions, questions and decisions', 'Each item keeps its own access', 'Templates for common problems']),
    way('Blockers and early warning', 'Built', 'Blocked says on what; a horizon and knock-on alerts say what is coming.', ['The blocker is told and sees who waits', '14, 30 and 90 day views', '“May affect”, never a claimed cause']),
    way('Incidents and notices', 'Built', 'Roles, reports, tasks and a log, with approved wording for residents.', ['Not an alarm system', 'No location tracking', 'After-action review']),
    way('Roll-outs', 'Built', 'One change across many properties with a progress grid.', ['One owner', 'Each property’s state', 'Visible to whoever waits']),
  ]),
  theme('rhythm', 'The company’s rhythm', 'So meetings start from what happened.', [
    way('Cycles and commentary', 'Built', 'Month close, renewal review, investor pack, budget, turn season, renewal campaign.', ['Steps open when dependencies are done', 'Commentary written once, reviewed and locked', 'Packs take only chosen blocks']),
    way('Meetings and decisions', 'Built', 'Agendas that carry over, decision requests with options and views.', ['Actions need an owner and date', 'Minutes reach those affected', 'No approval given from a chat card']),
    way('Publishing outward', 'Built', 'Vendors, university partners and owners see what was deliberately published.', ['Preview as they will see it', 'Withdrawable', 'Each audience reads its own door']),
    way('Memory and health', 'Built', 'Hand-over packs, saved answers, search, Winston catch-up and collaboration measures.', ['Winston reads no free text people wrote about cases', 'Measures describe the process', 'Nothing ranks a person']),
  ]),
]

export const SUITE_COLLAB_SLACK = {
  lead: 'Many teams already talk in Slack. Campus One is built to meet them there without letting chat become the record. In the demonstration the workspace is simulated: the product behaves as if it were talking to Slack, and nothing leaves the app.',
  does: [
    way('Cards with the minimum', 'Built', 'A card says what kind of thing happened and where to open it.', ['No titles or free text', 'Restricted subjects are never sent', 'A critical item never relies on Slack alone']),
    way('Safe actions', 'Built', 'Acknowledge or take an item from the card.', ['Every press rechecks signature, link, role, scope, state and version', 'The thread and card update', 'No approvals']),
    way('Commands and shortcuts', 'Built', '/campus commands, message shortcuts, modals, App Home and link previews.', ['Who handles this, my work, heads-up, follow-up, incident', 'Previews stay generic until access is confirmed', 'Built on the same services as the screens']),
    way('Channels, digests and sharing', 'Built', 'Duty, property, turn and incident channels, daily summaries and Share to Slack with a preview.', ['Temporary channels are archived', 'Direct messages for your own assignments', 'Channel health and replay for administrators']),
    way('Shared channels with partners', 'Built', 'One vendor and one university in a simulated Slack Connect.', ['Proposed by one person, approved by another', 'Only publications post there', 'Withdrawing rewrites or cancels the card']),
    way('A real Slack workspace', 'Proposed', 'The adapter seam exists; only the simulation is connected.', ['Would need installation and approval', 'No outbound traffic exists today', 'Every limit above would stay']),
  ],
}

export const SUITE_COLLAB_JOURNEYS = [
  walk('A leak, end to end', 'Five apps and one record. Fictional property and people.', [
    ['Campus Living', 'The resident reports it and follows it on their own thread.'],
    ['Campus Insights', 'The maintenance duty owns it with a time to respond.'],
    ['Simulated Slack', 'A supervisor takes it from a minimal card.'],
    ['Campus Crew', 'The vendor accepts, asks about access and records the visit.'],
    ['Campus Insights', 'A blocker, then a case if a second unit is affected.'],
    ['Campus Living', 'The resident sees the status and rates the result.'],
  ]),
  walk('Ready for move-in', 'Turns, leasing, family and arrival.', [
    ['Campus Crew', 'Turn crews mark units done or for rework.'],
    ['Campus Insights', 'The turn board shows readiness and raises what is late.'],
    ['Campus Leasing', 'The leasing manager hears which signed beds may be affected.'],
    ['Campus Living', 'The resident books an arrival hour and confirms their checklist.'],
    ['Campus Family', 'A delegate helps on arrival with only what the student gave.'],
  ]),
  walk('A partner report', 'From commentary to a university.', [
    ['Campus Insights', 'Property teams write commentary once and it is reviewed and locked.'],
    ['Campus Insights', 'A pack takes only chosen blocks and a second person approves it.'],
    ['Campus Connect', 'The partner reads it and comments in the evidence room.'],
    ['Campus Insights', 'The partnership team answers once, and both sides see it.'],
  ]),
  walk('A storm night', 'Coordination after emergency services, never instead of them.', [
    ['Campus Insights', 'An incident is declared with roles and a task board.'],
    ['Campus Insights', 'Staff acknowledge they are reachable, with no location.'],
    ['Campus Living and Family', 'An approved plain-language notice appears.'],
    ['Campus Insights', 'A log and review turn into playbook changes.'],
  ]),
]

export const SUITE_COLLAB_MATRIX = links([
  ['Residents and household', 'Requests, status, notices, roommate items', 'Their app, shared threads', 'Internal talk, analysis, other residents'],
  ['Family', 'Tasks, notices within consent', 'Their app', 'Maintenance, messages, daily life'],
  ['Prospects', 'Answers, tours, application messages', 'Their app, shared thread', 'Lead history, staff notes'],
  ['Vendors and crews', 'Their jobs, questions, reviews, publications', 'Their app and one simulated shared channel', 'Other vendors, findings'],
  ['University partners', 'Approved packages, obligations, comments', 'Evidence room and one simulated shared channel', 'Any resident, small counts'],
  ['Owners and investors', 'Approved reports and publications', 'A section in Campus Insights', 'Working figures, staff talk'],
  ['Staff', 'Everything their role covers', 'Inbox, threads, cases, cycles, simulated Slack', 'Anything outside their scope'],
])

export const SUITE_COLLAB_SAFEGUARDS: readonly string[] = [
  'The server enforces each audience on its own endpoints; hiding a button is never the control.',
  'Responsibility, cases, threads and shares grant no access.',
  'Internal messages can never be moved to a resident, vendor or partner.',
  'Outward and company-wide messages need a second person.',
  'No approval or money decision happens from a chat card.',
  'Message text never goes into a notice or the audit log, and Slack cards carry no free text.',
  'No presence history, private direct messages or per-person ranking.',
  'Not an emergency service: call 911 or your local service first.',
  'Email, text, push and Slack are simulated. Everything on screen is fictional.',
]

export const SUITE_COLLAB_NEXT = next([
  ['A connection to real Slack', 'Proposed', 'The seam is built; only the simulation is connected.'],
  ['Real delivery of email, text and push', 'Partly built', 'Choices and logs exist; nothing is sent.'],
  ['The five proposed apps joining', 'Proposed', 'Capital, Projects, Talent, Marketplace and Safety have no accounts yet; their pages show how they would take part.'],
  ['Winston summarising conversations', 'Proposed', 'Needs a decision about reading what people wrote, and evaluation cases.'],
  ['Proof that it works', 'Proposed', 'Measures show the mechanism in the demonstration; benefits are assumptions until tried with real users.'],
])

export const SUITE_COLLAB_FAQ = faqs([
  ['Is this a chat product?', 'No. It is coordination around the records the business already runs on. Chat is one surface.'],
  ['Do we have to use Slack?', 'No. Everything reaches the inbox; Slack is optional and simulated here.'],
  ['Can a resident or partner read staff discussion?', 'No. The two sides are separate stores of access and labelled apart.'],
  ['Has it been proven?', 'No. It is a demonstration on fictional data, and the pain points are design assumptions to be tested.'],
])
