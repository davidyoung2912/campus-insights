/**
 * The personas of the persona catalogue (docs/CampusOne_Complete_Persona_12_Must_Have_Feature_Wins.md) that have no demonstration account yet, for Campus Living, Family, Crew,
 * Leasing and Connect. Front end only: each is a preview with its own menu, chosen on the app's sign-in page. Those with accounts (the resident stages, guarantor, payer,
 * emergency contact, the three vendor roles, visitor and verified prospect, housing director and facilities) are not repeated here. Campus Insights has an account for all sixteen.
 * `areas` is the left menu between Home and Me; its numbers are the persona's ranked features.
 */
export type PreviewProductId = 'living' | 'family' | 'crew' | 'leasing' | 'connect'

export interface PreviewArea { key: string; label: string; blurb: string; features: readonly number[] }

export interface PreviewPersona {
  code: string
  app: PreviewProductId
  name: string
  story: string
  intro: string
  goals: readonly string[]
  firstSteps: readonly [string, string, string]
  includes: readonly string[]
  excludes: readonly string[]
  areas: readonly PreviewArea[]
}

export const PREVIEW_PRODUCT_IDS: readonly PreviewProductId[] = ['living', 'family', 'crew', 'leasing', 'connect']

export const PREVIEW_PERSONAS: readonly PreviewPersona[] = [
  {
    code: 'le02', app: 'leasing', name: 'Applicant or co-applicant', story: 'Completing an application',
    intro: 'You are completing an application and want to know what is still outstanding.',
    goals: ['Finish without repeating yourself', 'Know what is missing', 'Reach a lease with no surprises'],
    firstSteps: ['Resume your application', 'Check what is still missing', 'Read the terms and fees'],
    includes: ['Your own application tasks and confirmed status'],
    excludes: ['Screening decisions', 'Other applicants’ information'],
    areas: [
      { key: 'apply', label: 'Apply', blurb: 'Start, verify and complete.', features: [1, 2, 3, 7] },
      { key: 'documents', label: 'Documents', blurb: 'Submit, invite and sign.', features: [4, 5, 9] },
      { key: 'reporting', label: 'Status', blurb: 'Where it stands and what was decided.', features: [6, 8, 12] },
      { key: 'money', label: 'Fees', blurb: 'Payments, terms and charges.', features: [10, 11] },
    ],
  },
  {
    code: 'le03', app: 'leasing', name: 'Family supporter on a tour', story: 'Helping a student choose',
    intro: 'You are helping a student compare places and attend a tour, without taking over their account.',
    goals: ['Compare with them', 'Understand the real cost', 'Respect their privacy'],
    firstSteps: ['Look at the shared shortlist', 'Read the cost guide', 'Plan the tour together'],
    includes: ['Public property content and what the prospect shares'],
    excludes: ['Application status and lease documents', 'Payments and resident data'],
    areas: [
      { key: 'tour', label: 'Tour', blurb: 'Touring together.', features: [1, 5, 6, 8] },
      { key: 'browse', label: 'Compare', blurb: 'Shortlist, costs and questions.', features: [2, 3, 4] },
      { key: 'learning', label: 'Guarantor', blurb: 'What comes next.', features: [7, 12] },
      { key: 'ask', label: 'Contact', blurb: 'Privacy, contact and notices.', features: [9, 10, 11] },
    ],
  },
  {
    code: 'le04', app: 'leasing', name: 'Leasing consultant', story: 'Follows up and books tours',
    intro: 'You respond to prospects, follow up and move them towards an application.',
    goals: ['Answer quickly', 'Never lose a lead', 'Book the right tour'],
    firstSteps: ['Open your lead inbox', 'Work the follow-up queue', 'Confirm today’s tours'],
    includes: ['Prospects and funnel state for your assigned properties'],
    excludes: ['Unrelated properties', 'Screening detail'],
    areas: [
      { key: 'workforce', label: 'Leads', blurb: 'Inbox, ownership and context.', features: [1, 2, 3] },
      { key: 'respond', label: 'Follow up', blurb: 'Queue, timeline and next steps.', features: [4, 5, 9, 10] },
      { key: 'tour', label: 'Tours', blurb: 'Sharing, tours and handoff.', features: [6, 7, 8] },
      { key: 'reporting', label: 'Quality', blurb: 'Activity and coaching.', features: [11, 12] },
    ],
  },
  {
    code: 'le05', app: 'leasing', name: 'Tour coordinator', story: 'Runs tour day',
    intro: 'You make sure each tour is safe, prepared and recorded.',
    goals: ['Every visitor expected', 'Every unit ready', 'Every outcome captured'],
    firstSteps: ['Check today’s roster', 'Confirm the model unit is ready', 'Record outcomes'],
    includes: ['Your tour roster and assigned visitor details'],
    excludes: ['Unrelated prospect records', 'Resident information'],
    areas: [
      { key: 'tour', label: 'Today', blurb: 'Roster, check-in and route.', features: [1, 2, 3, 4] },
      { key: 'oversight', label: 'Access', blurb: 'Credentials, entry and readiness.', features: [5, 6, 7] },
      { key: 'respond', label: 'Outcomes', blurb: 'Results, no-shows and exceptions.', features: [8, 9, 10] },
      { key: 'handover', label: 'Closeout', blurb: 'Messages and end of day.', features: [11, 12] },
    ],
  },
  {
    code: 'le06', app: 'leasing', name: 'Leasing manager', story: 'Leads leasing results',
    intro: 'You watch the funnel, the team and the plan to recover lost demand.',
    goals: ['See where demand is lost', 'Match people to inventory', 'Prove the plan worked'],
    firstSteps: ['Open the funnel', 'Check response times', 'Review exceptions'],
    includes: ['Leasing data for your assigned properties and teams'],
    excludes: ['Applicant-sensitive records', 'Properties outside your scope'],
    areas: [
      { key: 'reporting', label: 'Funnel', blurb: 'Coverage and conversion.', features: [1, 2, 3] },
      { key: 'workforce', label: 'Team', blurb: 'Response, capacity and fallout.', features: [4, 5, 6] },
      { key: 'oversight', label: 'Policy', blurb: 'Offers, sources and peers.', features: [7, 8, 9] },
      { key: 'plan', label: 'Recovery', blurb: 'Exceptions, plans and briefs.', features: [10, 11, 12] },
    ],
  },
  {
    code: 'le07', app: 'leasing', name: 'Marketing manager', story: 'Creates qualified demand',
    intro: 'You manage property content, campaigns and lead quality.',
    goals: ['Accurate listings', 'Spend that pays back', 'Qualified leads'],
    firstSteps: ['Check listing quality', 'Review spend and pacing', 'Look at lead quality'],
    includes: ['Public listing content and campaign measures for your properties'],
    excludes: ['Applicant screening', 'Resident private data'],
    areas: [
      { key: 'documents', label: 'Content', blurb: 'Listings and landing pages.', features: [1, 3, 7] },
      { key: 'respond', label: 'Campaigns', blurb: 'Sources, tests and calendar.', features: [2, 6, 11, 8] },
      { key: 'money', label: 'Spend', blurb: 'Pacing and attribution.', features: [4, 12] },
      { key: 'reporting', label: 'Audience', blurb: 'Quality, reputation and preferences.', features: [5, 9, 10] },
    ],
  },
  {
    code: 'lv02', app: 'living', name: 'Roommate', story: 'Shares the home, not the account',
    intro: 'You share the home with a resident and coordinate what the household chooses to share.',
    goals: ['Sort out shared living', 'Keep private things private', 'Know what is happening'],
    firstSteps: ['Join your household', 'See what is shared with you', 'Check building notices'],
    includes: ['The household details and tasks shared with you'],
    excludes: ['Another person’s lease, payments or messages'],
    areas: [
      { key: 'workforce', label: 'Household', blurb: 'Membership, view and messages.', features: [1, 2, 10] },
      { key: 'jobs', label: 'Together', blurb: 'Board, requests and bookings.', features: [3, 4, 5] },
      { key: 'move-in', label: 'Move-in', blurb: 'Arrival, condition and building guide.', features: [6, 7, 8, 9] },
      { key: 'oversight', label: 'Privacy', blurb: 'Controls and leaving.', features: [11, 12] },
    ],
  },
  {
    code: 'lv03', app: 'living', name: 'Community assistant', story: 'Resident with assigned duties',
    intro: 'You are a resident who also works shifts, events and common areas, in a separate staff mode.',
    goals: ['Do the shift well', 'Escalate the right way', 'Keep staff and resident life apart'],
    firstSteps: ['Switch to staff mode', 'Check your shift and tasks', 'Hand off to your supervisor'],
    includes: ['Your assigned property, shifts and tasks, for a limited time'],
    excludes: ['Professional case records', 'Other residents’ private details'],
    areas: [
      { key: 'start', label: 'Shift', blurb: 'Staff mode, schedule and tasks.', features: [1, 2, 3] },
      { key: 'tour', label: 'Events', blurb: 'Setup and check-in.', features: [4, 5, 7] },
      { key: 'report', label: 'Field', blurb: 'Inspections, concerns and offline capture.', features: [6, 8, 10] },
      { key: 'handover', label: 'Handoff', blurb: 'Review, training and offboarding.', features: [9, 11, 12] },
    ],
  },
  {
    code: 'lv04', app: 'living', name: 'Community manager', story: 'Owns the resident experience',
    intro: 'You own communications, programmes, amenities and service recovery for your properties.',
    goals: ['A coherent experience', 'Friction fixed quickly', 'Participation that grows'],
    firstSteps: ['Open the service recovery queue', 'Check this week’s calendar', 'Review issue patterns'],
    includes: ['Resident-experience settings and records for your properties'],
    excludes: ['Resident cases not assigned to you', 'Finance and lease records'],
    areas: [
      { key: 'documents', label: 'Content', blurb: 'Directory, calendar and communications.', features: [1, 2, 7, 8] },
      { key: 'respond', label: 'Service', blurb: 'Amenities, recovery and patterns.', features: [3, 4, 9, 10] },
      { key: 'workforce', label: 'Community', blurb: 'Pulse, staff tasks and updates.', features: [5, 6, 11] },
      { key: 'reporting', label: 'Performance', blurb: 'How the experience is doing.', features: [12] },
    ],
  },
  {
    code: 'lv05', app: 'living', name: 'Front desk coordinator', story: 'Staffs the service desk',
    intro: 'You answer questions, take in packages and route requests with the least private information needed.',
    goals: ['Quick answers', 'Nothing lost', 'Privacy protected'],
    firstSteps: ['Open the start-of-shift queue', 'Log packages', 'Read the outage board'],
    includes: ['Your desk queue, package and visitor tasks and a limited lookup'],
    excludes: ['Lease, payment and incident records', 'Resident messages'],
    areas: [
      { key: 'start', label: 'Desk', blurb: 'Queue, lookup and triage.', features: [1, 2, 5] },
      { key: 'orders', label: 'Packages', blurb: 'Packages, guests and amenities.', features: [3, 4, 8] },
      { key: 'respond', label: 'Requests', blurb: 'Requests, notices and after hours.', features: [6, 7, 9, 10] },
      { key: 'handover', label: 'Shift', blurb: 'Handoff and summary.', features: [11, 12] },
    ],
  },
  {
    code: 'fa01', app: 'family', name: 'Family supporter', story: 'Supports, with no contract',
    intro: 'You support a student and see only what they choose to share.',
    goals: ['Be reassured', 'Help with the move', 'Respect their control'],
    firstSteps: ['Accept your invitation', 'See what has been shared', 'Choose how you hear'],
    includes: ['Public information and what the resident shares'],
    excludes: ['Lease, payments, maintenance and messages by default'],
    areas: [
      { key: 'move-in', label: 'Move-in', blurb: 'Progress, arrival and checklist.', features: [2, 3, 10] },
      { key: 'documents', label: 'Shared', blurb: 'Reminders, resources and questions.', features: [4, 6, 11] },
      { key: 'ask', label: 'Contact', blurb: 'Notices, preferences and help.', features: [5, 7, 8] },
      { key: 'oversight', label: 'Access', blurb: 'Your account, scope and closure.', features: [1, 9, 12] },
    ],
  },
  {
    code: 'fa04', app: 'family', name: 'Move-in delegate', story: 'Helps with arrival only',
    intro: 'The resident asked you to help with a specific move-in task.',
    goals: ['Arrive at the right time', 'Collect only what you are allowed to', 'Stay within what was shared'],
    firstSteps: ['Check your appointment', 'Open your task list', 'See when your access ends'],
    includes: ['The appointment, tasks and notices granted to you'],
    excludes: ['Money, lease and maintenance records'],
    areas: [
      { key: 'move-in', label: 'Arrival', blurb: 'Pass, tasks, pickup and travel.', features: [2, 3, 4, 5] },
      { key: 'ask', label: 'Contacts', blurb: 'Verification and notices.', features: [7, 8, 10] },
      { key: 'respond', label: 'Changes', blurb: 'Shared status and delays.', features: [6, 9] },
      { key: 'oversight', label: 'Access', blurb: 'Invitation, expiry and receipts.', features: [1, 11, 12] },
    ],
  },
  {
    code: 'cr01', app: 'crew', name: 'Work coordinator', story: 'Campus owner of dispatch',
    intro: 'You turn a source work order into a controlled vendor assignment and track it to verification.',
    goals: ['Right worker, right time', 'No unqualified dispatch', 'Verified completion'],
    firstSteps: ['Open the intake queue', 'Match a qualified vendor', 'Review completions'],
    includes: ['Work queues and vendor details for your assigned properties'],
    excludes: ['Resident records and finance dashboards'],
    areas: [
      { key: 'jobs', label: 'Intake', blurb: 'Work orders, matching and packages.', features: [1, 2, 3] },
      { key: 'plan', label: 'Dispatch', blurb: 'Calendar, priority and acceptance.', features: [4, 5, 6] },
      { key: 'oversight', label: 'Access', blurb: 'Credentials, access and clarifications.', features: [7, 8, 9] },
      { key: 'handover', label: 'Verify', blurb: 'Exceptions, completion and reconciliation.', features: [10, 11, 12] },
    ],
  },
  {
    code: 'cr05', app: 'crew', name: 'Turn crew lead', story: 'Leads a make-ready crew',
    intro: 'You coordinate batch make-ready work, unit by unit, safely and on schedule.',
    goals: ['Finish on time', 'Evidence for every unit', 'Little rework'],
    firstSteps: ['Open your turn batch', 'Brief the crew on safety', 'Plan the day’s route'],
    includes: ['Your batch, crew, work packages and units'],
    excludes: ['Resident personal records', 'Other vendor crews'],
    areas: [
      { key: 'turns', label: 'Batch', blurb: 'Board, crew and route.', features: [1, 2, 3] },
      { key: 'jobs', label: 'Units', blurb: 'Checklists, status and evidence.', features: [4, 5, 6] },
      { key: 'oversight', label: 'Quality', blurb: 'Rework, safety and submission.', features: [7, 8, 9] },
      { key: 'reporting', label: 'Shift', blurb: 'Capacity, handoff and lessons.', features: [10, 11, 12] },
    ],
  },
  {
    code: 'cr06', app: 'crew', name: 'Quality inspector', story: 'Verifies completed work',
    intro: 'You independently confirm that completed work meets the standard before a unit moves on.',
    goals: ['Fair, consistent decisions', 'Safety never skipped', 'A clear evidence trail'],
    firstSteps: ['Open the verification queue', 'Review the evidence', 'Accept or send back'],
    includes: ['Work awaiting verification at your properties'],
    excludes: ['Verifying your own work', 'Resident private records'],
    areas: [
      { key: 'start', label: 'Queue', blurb: 'Assignment, checklist and location.', features: [1, 2, 4] },
      { key: 'oversight', label: 'Review', blurb: 'Evidence, defects and safety.', features: [3, 5, 6, 7] },
      { key: 'handover', label: 'Decisions', blurb: 'Notify, update source and escalate.', features: [8, 9, 11] },
      { key: 'reporting', label: 'Audit', blurb: 'Bundles and trends.', features: [10, 12] },
    ],
  },
  {
    code: 'cn01', app: 'connect', name: 'Partnership executive', story: 'University contract owner',
    intro: 'You are accountable for the relationship, its outcomes and its governance.',
    goals: ['Know the partnership is healthy', 'Decide with evidence', 'Publish only what is approved'],
    firstSteps: ['Read the overview', 'Check obligations and risks', 'Review reports awaiting you'],
    includes: ['What your agreement entitles the university to see'],
    excludes: ['Resident-level records', 'Internal Campus commercial detail'],
    areas: [
      { key: 'partners', label: 'Agreement', blurb: 'Overview, documents and access.', features: [1, 2, 9] },
      { key: 'plan', label: 'Governance', blurb: 'Meetings, decisions and actions.', features: [3, 5, 11] },
      { key: 'reporting', label: 'Performance', blurb: 'Scorecard, obligations and projects.', features: [4, 6, 8] },
      { key: 'oversight', label: 'Assurance', blurb: 'Risk, approvals and history.', features: [7, 10, 12] },
    ],
  },
  {
    code: 'cn03', app: 'connect', name: 'Finance officer', story: 'University business officer',
    intro: 'You review the obligations, statements and funding your agreement allows you to see.',
    goals: ['Reconcile with confidence', 'Meet the calendar', 'Keep a clean audit trail'],
    firstSteps: ['Check the obligation calendar', 'Open the latest statement', 'Raise a query'],
    includes: ['Approved financial reporting for your agreements'],
    excludes: ['Resident-level records', 'Campus internal finance'],
    areas: [
      { key: 'money', label: 'Money', blurb: 'Obligations, statements and invoices.', features: [1, 2, 4] },
      { key: 'reporting', label: 'Variance', blurb: 'Reconciliation, budget and allocation.', features: [3, 6, 7] },
      { key: 'projects', label: 'Funding', blurb: 'Capital milestones and scenarios.', features: [5, 11] },
      { key: 'documents', label: 'Assurance', blurb: 'Packages, evidence, queries and audit.', features: [8, 9, 10, 12] },
    ],
  },
  {
    code: 'cn05', app: 'connect', name: 'Student affairs liaison', story: 'University campus services',
    intro: 'You align resources, events and non-sensitive communication with residents.',
    goals: ['Students find the right help', 'Events that fit the calendar', 'Messages that are accurate'],
    firstSteps: ['Check the resource directory', 'Look at the joint calendar', 'Review drafts awaiting you'],
    includes: ['Resources, calendars and aggregate themes'],
    excludes: ['Resident-level records', 'Individual welfare cases'],
    areas: [
      { key: 'learning', label: 'Resources', blurb: 'Official, referral and accessibility links.', features: [1, 6, 9] },
      { key: 'plan', label: 'Calendar', blurb: 'Events, hours and programmes.', features: [2, 8, 10] },
      { key: 'respond', label: 'Messages', blurb: 'Drafts, notices and feedback.', features: [3, 4, 11, 7] },
      { key: 'reporting', label: 'Review', blurb: 'Themes and review packs.', features: [5, 12] },
    ],
  },
  {
    code: 'cn06', app: 'connect', name: 'Partnership manager', story: 'Campus relationship owner',
    intro: 'You run the Campus side of each agreement: obligations, partners, escalations and renewal.',
    goals: ['No obligation missed', 'Escalations resolved', 'Renewal prepared early'],
    firstSteps: ['Open the portfolio', 'Check the obligation matrix', 'Route today’s actions'],
    includes: ['Your agreements, partners and obligations'],
    excludes: ['Resident-level records', 'Agreements not granted to you'],
    areas: [
      { key: 'partners', label: 'Portfolio', blurb: 'Relationships, obligations and contacts.', features: [1, 2, 3] },
      { key: 'plan', label: 'Governance', blurb: 'Meetings, escalation and renewal.', features: [4, 5, 6] },
      { key: 'oversight', label: 'Watch', blurb: 'Risk, actions and readiness.', features: [7, 8, 9] },
      { key: 'reporting', label: 'Outcomes', blurb: 'Publication, benefits and briefs.', features: [10, 11, 12] },
    ],
  },
  {
    code: 'cn07', app: 'connect', name: 'Reporting coordinator', story: 'Assembles and evidences reports',
    intro: 'You assemble recurring deliverables, check the evidence and record what was published.',
    goals: ['On time, every cycle', 'Figures that can be traced', 'No disclosure mistakes'],
    firstSteps: ['Open the reporting calendar', 'Run the quality gate', 'Send a pack for approval'],
    includes: ['Approved data products and report packages for your agreements'],
    excludes: ['Resident-level records', 'Unapproved figures'],
    areas: [
      { key: 'plan', label: 'Calendar', blurb: 'Deliverables and packages.', features: [1, 2, 5] },
      { key: 'oversight', label: 'Checks', blurb: 'Definitions, quality and suppression.', features: [3, 4, 6] },
      { key: 'documents', label: 'Approve', blurb: 'Commentary, approvals and evidence.', features: [7, 8, 9] },
      { key: 'handover', label: 'Delivery', blurb: 'Audit, correction and compliance.', features: [10, 11, 12] },
    ],
  },
]

export const previewPersonas = (app: string): readonly PreviewPersona[] => PREVIEW_PERSONAS.filter((p) => p.app === app)
