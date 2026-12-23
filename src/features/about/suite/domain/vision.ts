import type { ProductId } from '../../../../shared/product/product'

/**
 * The words of the North Star pages: where Campus One could go (docs/CampusOne_North_Star_Future_Operating_System_Vision.md), at /one/north-star and at
 * <app>/about/north-star for the six working apps. Unlike every other About page it describes what is NOT built, so it carries no Built, Partly built or Proposed
 * label and says so at the top of each page. Company and competitor names, the business case, ownership and timelines in the vision document are left out on purpose.
 * src/gates/aboutVision.test.ts holds these rules.
 */

export const VISION_PATH = 'north-star'
export const VISION_LABEL = 'North Star'
export const VISION_NOTICE = 'A vision for the future of Campus One.'

export type VisionAppId = Extract<ProductId, 'insights' | 'leasing' | 'living' | 'family' | 'crew' | 'connect'>

export const visionPage = { path: VISION_PATH, label: VISION_LABEL, title: 'Where Campus One is headed', summary: 'The North Star: one platform that helps every community anticipate, coordinate and check its work. ' + VISION_NOTICE }
export const visionAppPage = (name: string): { path: string; label: string; title: string; summary: string } => ({
  path: VISION_PATH, label: VISION_LABEL, title: name + ' and the North Star', summary: 'Where Campus One is headed, and the part ' + name + ' would play. ' + VISION_NOTICE,
})

export interface VisionText { title: string; text: string }

/** The three tiers, worded the same on every page that shows them. */
export const VISION_LADDER: readonly (VisionText & { key: 'today' | 'next' | 'vision' })[] = [
  { key: 'today', title: 'Today', text: 'What is built in this demonstration, on fictional data.' },
  { key: 'next', title: "What's Next", text: 'Closing the known gaps, idea by idea, each labelled for what exists now.' },
  { key: 'vision', title: VISION_LABEL, text: 'Where it could go if the suite succeeds. None of it exists.' },
]

export const VISION_AMBITION = 'From managing properties to creating better housing outcomes.'
export const VISION_PREMISE = 'The North Star starts from a future that has not happened: every working app running for real and proving its worth. Today Campus One is a demonstration over fictional data. Nothing here is a plan of record or a promise.'
export const VISION_LOOP: readonly string[] = ['Observe', 'Understand', 'Anticipate', 'Coordinate', 'Verify', 'Learn', 'Improve']

/** Section 1 of the vision: from separate applications to one operating network. */
export const VISION_NETWORK = {
  title: 'From separate apps to one operating network',
  lead: 'The apps would stay separate places for separate people. What changes is their job: each becomes a window into one shared picture of the business.',
  shared: 'Underneath, they would share identity and relationships, one set of records and events, workflow, messages, intelligence, audit, knowledge and the measurement of results.',
  windows: [
    ['Campus Insights', 'Portfolio command, strategy, performance and exceptions', 'Understand the business, direct resources and measure results'],
    ['Campus Leasing', 'From first interest to a commitment', 'Turn interest into suitable, well-informed housing choices'],
    ['Campus Living', 'The resident’s stay and community', 'Make living in a community simpler, more supportive and more worthwhile'],
    ['Campus Family', 'Trusted support and delegated help', 'Let authorized supporters help without overriding a resident’s independence or privacy'],
    ['Campus Crew', 'Field work in the physical world', 'Connect plans, people, materials, access, evidence and verification'],
    ['Campus Connect', 'The university and partner relationship', 'Turn partnership commitments into shared, measurable results'],
  ],
  outcomesTitle: 'Plan around outcomes, not screens',
  outcomesLead: 'The question stops being which screen to build next, and becomes which result Campus One can deliver from start to finish.',
  outcomes: [
    ['A maintenance dashboard', 'Keep a recurring equipment fault from disrupting residents at the busiest time'],
    ['A move-in checklist', 'Make every assigned bed genuinely ready, with people and resources in place before the resident arrives'],
    ['A renewal campaign', 'Find and fix avoidable reasons a resident may not stay, while respecting their choices and how they want to be contacted'],
    ['A vendor portal', 'Get every field job done correctly, at the right cost, with evidence and little rework'],
    ['University reporting', 'Make partnership commitments visible, measurable and easier to keep'],
  ],
  graphTitle: 'A Campus operating graph',
  graphLead: 'A governed picture of how everything connects, and how those connections change over time.',
  graph: [
    { title: 'Places', text: 'Portfolio, market, university, property, building, floor, unit, room, bed, amenity and shared space.' },
    { title: 'People and organizations', text: 'Prospects, applicants, residents, households, supporters, employees, vendors and their workers, and partner contacts.' },
    { title: 'Commitments', text: 'Leases, guaranties, service promises, university agreements, work assignments, purchases and project milestones.' },
    { title: 'Assets and resources', text: 'Equipment, building systems, vehicles, keys and access, inventory, supplies and the capacity of staff and vendors.' },
    { title: 'Events and conditions', text: 'Enquiries, application and lease stages, payment status, maintenance signals, inspections, incidents, messages, weather and milestones.' },
    { title: 'Actions and outcomes', text: 'Recommendations, approvals, tasks, visits, repairs, verifications, feedback, cost and measured result.' },
  ],
  graphRules: [
    'Each important link records when it holds, where it came from, how sure we are, what it is for and who may use it.',
    'A parent, a guarantor, a payer and an emergency contact stay four different relationships.',
    'A vendor’s assignment is not general access to a property, and a university partnership opens no resident records.',
    'It does not have to be one special database: the records can stay where they are, with views of the connections added only where they earn their place.',
  ],
  timeTitle: 'A sense of time',
  timeLead: 'Terms, lease dates, move-in windows, turns and seasonal staffing all interact, so the current status is not enough. The platform would answer:',
  time: [
    'What is true now?',
    'What did we believe was true at an earlier moment?',
    'When did the source system say it changed?',
    'When did Campus One learn of it?',
    'What is expected to happen next?',
    'What changed that expectation?',
    'Which commitments fall due before then?',
  ],
} as const

export const VISION_BETS = {
  twin: { title: 'Campus Living Twin', text: 'A current picture of each property: what has been observed, what is inferred, what is forecast and what is planned, never mixed up. An inferred state never passes for an inspection.' },
  fabric: { title: 'Resident Success Fabric', text: 'One thread through the whole stay, so nobody has to explain the same thing twice. It works from what a resident chooses to say, within what each relationship allows.' },
  readiness: { title: 'Coordinated Readiness', text: 'A bed is ready when it is verified ready, not when a box is ticked. Crews, parts, access and inspections are planned around each other, and people approve the plan.' },
  prevention: { title: 'Preventive Care for Buildings', text: 'Repeat faults and early warning signs are spotted and looked at before they disrupt anyone. A risk score never declares a building safe or unsafe.' },
  learning: { title: 'Portfolio Learning Network', text: 'What worked, where and under what conditions becomes a reviewed playbook that another property can adopt, adapt or reject.' },
  exchange: { title: 'Campus Outcome Exchange', text: 'Commitments between residents, partners, vendors and the team, each with an owner, a date and the evidence that closes it.' },
  simulator: { title: 'Campus Market Simulator', text: 'A model of a real market, fitted to real evidence, to try a pricing, staffing or building decision with its uncertainty in plain view. It goes beyond today’s rehearsal, which follows fixed demonstration rules.' },
  workforce: { title: 'Workforce Exoskeleton', text: 'The right context at the moment of work: what changed, what matters, what to do next and why you are seeing it.' },
  services: { title: 'Resident Experience as a Service', text: 'Optional services around moving in and living well. Declining one never affects a home.' },
  control: { title: 'Campus One Control Room', text: 'Campus Insights is where today’s team sees, decides and acts. The Control Room would add a longer view: a queue of decisions from this week to the next term and beyond, each with its evidence and owner.' },
} as const satisfies Record<string, VisionText>

/** Section 12 of the vision: more experimental, only once the ten bets have proved themselves. */
export const VISION_FURTHER: readonly VisionText[] = [
  { title: 'Academic-Year Operating Rhythm', text: 'Plan months ahead around terms, leasing waves, turns and move-in surges, so work, hiring and buying do not collide.' },
  { title: 'Housing Capacity Exchange', text: 'One view of where space is free or blocked across properties. It would plan, not move anyone: no lease changes without consent and legal review.' },
  { title: 'Circular Asset Network', text: 'Find usable furniture, fixtures and parts elsewhere before buying new, with their condition and history checked.' },
  { title: 'Resident Promise Ledger', text: 'A visible record of promises made to a resident, kept, missed or changed, that the resident can challenge. It does not replace a lease.' },
  { title: 'Resilience and Climate Readiness', text: 'Plans for heat, cold, storms and outages. People declare emergencies, not the platform.' },
]

export type VisionBetId = keyof typeof VISION_BETS

/** In order, with no dates: an order of work, not a commitment. */
export const VISION_HORIZONS: readonly VisionText[] = [
  { title: 'First, measure what helps', text: 'Make promises to residents visible, plan readiness bed by bed and show which actions truly caused a result.' },
  { title: 'Then, model the buildings', text: 'A living picture for a few properties and preventive care where it is worth most.' },
  { title: 'Then, keep commitments across parties', text: 'Shared outcomes with a partner, and one thread for a resident from move-in to move-out.' },
  { title: 'Last, simulate and learn at scale', text: 'Test decisions before making them and share proven practice across the portfolio.' },
]

export const VISION_STORIES: readonly { id: string; title: string; steps: readonly VisionText[] }[] = [
  { id: 'ready', title: 'Imagine this: the bed is ready before the student arrives', steps: [
    { title: 'A risk shows early', text: 'A late part and a crowded inspection day put some beds at risk.' },
    { title: 'A plan is proposed', text: 'A different order of work is suggested, and a manager approves it.' },
    { title: 'The work is proved', text: 'Crews record what they did, and a missing inspection is flagged, not waved through.' },
    { title: 'The resident knows', text: 'Arrival guidance matches what is really ready.' },
  ] },
  { id: 'pattern', title: 'Imagine this: we fixed the pattern, not just the complaint', steps: [
    { title: 'Faults cluster', text: 'The same cooling problem keeps returning in similar units.' },
    { title: 'A cause is suggested', text: 'It comes with its evidence and how unsure it is.' },
    { title: 'A person decides', text: 'The maintenance owner approves a targeted inspection and a crew does the work.' },
    { title: 'The result is checked', text: 'Recurrence is watched, and the playbook changes only if the evidence supports it.' },
  ] },
  { id: 'promise', title: 'Imagine this: a resident promise is kept across five teams', steps: [
    { title: 'Reported once', text: 'A recurring problem becomes one case with a promised next update.' },
    { title: 'Routed with care', text: 'Staff see the history. A vendor sees only the work it was given.' },
    { title: 'Verified', text: 'A qualified person confirms the technical result.' },
    { title: 'Confirmed', text: 'The resident says whether it is really resolved, and the promise is recorded as kept or missed.' },
  ] },
]

export const VISION_TRUST: readonly string[] = [
  'No covert surveillance and no behaviour profiles of residents.',
  'No guessing at health, money troubles or personal circumstances.',
  'No score decides or quietly steers who may rent, at what price or with what concession.',
  'Nothing certifies safety, grants entry or closes a safety process in place of a qualified person.',
  'Every consequential step has a named person accountable for it.',
  'When the platform is unsure it says so, and a person can correct the record.',
]

export const VISION_UNCOVERED = 'Eleven apps. The North Star covers the six working ones; Projects, Talent, Safety, Marketplace and Capital are proposed and not covered yet.'

export interface VisionApp {
  /** The part this app would play. */
  part: string
  ideas: readonly (VisionText & { bet: VisionBetId })[]
  /** What would not change. */
  keeps: readonly string[]
}

export const VISION_APPS: Readonly<Record<VisionAppId, VisionApp>> = {
  insights: {
    part: 'Campus Insights would grow from seeing and acting on today to looking ahead: where to put attention, people and money, and whether it worked.',
    ideas: [
      { bet: 'control', title: 'A decision queue', text: 'What changed, why it matters, who decides and by when, in place of a wall of alerts.' },
      { bet: 'twin', title: 'Readiness you can trust', text: 'Verified, likely, blocked and unknown told apart, property by property.' },
      { bet: 'simulator', title: 'Rehearse with real evidence', text: 'Compare leasing, staffing and capital choices in a model of the real market, with its uncertainty shown.' },
      { bet: 'learning', title: 'Practice that travels', text: 'See which actions worked, where, and whether they would work elsewhere.' },
    ],
    keeps: ['A person decides anything that matters.', 'Every figure carries its definition, its date and its quality.', 'A correlation is never presented as a cause.'],
  },
  leasing: {
    part: 'Campus Leasing would help a family make a well-informed choice, and carry what they asked for into the home they get.',
    ideas: [
      { bet: 'fabric', title: 'No starting over', text: 'What you told us while looking would follow you, only as far as you agree.' },
      { bet: 'workforce', title: 'A better prepared guide', text: 'The person helping you would have verified availability and approved answers to hand, and would never invent either.' },
      { bet: 'readiness', title: 'Dates you can plan around', text: 'What you are told about moving in would rest on checked work, not hope.' },
    ],
    keeps: ['Nothing decides whether you qualify in place of a person and an approved policy.', 'Unknown availability stays unknown.', 'Your choices about contact are respected.'],
  },
  living: {
    part: 'Campus Living would make living at a community simpler: fewer surprises, fewer repeated explanations and promises you can see.',
    ideas: [
      { bet: 'fabric', title: 'One thread for your stay', text: 'Report something once and follow it to the end, whoever does the work.' },
      { bet: 'readiness', title: 'A home that is ready', text: 'Arrival guidance that matches what has been checked in your room.' },
      { bet: 'prevention', title: 'Fewer things breaking', text: 'Recurring problems looked at as a pattern, before they interrupt your week.' },
      { bet: 'services', title: 'Help if you want it', text: 'Optional move-in, delivery and community services. Saying no changes nothing about your home.' },
    ],
    keeps: ['You are never watched or profiled.', 'Sensitive requests stay in their own restricted process.', 'A person is always there when you need one.'],
  },
  family: {
    part: 'Campus Family would let the people behind a resident help more, without ever taking over.',
    ideas: [
      { bet: 'fabric', title: 'Help at the right moment', text: 'The steps that are yours, shown when they matter, for only what your relationship covers.' },
      { bet: 'services', title: 'An easier move-in', text: 'Optional delivery and arrival arrangements, coordinated with the resident’s agreement.' },
    ],
    keeps: ['The resident stays in charge of what is shared.', 'A guarantor, a payer and an emergency contact stay distinct.'],
  },
  crew: {
    part: 'Campus Crew would turn field work into a plan that holds: the right person, parts and access, and proof the job is done.',
    ideas: [
      { bet: 'readiness', title: 'Work that fits together', text: 'Visits ordered around parts, access and inspections, and reordered when something slips.' },
      { bet: 'workforce', title: 'A job packet that helps', text: 'Location, scope, history, safety notes and the evidence needed, for the assigned job only.' },
      { bet: 'prevention', title: 'Fewer return visits', text: 'Repeat faults grouped so the underlying problem gets fixed.' },
      { bet: 'learning', title: 'Know-how that is kept', text: 'Proven steps offered as reviewed guidance, not left in one person’s head.' },
    ],
    keeps: ['A company sees only its own work.', 'Skills and certificates are recorded, never guessed.', 'Safety checks stay with qualified people.'],
  },
  connect: {
    part: 'Campus Connect would become a shared record of what both sides promised and what was delivered.',
    ideas: [
      { bet: 'exchange', title: 'Commitments as first-class things', text: 'Each with an owner, a date, success criteria, evidence and an agreed route when it slips.' },
      { bet: 'control', title: 'Earlier warning', text: 'A milestone at risk raised while there is still time to act, at the level the agreement allows.' },
    ],
    keeps: ['No resident-level records.', 'Small counts stay hidden.', 'The agreement decides what is shared.'],
  },
}

export const VISION_APP_IDS = Object.keys(VISION_APPS) as VisionAppId[]
export const isVisionApp = (id: ProductId): id is VisionAppId => Object.hasOwn(VISION_APPS, id)
