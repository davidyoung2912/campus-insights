import type { ConstituentId } from '../../../shared/product/product'
import { appBase, page, type AppDef, type PageDef, type ProfileDef, type TabDef } from '../../../domain/constituentApps/types'
import { FAMILY_PERSONA_PROFILES, FAMILY_PERSONA_TABS } from './familyPersonas'
import { LEASING_PERSONA_PROFILES, LEASING_PERSONA_TABS, TEAM_HOME } from './leasingPersonas'

export { appBase, page }
export type { AppDef, PageDef, ProfileDef, TabDef } from '../../../domain/constituentApps/types'
export type { PageStatus, TabArea } from '../../../domain/constituentApps/types'

/**
 * The four new products as data (docs/campus-ecosystem-plan.md, CE2): tabs, pages, demonstration profiles and the words of every placeholder page. Framework-free, so
 * it is tested in node. A new app, tab or page is an entry here; the shell, the sign-in page and the placeholder page draw from it. Every page is a plan: nothing here
 * is data about a real person, company or university, and every integration it mentions is simulated.
 */

const TODAY = 'Every page is a placeholder that shows where it will sit. Nothing is saved, sent or connected to a real system, and every person and figure in the demonstration is fictional.'

const FAMILY: AppDef = {
  id: 'family',
  homeIntro: 'What you are asked to do, and what you can see, depends on your relationship to the resident. Each task below is yours only because of that relationship.',
  relationshipHeading: 'Your relationship',
  publicEntry: false,
  summary: [
    'Complete the guarantor and payment tasks you are actually responsible for.',
    'See the status of a document or charge without seeing the resident’s private day-to-day.',
    'Get move-in instructions and building notices for the property.',
    'Choose your own notifications, separate from the resident’s.',
  ],
  today: TODAY,
  tabs: [
    { key: 'home', label: 'Home', area: 'blue', blurb: 'Your relationship and what is waiting for you.', pages: [
      page('home', 'Home', 'Your relationship to the resident and the tasks that come with it.', ['Show the exact relationship and what it allows', 'List the tasks and deadlines that are yours', 'Point to the property team when you need a person'], 'FAM1', '5.4, 5.6', 'wave'),
    ] },
    { key: 'money', label: 'Money', area: 'gold', blurb: 'Charges you may see and how to pay them.', pages: [
      page('charges', 'Charges and balance', 'The specific charges your relationship allows you to see, with their status.', ['Show only the charges you are responsible for', 'Explain statement lines in plain words', 'Show payment confirmation from the system that owns it'], 'FAM3', '5.4 A', 'calendar'),
      page('pay', 'Pay', 'A hand-off to the approved payment page. No card or bank details are ever entered in this app.', ['Open a simulated hosted payment page for an authorized charge', 'Show the confirmation reference afterwards', 'Set up autopay only where the payment mandate allows it'], 'FAM3', '5.4 A', 'thumbs-up'),
      page('authority', 'Your authority', 'What you may pay, why, and until when.', ['Show the basis and the charge scope', 'Show when the authority ends', 'Close charges and payment once it has ended'], 'FAM10', '5.4 A', 'checklist'),
      page('payments', 'Payment history', 'Your own payments with their status and receipts.', ['Show each status the payment source reports', 'Show receipt and statement references', 'Export your own payments'], 'FAM10', '5.4 A', 'calendar'),
      page('recovery', 'Failed payments', 'What did not go through, and the safe next step.', ['List declined and reversed payments', 'Say what to do next', 'Never retry by itself'], 'FAM10', '5.4 A', 'sorry'),
      page('autopay', 'Autopay', 'A limit and an end date you choose and can end.', ['Set a limit and a last day', 'End it at any time', 'Ask for no card or bank detail'], 'FAM10', '5.4 A', 'idea'),
      page('reminders', 'Payment reminders', 'Due, failure and confirmation reminders, by the channel you choose.', ['Keep each off until turned on', 'Never state an amount in a reminder', 'Show what would be sent'], 'FAM10', '5.4 A', 'notify'),
      page('billing-answers', 'Billing answers', 'Fixed answers about charges and your authority.', ['Explain each charge term', 'Say what each answer rests on'], 'FAM10', '5.4 A', 'idea'),
      page('payment-help', 'Payment support', 'A question or dispute tied to a transaction reference.', ['Carry the transaction reference', 'Refuse card and bank numbers', 'Show its status; approve nothing here'], 'FAM10', '5.4 A', 'wave'),
    ] },
    { key: 'documents', label: 'Documents', area: 'teal', blurb: 'Guaranty, insurance and what still needs you.', pages: [
      page('tasks', 'Tasks and deadlines', 'What is asked of you as a guarantor, by when, and what is already done.', ['List each task with its deadline', 'Show what is overdue or due soon first', 'Point to the page where each task is done'], 'FAM2', '5.4 B', 'checklist'),
      page('guaranty', 'Guaranty and signing', 'Your guarantor obligations and the document you are a party to.', ['Show what is outstanding and by when', 'Hand off to a simulated e-signature page, only for a named signer', 'Show completion once the signing system confirms it'], 'FAM2', '5.4 B', 'checklist'),
      page('insurance', 'Proof of insurance', 'Upload and track proof of insurance where the lease allows you to provide it.', ['Take a reference for the document (never the document itself in this demonstration)', 'Show review status and expiry', 'Remind you before it lapses'], 'FAM2', '5.4 B', 'idea'),
      page('obligation', 'Your obligation', 'The guaranty the property’s records match to you, in plain words.', ['State which obligation is matched to you, or that it is under review', 'Summarize it with its dates, status and source reference', 'Say when it has ended and what that closes'], 'FAM9', '5.4 B', 'checklist'),
      page('obligation-changes', 'Changes and renewals', 'Dated records of what changed, with the earlier ones kept.', ['Show each record with when it was made', 'Keep the earlier version', 'Mark which one is current'], 'FAM9', '5.4 B', 'calendar'),
      page('access-history', 'History and receipts', 'What you have done here, and your receipts.', ['List only your own actions', 'Show each receipt reference'], 'FAM9', '5.4 B', 'thumbs-up'),
      page('guaranty-help', 'Ask about your guaranty', 'A question tied to your own guaranty, with a reference.', ['Route it to the property team with your guaranty', 'Show its status and any answer'], 'FAM9', '5.4 B', 'wave'),
    ] },
    { key: 'move-in', label: 'Move-in', area: 'pink', blurb: 'Arrival, parking and building notices.', pages: [
      page('arrival', 'Arrival and parking', 'Where to go, where to park and when, on move-in day.', ['Show the property’s arrival instructions', 'Show loading and parking details', 'Show the appointment, only if the resident has shared it'], 'FAM4', '5.4 C', 'keys'),
      page('checklist', 'Your checklist', 'The move-in items that are yours as a guarantor, not the resident’s.', ['List what you are responsible for', 'Mark items done', 'Show who to contact if something is blocked'], 'FAM4', '5.4 C', 'checklist'),
      page('notices', 'Building notices', 'Emergency and service notices for the property, kept apart from marketing.', ['Show official notices with source and time', 'Never mix a notice with an offer', 'Let you choose how you hear about them'], 'FAM4', '5.4 C, 5.4 E', 'notify'),
    ] },
    ...FAMILY_PERSONA_TABS,
    { key: 'me', label: 'Me', area: 'plum', blurb: 'Your relationship, notifications and settings.', pages: [
      page('me', 'Me', 'Your relationship, your notification choices and your display settings.', ['Explain each permission in plain words', 'Keep your notification choices separate from the resident’s', 'Let you leave a relationship'], 'FAM1', '5.4 E', 'wave'),
    ] },
  ],
  groups: [
    { title: 'Money and Documents', blurb: 'People with a financial tie to the lease. They see only the charges and paperwork that are theirs.', codes: ['guarantor', 'payer'] },
    { title: 'Support and Move-in', blurb: 'People the resident has asked to help. They see only what the resident gives them.', codes: ['supporter', 'delegate'] },
    { title: 'Emergencies Only', blurb: 'Someone to reach if something serious happens. No money, documents or move-in tasks.', codes: ['emergency'] },
  ],
  profiles: [
    { code: 'guarantor', name: 'Guarantor', story: 'Guarantor on one lease', tabs: ['money', 'documents', 'move-in'], lockedCards: [], pageAccess: { money: ['charges', 'pay'] },
      welcome: { intro: 'You have agreed to stand behind one resident\'s lease. This app shows only the tasks and money that come with that, and keeps the resident\'s day-to-day private.', firstSteps: ['Open Documents and check what is outstanding and by when', 'Sign the guaranty if it is waiting for you', 'Look at Money for any charge you are responsible for'] },
      includes: ['Guaranty status and the documents you are a party to', 'Your guarantor obligations and deadlines', 'Payment tasks the lease allows you to do', 'Move-in logistics and building notices'],
      excludes: ['The resident’s full account history', 'Service requests, messages or community activity', 'Anything the resident has not chosen to share'], lockedNote: 'This belongs to a relationship the resident gives, so it is not part of a guaranty.' },
    { code: 'payer', name: 'Authorized payer', story: 'Pays specific charges only', tabs: ['money'], lockedCards: ['documents', 'move-in'],
      welcome: { intro: 'You pay specific charges for one resident. That is all this app shows you, so there is nothing to sign and nothing else to look after.', firstSteps: ['Open Money to see the charges you may pay', 'Use Pay to go to the approved payment page', 'Keep the confirmation reference it gives you'] },
      includes: ['The specific charges you are authorized to pay', 'Payment status and confirmations'],
      excludes: ['Signing a lease or guaranty', 'Documents and resident details', 'Maintenance or move-in information'],
      lockedNote: 'An authorized payer pays specific charges. This part belongs to a guarantor, so it is not part of your relationship.' },
    { code: 'emergency', name: 'Emergency contact', story: 'Hears about emergencies only', lockedCards: ['money', 'documents'], tabs: ['move-in', 'contacts'],
      pageAccess: { 'move-in': ['notices'], contacts: ['emergency-contact-verification', 'emergency-notice-and-contact-preference-center'] },
      welcome: { intro: 'You are named as someone to call if something serious happens at the property. You hear about emergencies, and only when the resident has said you may.', firstSteps: ['Open Move-in, then Building notices, to see what is current', 'Check Me to choose how you would like to be told', 'Nothing else is shown to you, by design'] },
      includes: ['Emergency building notices, when the resident has said you may be told'],
      excludes: ['Any financial or lease information', 'Documents, charges or move-in tasks'],
      lockedNote: 'An emergency contact is told about emergencies. Money, documents and move-in tasks are not part of that relationship.' },
    ...FAMILY_PERSONA_PROFILES,
  ],
}

const CREW: AppDef = {
  id: 'crew',
  homeIntro: 'Your jobs for today and what needs attention before you arrive. You see only the work assigned to you and the windows you are cleared for.',
  relationshipHeading: 'Your role',
  publicEntry: false,
  summary: [
    'See assigned jobs, accept or decline, and ask a question before you go.',
    'Work through a checklist and record what you found, with evidence.',
    'Run a turn as a crew: batches, a day schedule and a rework list.',
    'Invoices and door credentials come later, only when the first steps are proven.',
  ],
  today: TODAY,
  tabs: [
    { key: 'home', label: 'Home', area: 'blue', blurb: 'Today’s jobs and anything blocking them.', pages: [
      page('home', 'Home', 'Your day: jobs, windows and what needs attention.', ['Show today’s jobs in order', 'Flag a compliance document about to expire', 'Show anything the property team has asked you'], 'CRW1', '6.4 B', 'wave'),
    ] },
    { key: 'jobs', label: 'Jobs', area: 'teal', blurb: 'Assigned work, checklists and evidence.', pages: [
      page('queue', 'Assigned jobs', 'The jobs sent to you or your company, with scope, place and window.', ['Accept or decline with a reason', 'Ask the property team a question', 'Show only what you need to know about the place'], 'CRW2', '6.4 B', 'checklist'),
      page('detail', 'Job detail and checklist', 'One job: what to do, how it should look when done, and your checklist.', ['Record arrival and completion', 'Work through the checklist', 'Add materials and labour'], 'CRW3', '6.4 C', 'maintenance'),
      page('evidence', 'Evidence and exceptions', 'Proof the work is done, or why it could not be.', ['Attach before and after evidence (a sample picker in this demonstration)', 'Record an exception: no access, wrong scope, parts delay, unsafe', 'Send it for the property to review'], 'CRW3', '6.4 C, 6.4 E', 'thumbs-up'),
    ] },
    { key: 'turns', label: 'Turns', area: 'pink', blurb: 'Crew batches, the day schedule and rework.', pages: [
      page('batches', 'Crew batches', 'The units assigned to your crew for a turn, by building and floor.', ['Show each batch, its crew lead and its units', 'Show unit readiness against the turn board', 'Show progress, and plan a batch (administrator, dispatcher or supervisor)'], 'CRW5', '6.4 G', 'box'),
      page('schedule', 'Day schedule and rework', 'What your crew does today and what came back for rework.', ['Show the day’s schedule', 'Mark a unit done or send it back, with a reason', 'Show units sent back, with the reason'], 'CRW5', '6.4 G', 'calendar'),
    ] },
    { key: 'invoices', label: 'Invoices', area: 'gold', blurb: 'Planned: submit an invoice against approved work.', pages: [
      page('invoices', 'Invoices', 'Submitting an invoice is not approving it. This is not in the first version.', ['Submit lines against approved work', 'Show where the invoice is in review', 'Never approve or pay anything on its own'], 'CRW7', '6.4 F', 'sorry', 'Planned'),
    ] },
    { key: 'me', label: 'Me', area: 'plum', blurb: 'Your role, company and settings.', pages: [
      page('me', 'Me', 'Your role, your company’s documents and your display settings.', ['Show your role and what it allows', 'Show your company’s compliance documents and expiry dates', 'Show the properties you are cleared for'], 'CRW1', '6.4 A', 'wave'),
    ] },
  ],
  groups: [
    { title: 'Vendor Office', blurb: 'People who run the company account and decide who does which job.', codes: ['admin', 'dispatcher'] },
    { title: 'On Site', blurb: 'People who do the work, with their own jobs, checklists and evidence.', codes: ['technician'] },
  ],
  profiles: [
    { code: 'admin', name: 'Vendor administrator', story: 'Runs the company account', tabs: ['jobs', 'turns', 'invoices'],
      welcome: { intro: 'You run your company\'s account. You see all of its jobs and crew batches, and the documents and properties that decide who may be sent where.', firstSteps: ['Check Me for documents that are about to expire', 'Open Jobs to accept, decline or assign the work offered', 'Open Turns to plan a crew batch for a turn'] },
      includes: ['Your company’s workers, documents and approved properties', 'All of your company’s jobs and turn batches', 'Explore your data: your company’s jobs, from Home', 'Invoices for your company’s approved work (planned)'],
      excludes: ['Resident names or contact details', 'Any property dashboard, rent or finance figure', 'Door access you have not been assigned a job for'], lockedNote: '' },
    { code: 'dispatcher', name: 'Dispatcher', story: 'Accepts and assigns work', tabs: ['jobs', 'turns'],
      welcome: { intro: 'You decide who does which job. You see your company\'s offered work and your crews\' batches, and you leave invoices and company documents to the administrator.', firstSteps: ['Open Jobs and accept or decline what is offered', 'Assign each accepted job to a worker', 'Open Turns to see which batches need a lead'] },
      includes: ['Your company’s assigned jobs and batches', 'Assigning a worker to a job', 'Explore your data: your company’s jobs, from Home'],
      excludes: ['Invoices and company documents', 'Resident names or contact details'],
      lockedNote: 'A dispatcher assigns work. Invoices belong to the company administrator, so they are not part of your role.' },
    { code: 'technician', name: 'Field technician', story: 'Does the work on site', tabs: ['jobs', 'turns'], pageAccess: { jobs: ['queue', 'detail', 'evidence'], turns: ['schedule'] },
      welcome: { intro: 'You do the work on site. You see the jobs assigned to you, your checklist for each, and the batches you lead, and nothing about other crews.', firstSteps: ['Open Jobs to see what is assigned to you today', 'Arrive, work the checklist, add your evidence and record what you find on the unit', 'Open Turns, then Day schedule, to mark units done or reworked'] },
      includes: ['The jobs assigned to you, in your window', 'Your checklist and evidence for each job', 'Recording a treatment, a replacement, a used part or a door repair on a unit for the property office', 'A condition check of the unit while you are on site', 'The day schedule and rework list of the batches you lead'],
      excludes: ['Other workers’ jobs and other crews’ batches', 'Planning a batch, invoices and company documents'],
      lockedNote: 'A technician sees their own jobs and the batches they lead. Crew planning and invoices belong to other roles.' },
  ],
}

const LEASING: AppDef = {
  id: 'leasing',
  homeIntro: 'Look around without signing in. Availability and pricing carry an “as of” time, and a person can always take over.',
  relationshipHeading: 'Your role',
  publicEntry: true,
  summary: [
    'Browse live availability by university, property and move-in date, with the price and when it was last checked.',
    'Book a tour with a person, and later a self-guided tour where a property supports it.',
    'Ask a question and reach a person whenever you want one.',
    'Save your choices and hand off to the application. A resident account comes only after a lease exists.',
  ],
  today: TODAY,
  tabs: [
    { key: 'home', label: 'Browse', area: 'blue', blurb: 'Find a place and see what is available.', pages: [
      page('search', 'Find a place', 'Search by university, property and move-in date.', ['Search properties and floor plans', 'Show amenities and what is nearby', 'Offer a waitlist when availability is not known'], 'LSG1', '8.3 A', 'idea'),
      page('property', 'Property and floor plans', 'One property: floor plans, amenities and photos.', ['Show floor plans and room types', 'Show what is included', 'Save a favourite'], 'LSG1', '8.3 A', 'keys'),
      page('pricing', 'Availability and pricing', 'What is open and what it costs, with when it was last checked.', ['Show rent and the known recurring charges', 'State what is included and what is not', 'Say plainly that a price is an estimate until the lease'], 'LSG2', '8.3 A, 8.3 B', 'calendar'),
      page('compare', 'Compare and shortlist', 'Floor plans side by side and the places you are keeping, without leaving any details.', ['Compare up to three floor plans', 'Keep a shortlist with your own labels and notes', 'Move it to your account once verified'], 'LSG9', '8.3 A, 8.3 F', 'checklist'),
    ] },
    ...LEASING_PERSONA_TABS.filter((t) => ['application', 'shared', 'costs'].includes(t.key)),
    { key: 'tour', label: 'Tour', area: 'teal', blurb: 'Book a tour with a person.', pages: [
      page('book', 'Book a tour', 'Choose a time for a staffed tour.', ['Show open tour times', 'Confirm and remind you', 'Let you reschedule'], 'LSG4', '8.3 D', 'calendar'),
      page('self', 'Self-guided tour', 'Check whether a tour you booked can be self-guided, with a person as the fallback. Access is simulated and opens no door.', ['Show every check and its result', 'Give time-limited access, only where the property supports it', 'Always offer a staffed tour instead'], 'LSG14', '8.3 D', 'keys'),
    ] },
    { key: 'ask', label: 'Ask', area: 'pink', blurb: 'Questions answered, and a person when you want one.', pages: [
      page('questions', 'Ask a question', 'Approved answers about floor plans, amenities, policies and tours.', ['Answer from approved information only', 'Never promise a price, discount or lease term', 'Offer a person at any point'], 'LSG3', '8.3 C', 'thinking'),
      page('person', 'Talk to a person', 'Leave your details and how you would like to be reached.', ['Ask for a call or an email', 'Say when you are free', 'Show who will reply'], 'LSG3', '8.3 C', 'wave'),
    ] },
    { key: 'apply', label: 'Apply', area: 'gold', blurb: 'Your saved choices and the application.', pages: [
      page('saved', 'Saved choices', 'The property and floor plan you saved, kept for you once you verify.', ['Keep your saved places', 'Keep where you first heard of us', 'Move them into your application'], 'LSG5', '8.3 F', 'checklist'),
      page('apply', 'Apply', 'A hand-off to the application. Screening, the lease and payment stay with their own systems.', ['Hand off to a simulated application page', 'Show status only when that system reports it', 'Offer a Campus Living invitation once a lease exists'], 'LSG5', '8.3 F, 8.4', 'thumbs-up'),
      page('share', 'Share with family', 'Choose what a family supporter sees, and stop it at any time.', ['Share saved places and one tour', 'See when it was opened', 'Stop one share or all of them'], 'LSG12', 'LE03-02', 'checklist'),
    ] },
    ...LEASING_PERSONA_TABS.filter((t) => !['application', 'shared', 'costs'].includes(t.key)),
    { key: 'me', label: 'Me', area: 'plum', blurb: 'Verify, and your contact choices.', pages: [
      page('me', 'Me', 'Verify who you are to save choices, book a tour or apply, and say how we may contact you.', ['Verify with an email address or phone', 'Choose how and when we contact you', 'Delete your saved details'], 'LSG1', '4.7, 8.3 F', 'wave'),
    ] },
  ],
  groups: [
    { title: 'Looking for a Home', blurb: 'Students at different points of choosing a place and applying, and the family helping them.', codes: ['visitor', 'verified', 'applicant', 'co_applicant', 'guarantor', 'supporter'] },
    { title: 'Leasing Team', blurb: 'Campus staff who lead leasing results, follow up and run tours.', codes: ['leasing_manager', 'consultant', 'tour_coordinator'] },
    { title: 'Marketing', blurb: 'Campus staff who create demand. One person prepares and a second approves and publishes.', codes: ['marketing_manager'] },
  ],
  profiles: [
    { code: 'visitor', name: 'Visitor', story: 'Just looking, not signed in', lockedCards: ['apply'], tabs: ['tour', 'ask'],
      welcome: { intro: 'You are looking around without an account. Availability and prices say when they were last checked, and a person can take over whenever you like.', firstSteps: ['Browse to see what is available and what it costs', 'Ask a question, or ask for a person', 'Book a staffed tour. No account is needed'] },
      includes: ['Searching, pricing and approved answers', 'Monthly fees charged on every lease, listed beside the rent on a property page', 'Booking a staffed tour with a reference to change it, and no account'],
      excludes: ['Saved choices and applying', 'Anything that needs to know who you are'],
      lockedNote: 'This needs to know who you are. Verify an email address or phone first; until then you are a visitor.' },
    { code: 'verified', name: 'Verified prospect', story: 'Verified, with saved choices', tabs: ['tour', 'ask', 'apply'],
      welcome: { intro: 'You have verified an email address or phone, so your choices can be kept. You are still not a resident, and no lease information is shown.', firstSteps: ['Browse and save the places you like', 'Book or change a tour', 'Apply, to hand your saved choices to the application'] },
      includes: ['Everything a visitor can do', 'Saved choices and tour bookings', 'A group or summer stay enquiry for several beds, from Me', 'The hand-off to the application'],
      excludes: ['Any resident or lease information (you are not a resident)'], lockedNote: 'Sign in as the persona it belongs to.', lockedCards: [] },
    ...LEASING_PERSONA_PROFILES,
  ],
}

const CONNECT: AppDef = {
  id: 'connect',
  homeIntro: 'The partnership at the level the agreement allows: agreed measures, obligations and milestones. Nothing here is resident-level.',
  relationshipHeading: 'Your access',
  publicEntry: false,
  summary: [
    'See the agreed scorecard for the properties your agreement covers, with definitions and dates.',
    'Track obligations, milestones and evidence on both sides.',
    'Receive reports only after a second person at Campus has approved them.',
    'Never see resident-level records. Small groups are hidden so nobody can be identified.',
  ],
  today: TODAY,
  tabs: [
    { key: 'home', label: 'Overview', area: 'blue', blurb: 'The partnership at a glance.', pages: [
      page('summary', 'Partnership summary', 'The agreement, the properties it covers and the agreed headline measures.', ['Show the agreement and its scope', 'Show agreed measures at the agreed level of detail', 'Show open actions and decisions'], 'CON2', '7.4 A', 'wave'),
      page('scorecard', 'Scorecard', 'Agreed measures with their definitions, sources and last refresh.', ['Show each measure with its definition', 'Show when the data was last updated', 'Hide any group too small to be anonymous'], 'CON3', '7.4 A, 7.4 F', 'idea'),
    ] },
    { key: 'obligations', label: 'Obligations', area: 'teal', blurb: 'What each side owes, by when, with evidence.', pages: [
      page('register', 'Obligation register', 'The commitments in the agreement, who owns each and where it stands.', ['List obligations with owner and due date', 'Show the evidence behind each', 'Show what is late'], 'CON4', '7.4 B', 'checklist'),
      page('calendar', 'Reporting calendar', 'When each report and deliverable is due.', ['Show upcoming dates', 'Remind the owner', 'Record that it was delivered'], 'CON4', '7.4 B', 'calendar'),
      page('evidence', 'Submit evidence', 'Hand over a deliverable with a reference code, never a link or a file in this demonstration.', ['Record the evidence reference', 'Show who has seen it', 'Ask a question about it'], 'CON4', '7.4 B', 'idea'),
    ] },
    { key: 'projects', label: 'Projects', area: 'pink', blurb: 'Milestones and decisions on a project.', pages: [
      page('milestones', 'Milestones', 'The schedule of an approved project and where it stands.', ['Show milestones and dates', 'Show the stage of the project', 'Show handover and stabilization steps'], 'CON4', '7.4 C', 'maintenance'),
      page('decisions', 'Decision log', 'Decisions and changes, at the level the agreement allows.', ['Show what was decided and when', 'Show who agreed', 'Link a decision to a milestone'], 'CON4', '7.4 C', 'thinking'),
    ] },
    { key: 'reports', label: 'Reports', area: 'gold', blurb: 'Published packs and the evidence room.', pages: [
      page('packs', 'Published packs', 'Reports that Campus approved before they reached you.', ['List approved packs by date', 'Show what each pack contains and its sources', 'Show who approved it'], 'CON3', '7.4 F', 'checklist'),
      page('room', 'Evidence room', 'Evidence for the agreement, with who opened what.', ['Show approved evidence', 'Record comments and replies', 'Show the access trail'], 'CON6', '7.4 F', 'thumbs-up'),
    ] },
    { key: 'me', label: 'Me', area: 'plum', blurb: 'Your organization, access and settings.', pages: [
      page('me', 'Me', 'Your organization, what your access covers, and when it is next reviewed.', ['Show the agreement and properties you can see', 'Show your access review date', 'Show your display settings'], 'CON1', '7.6', 'wave'),
    ] },
  ],
  groups: [
    { title: 'University Partners', blurb: 'People at a partner university. Each sees only what the agreement allows, never resident records.', codes: ['director', 'facilities'] },
  ],
  profiles: [
    { code: 'director', name: 'Housing director', story: 'Agreed aggregate measures and reports', tabs: ['obligations', 'reports'],
      welcome: { intro: 'You hold the partnership at the level the agreement allows: agreed measures, obligations and approved reports. Nothing here is about an individual resident.', firstSteps: ['Open Overview for the agreed scorecard and its definitions', 'Open Obligations to see what is due and what is late', 'Read the reports that have been approved for you'] },
      includes: ['Agreed aggregate occupancy and service measures', 'Obligations, the reporting calendar and approved reports', 'Explore your data: approved packages and obligations, from Home'],
      excludes: ['Resident-level records of any kind', 'Campus’s internal finance or commentary', 'Project milestone detail (a facilities matter)'],
      lockedNote: 'A housing director sees agreed measures and reports. Project detail belongs to the facilities role.' },
    { code: 'facilities', name: 'Facilities representative', story: 'Project milestones and building conditions', tabs: ['projects'],
      welcome: { intro: 'You follow the projects and building conditions covered by the agreement. You see milestones and decisions, not occupancy scorecards or resident records.', firstSteps: ['Open Projects for milestones and the decision log', 'Check building condition issues at the agreed level of detail', 'Ask the housing director for anything outside your role'] },
      includes: ['Project milestones and the decision log', 'Building condition issues at the level the agreement allows'],
      excludes: ['Resident-level records of any kind', 'Occupancy and service scorecards', 'Reports and the evidence room'],
      lockedNote: 'A facilities representative sees projects. Reports and obligations belong to the housing role.' },
  ],
}

export const APPS: Readonly<Record<ConstituentId, AppDef>> = { family: FAMILY, crew: CREW, leasing: LEASING, connect: CONNECT }

/** The profile a person gets without choosing one: the visitor of an app that opens to everyone, otherwise none. */
export const defaultProfile = (app: AppDef): ProfileDef | undefined => (app.publicEntry ? app.profiles[0] : undefined)

export const findProfile = (app: AppDef, code: string | null | undefined): ProfileDef | undefined => app.profiles.find((p) => p.code === code)

/**
 * The profile for a relationship the server reports: the app's words for that relationship, with the tabs and pages the server says it reaches (the server decides access; the client
 * only draws). Undefined when the app has no words for the code, so a relationship the client does not know shows nothing rather than a guess.
 */
export function profileFromServer(app: AppDef, relationshipCode: string, tabs: readonly string[], pageAccess: Readonly<Record<string, readonly string[]>>): ProfileDef | undefined {
  const words = findProfile(app, relationshipCode.toLowerCase())
  if (!words) return undefined
  const { pageAccess: _own, ...rest } = words
  return { ...rest, tabs, ...(Object.keys(pageAccess).length > 0 ? { pageAccess } : {}) }
}

/** Home and Me are always reachable; every other tab only when the profile lists it. */
export const canReachTab = (profile: ProfileDef, tabKey: string): boolean => tabKey === 'home' || tabKey === 'me' || profile.tabs.includes(tabKey)

/** The pages of a tab the profile may open (all of them unless the profile narrows the tab). */
export function pagesFor(profile: ProfileDef, tab: TabDef): readonly PageDef[] {
  const only = profile.pageAccess?.[tab.key]
  return only ? tab.pages.filter((p) => only.includes(p.key)) : tab.pages
}

/** The address of a tab landing page or one of its other pages. Home is the app's own address. */
export function tabRoute(app: AppDef, tab: TabDef, pageKey?: string): string {
  const base = tab.key === 'home' ? appBase(app) : `${appBase(app)}/${tab.key}`
  return pageKey && pageKey !== tab.pages[0]?.key ? `${base}/${pageKey}` : base
}

export const findTab = (app: AppDef, key: string | undefined): TabDef | undefined => app.tabs.find((t) => t.key === key)

/** Which tab an address belongs to (Home at the app's own address, Me at /me). */
export function tabForPath(app: AppDef, pathname: string): TabDef | undefined {
  const rest = pathname.replace(new RegExp(`^${appBase(app)}/?`), '').split('/')[0] ?? ''
  return findTab(app, rest === '' ? 'home' : rest)
}

/** The page at an address among those the profile may open, for the rail card: keyed by tab and page, a tab's landing page under the tab's name. */
export function pageForPath(app: AppDef, profile: ProfileDef, pathname: string): { key: string; title: string } | null {
  const path = pathname.replace(/\/+$/, '')
  for (const tab of tabsFor(app, profile)) {
    const found = pagesFor(profile, tab).find((p) => tabRoute(app, tab, p.key) === path)
    if (found) return { key: `${tab.key}/${found.key}`, title: found.key === tab.pages[0]?.key ? tab.label : found.label }
  }
  return null
}

/** The tabs a profile sees in its navigation: the app's order, only those the profile reaches (Home and Me always). */
export const tabsFor = (app: AppDef, profile: ProfileDef): readonly TabDef[] =>
  app.tabs.filter((t) => canReachTab(profile, t.key)).map((t) => (t.key === 'home' ? homeTab(app, profile) : t))

/** The Home tab a profile gets: a staff account's has none of the app's public pages. */
export const homeTab = (app: AppDef, profile: ProfileDef): TabDef => (profile.team ? TEAM_HOME : app.tabs.find((t) => t.key === 'home')!)
