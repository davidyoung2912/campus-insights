/**
 * The personas of the persona catalogue (docs/CampusOne_Complete_Persona_12_Must_Have_Feature_Wins.md) that have no demonstration account yet, for Campus Family, Crew,
 * Leasing and Connect. Front end only: each is a preview with its own menu, chosen on the app's sign-in page. Those with accounts (every Campus Living persona, guarantor, payer,
 * emergency contact, the three vendor roles, every Campus Leasing persona,
 * housing director and facilities) are not repeated here. Campus Insights has an account for all sixteen.
 * `areas` is the left menu between Home and Me; its numbers are the persona's ranked features.
 */
export type PreviewProductId = 'family' | 'crew' | 'leasing' | 'connect'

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

export const PREVIEW_PRODUCT_IDS: readonly PreviewProductId[] = ['family', 'crew', 'leasing', 'connect']

export const PREVIEW_PERSONAS: readonly PreviewPersona[] = [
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
