import type { ProductId } from '../../../../shared/product/product'
import { EXTENDED_ROLES } from '../../constituent/domain/extended/suite'

/**
 * How each app contributes to Campus One, for the "Campus One" page of each app's About site. Every line describes something built (the project notes name the files), or says
 * so when it is a plan. The apps are separate surfaces on one platform: the links between them are through shared definitions, the property team's own screens and
 * hand-offs that record a reference, never a copy of another audience's data. src/gates/aboutSuite.test.ts keeps the shape honest.
 */

export interface RoleStep { title: string; text: string }
export interface SuiteRole {
  /** The one line that sums up the part it plays. */
  line: string
  /** A few sentences of further detail, in the hero's smaller text. */
  detail: string
  /** Why the suite needs it. */
  part: string
  gives: readonly RoleStep[]
  draws: readonly RoleStep[]
  /** Other apps it works with, and how. */
  with: readonly { app: ProductId; text: string }[]
  without: string
  proof: readonly string[]
}

/** The "Campus One" menu entry every app's About site carries, to the right of Overview. */
export const SUITE_ROLE_PATH = 'campus-one'
export const suiteRolePage = (id: ProductId, name: string): { path: string; label: string; title: string; summary: string } => ({
  path: SUITE_ROLE_PATH, label: 'Campus One', title: name + ' in Campus One', summary: SUITE_ROLES[id].line,
})

export const SUITE_ROLES: Readonly<Record<ProductId, SuiteRole>> = {
  ...EXTENDED_ROLES,
  insights: {
    line: 'The control room: where everything the other apps do becomes something a team can see, decide and act on.',
    detail: 'Sixteen fictional properties, 11,000 beds and nine campuses sit behind one warehouse. Leasing, occupancy, finance, facilities, partnerships and development each have a dashboard for the role that owns it, and every figure shows its definition, how fresh it is, and whether it is final or provisional.',
    part: 'Campus Insights is the one place where the whole of student housing is measured, in one set of definitions. Every other app is a way for someone to take part; Insights is how the people responsible for the portfolio see what is happening and what to do about it.',
    gives: [
      { title: 'One set of numbers for everyone', text: 'Occupancy, pace, funnel, renewal and financial measures are defined once and calculated once. The apps around it are built on the same definitions, so a figure means the same thing wherever it appears.' },
      { title: 'A place to govern the other apps', text: 'The property team offers Campus Family invitations, reviews Campus Crew’s finished work, answers Campus Leasing’s leads, builds and approves Campus Connect’s reporting packages and writes the notices Campus Living’s residents read, all from Insights, with a second person for the weightier decisions.' },
      { title: 'Eyes that never close', text: 'Mycroft watches the data, including the work Campus Crew does for each property, and tells the right people when something slips. Winston explains it in plain words and drafts the next step.' },
      { title: 'Where the work is run', text: 'Reviews, the opportunity board, planners, field checks and record pages let the team act on a finding, not only read it. Money and policy wait for a second person.' },
      { title: 'A place to rehearse', text: 'A simulated season, a decision lab with projected figures and predictions that show their record let people test a choice before living with it.' },
      { title: 'The audit trail', text: 'Every change in every app writes an audit event with who, what and when, tied to the request, so the suite can always say what happened.' },
    ],
    draws: [
      { title: 'The funnel from Campus Leasing', text: 'Leads, tours and applications become the funnel the leasing team reads, with response time and no-show rates.' },
      { title: 'Crew work as performance', text: 'Acceptance time, first-time fix, rework and evidence completeness become measures and monitors by property.' },
      { title: 'Partner obligations', text: 'Agreements, obligations and evidence recorded for Campus Connect sit beside the projects and assets they relate to.' },
    ],
    with: [
      { app: 'leasing', text: 'Reads the prospect funnel and the work it creates.' },
      { app: 'living', text: 'Sends resident notices and watches their delivery.' },
      { app: 'family', text: 'Offers invitations and gives support when a link fails.' },
      { app: 'crew', text: 'Reviews finished work and sees crew performance by property.' },
      { app: 'connect', text: 'Prepares, approves and audits what partners see.' },
    ],
    without: 'Without Campus Insights the other apps would still work for their own audiences, but nobody would be able to see the portfolio as a whole, notice a slipping figure early or govern what the other audiences are shown.',
    proof: ['16 role workspaces over one fictional portfolio', '42 working reviews and six planners', 'Nineteen monitors running, and fourteen fixed read-only tools for Winston', 'Every figure carries its definition, as-of date and quality'],
  },
  leasing: {
    line: 'The front door: where a stranger becomes a prospect, and a prospect becomes a resident.',
    detail: 'A prospect can browse live availability, book a staffed tour and start an application without an account, while the property team reads the same enquiries as a funnel with response times and no-shows. Applications go to a simulated application system, and when a lease is reported a Campus Living invitation is issued.',
    part: 'Campus Leasing is the first thing most people meet. It gives a family honest answers before they commit, and gives the team a clear picture of demand before a lease is signed.',
    gives: [
      { title: 'Demand, seen early', text: 'Every lead, question and tour is counted. The property team gets a funnel with response time, lead-to-tour, tour-to-application and no-show rates, as ratios of sums.' },
      { title: 'Honest availability', text: 'Open beds and rent are shown with the date they were checked, and an unknown count is never shown as zero. A prospect is never promised what has not been checked.' },
      { title: 'Honest total cost', text: 'A public listing shows its mandatory monthly fees beside the rent.' },
      { title: 'Why demand was lost', text: 'The desk records why a lead did not go ahead, and verified prospects can send group or summer stay enquiries.' },
      { title: 'A clean hand-off into living', text: 'When the application system reports a lease, Campus Leasing issues a Campus Living invitation carrying a first name, the property and the source, and no resident account is created behind anyone’s back.' },
    ],
    draws: [
      { title: 'Availability and rent from the portfolio', text: 'The same inventory and rate card the team manages in Campus Insights, read without revenue assumptions.' },
      { title: 'Approved wording', text: 'Fourteen approved answers, none allowed to promise anything, so every prospect hears the same true thing.' },
    ],
    with: [
      { app: 'insights', text: 'Its leads and tours become the funnel the team reads and acts on.' },
      { app: 'living', text: 'A reported lease starts a resident’s story with an invitation.' },
      { app: 'family', text: 'A guarantor’s part begins once there is a lease to stand behind.' },
    ],
    without: 'Without Campus Leasing the suite would begin at the lease, and the portfolio would learn about demand only after it had already been won or lost.',
    proof: ['Public pages need no sign-in, behind a rate limit and a simulated bot check', 'Seven funnel measures, each a ratio of sums', 'Staffed tours worked out from each property’s own weekly windows'],
  },
  living: {
    line: 'The home: where the lease becomes a life, and every other app’s work becomes something a resident feels.',
    detail: 'A resident’s app follows the lease from pre-arrival through move-in, daily life and move-out, and the phase decides what is shown. Requests, parcels, guest passes, amenity bookings, household agreements and community events live here, and a notice that needs an answer is acknowledged, never assumed read.',
    part: 'Campus Living is where the suite meets the people it exists for. A resident’s whole lease, from the weeks before arrival to the day they hand back the keys, is one app that shows what matters now.',
    gives: [
      { title: 'The resident’s side of every promise', text: 'Notices, things to confirm, move-in readiness, repairs and community are where a resident experiences what the property team prepared. Silence is never taken as agreement.' },
      { title: 'Signals the team can trust', text: 'Acknowledgements, disputes, ratings and follow-ups come back as counts and states the property team can act on, with no resident named where a count will do.' },
      { title: 'Asked once', text: 'Ask the office covers arrival, cancellation, room change, roommate preferences, add-ons, accommodation, lockout and lost fob, and each lands on the review that handles it.' },
      { title: 'Community, not just service', text: 'Events, a moderated board and clubs at the resident’s own property turn a building into a place.' },
    ],
    draws: [
      { title: 'A lease-phase engine', text: 'The server decides which of six phases a resident is in, and so which tabs they see.' },
      { title: 'The property’s own notices', text: 'Sent from Campus Insights from approved templates, with a second person for anything to more than three residents.' },
      { title: 'An invitation from Leasing', text: 'The story starts with the invitation a reported lease issues.' },
    ],
    with: [
      { app: 'leasing', text: 'Receives the people Campus Leasing helped to a lease.' },
      { app: 'insights', text: 'Receives the property team’s notices and shows them as touchpoints.' },
      { app: 'family', text: 'Shares move-in steps with a guarantor, only for topics the resident consents to.' },
      { app: 'crew', text: 'A resident’s repair request is followed here; the work itself is done by a crew, and the two are deliberately kept apart.' },
    ],
    without: 'Without Campus Living the suite would be a set of tools for the people around residents, and none for the residents themselves.',
    proof: ['Six lease phases and 37 catalogued pages, each labelled Working, Preview or Planned', 'Residents are account codes and unit labels, never names in a monitor', 'A resident reaches only resident endpoints, and staff never reach them'],
  },
  family: {
    line: 'The circle of trust: the people who stand behind a resident, given exactly the view their relationship deserves.',
    detail: 'Guarantors and parents get their own app to sign documents, pay what they owe through a simulated hosted page, follow the move-in checklist and read property notices. An emergency contact sees emergency notices only, and emergency notices can never be switched off.',
    part: 'Campus Family brings guarantors, payers and emergency contacts into the story without handing them the resident’s life. The relationship is the permission.',
    gives: [
      { title: 'Fewer chases, fewer gaps', text: 'Documents, signing hand-offs and proof of insurance have an owner and a status, so the team is not chasing a guarantor by email.' },
      { title: 'A calm move-in day', text: 'Move-in logistics and building notices reach the right relative, and an emergency contact hears about emergencies and nothing else.' },
      { title: 'Consent, not curiosity', text: 'A resident shares one named topic at a time, can revoke it, and can never share with themselves.' },
    ],
    draws: [
      { title: 'Charges and documents from the property', text: 'Each relationship sees only the charges and documents it is a party to.' },
      { title: 'The resident’s lease', text: 'A family member is attached to one lease by an invitation, never to a person at large.' },
    ],
    with: [
      { app: 'living', text: 'Shares move-in status and logistics with the resident’s consent.' },
      { app: 'insights', text: 'The property team offers, supports and revokes invitations.' },
      { app: 'leasing', text: 'A guarantor’s part starts when a lease is reported.' },
    ],
    without: 'Without Campus Family the people who guarantee, pay and worry would have to be handled through the resident or by email, with no record and no limit on what they see.',
    proof: ['Invitation by link with a hashed token and an expiry', 'Three relationships, each with a smaller view', 'Payment is a simulated hand-off that records a reference and never an amount or a card'],
  },
  crew: {
    line: 'The hands: the vendors and crews who keep the building ready, held to a standard everyone can see.',
    detail: 'A vendor company’s app: a queue of offered jobs to accept, decline or assign, field visits with checklists, materials, labour and sample evidence, and turn-crew batches. The property reviews finished work, and performance measures come back to the company without naming any individual worker.',
    part: 'Campus Crew turns the work of outside companies into something the property can rely on: assigned, evidenced, reviewed and measured.',
    gives: [
      { title: 'Work that arrives finished', text: 'A checklist, hours and materials, sample pictures and a clean hand-over come with every job, and the property team accepts, sends back or rejects with a fixed reason.' },
      { title: 'What happened at the door', text: 'Treatments, replacements, parts used, door repairs and short unit, pest and water checks reach the team’s reviews.' },
      { title: 'Units ready on time', text: 'Turn crews work a floor in one phase, and the property sees each unit’s readiness on the turn board before move-in.' },
      { title: 'A scorecard that is fair', text: 'Seven measures, from acceptance time to document expiry, are worked out by property across companies, and a vendor sees only its own company’s.' },
    ],
    draws: [
      { title: 'Work orders from the property', text: 'Jobs are offered from the work the property team has already raised, and no worker is named in a measure.' },
      { title: 'Rules about who may work', text: 'Only the assigned person, only an accepted job, only while the company and the person can take work.' },
    ],
    with: [
      { app: 'insights', text: 'Seven monitors watch crew work by property, and reviews and turn readiness live there.' },
      { app: 'living', text: 'Residents’ repair requests are followed in Campus Living, kept apart from crew work by design.' },
    ],
    without: 'Without Campus Crew the suite would ask a property to run on phone calls and trust. With it the same work has a queue, evidence and a measured result.',
    proof: ['Seven performance measures with untuned starting values flagged as such', 'Seven Mycroft monitors using counts and shares, naming no company or worker', 'Every write re-checks the company, the assignment and the visit state in SQL'],
  },
  connect: {
    line: 'The handshake: where a university or partner and the portfolio look at the same agreed truth.',
    detail: 'University partners see agreed measures, never resident records: every figure passes a small-number suppression rule, and a reporting package is approved by a second person before the partner sees it. An evidence room holds approved packages, with comments and an access trail.',
    part: 'Campus Connect gives partners clarity without exposure. They see what an agreement says they may, at the level it allows, and nothing about any resident.',
    gives: [
      { title: 'Alignment on the numbers', text: 'An agreed scorecard of bed counts and approved reporting packages, each approved by a second person, so a partner and the property are never arguing over two versions.' },
      { title: 'Accountability both ways', text: 'Obligations carry their evidence, recorded as a title and a reference code. Staff accept it or send it back with a fixed reason, and partner comments are answered once.' },
      { title: 'Privacy by construction', text: 'A count under five beds is never shown, and a figure that cannot be worked out is shown as No data, never as zero.' },
    ],
    draws: [
      { title: 'Agreements the property already manages', text: 'Each connect agreement joins a partner organisation to a partnership agreement in Campus Insights.' },
      { title: 'Relayed notices', text: 'Resource links and emergency notices staff relay, shown with their source, time and freshness.' },
    ],
    with: [
      { app: 'insights', text: 'Packages are prepared, approved and audited there, and obligations sit beside projects and assets.' },
      { app: 'living', text: 'Relayed emergency notices reach residents of the property the agreement covers.' },
      { app: 'family', text: 'The same notices reach families, for their own property only.' },
    ],
    without: 'Without Campus Connect a partnership would be run on emailed spreadsheets and goodwill, with no record of what was agreed, seen or answered.',
    proof: ['Eight data products an agreement can entitle a role to', 'Partner comments and room openings are recorded by role and time, never by what was read', 'CHECK constraints in the database hold the rules the page describes'],
  },
}
