import type { AppId } from '../../../../shared/product/product'
import { EXTENDED_PRODUCT_PAGES, EXTENDED_TRY_PEOPLE } from './extended'
import type { Availability, Item } from './content'

/**
 * The product pages of the About sites for Campus Family, Crew, Leasing and Connect, as data (one shared renderer, `ui/ProductPages.tsx`). Each page is a list of bands: tiles that
 * carry a Working, Preview or Planned label, a plain list, a table or numbered steps. Every claim describes what the demonstration does today, or says it is planned
 * (CLAUDE.md). Every person, company, property and university is fictional and every connection to another system is simulated. `pages.test.ts` keeps the shape honest.
 */

export type { Availability, Item }
export type ProductPose = 'wave' | 'checklist' | 'thumbs-up' | 'idea' | 'thinking'

export interface Band {
  id: string
  title: string
  lead?: string
  tone?: 'warm'
  items?: readonly Item[]
  list?: readonly string[]
  steps?: readonly { title: string; text: string }[]
  table?: { caption: string; head: readonly string[]; rows: readonly (readonly string[])[] }
}

export interface ProductPageData {
  path: string
  label: string
  title: string
  summary: string
  kicker: string
  pose: ProductPose
  bands: readonly Band[]
}

const w = (title: string, text: string): Item => ({ title, text, status: 'Working' })
const p = (title: string, text: string): Item => ({ title, text, status: 'Planned' })

export const PRODUCT_PAGES: Readonly<Record<AppId, readonly ProductPageData[]>> = {
  ...EXTENDED_PRODUCT_PAGES,
  family: [
    {
      path: 'relationships', label: 'Your relationship', title: 'You see what your relationship covers', summary: 'A guarantor, an authorized payer and an emergency contact each get a different, smaller view.', kicker: 'Your relationship', pose: 'wave',
      bands: [
        { id: 'three', title: 'Three relationships', lead: 'Each is a person with a reason to be involved. What the app shows follows the reason, and the server decides it.',
          table: { caption: 'What each relationship reaches', head: ['Relationship', 'Reaches', 'Never reaches'], rows: [
            ['Guarantor', 'Money, Documents and Move-in: the guaranty, proof, the charges you are responsible for and move-in steps.', 'The resident\'s maintenance, messages, community life or account settings.'],
            ['Authorized payer', 'Money only: the charges you are named to pay.', 'Documents, move-in steps and anything about the resident\'s day to day.'],
            ['Emergency contact', 'Emergency notices only, and their own contact number.', 'Money, documents, checklists and every other notice.'],
            ['Family supporter', 'What the resident chooses to share about the move, the tasks they give, property guides and building notices.', 'Money, documents, the lease, maintenance and messages.'],
            ['Move-in delegate', 'The arrival appointment, the tasks and pickups the resident gives, delay reports and building notices.', 'Money, documents, the lease and maintenance.'],
          ] } },
        { id: 'invite', tone: 'warm', title: 'Invited, then activated', lead: 'Nobody is signed up on your behalf. These steps all work today.',
          steps: [
            { title: 'An offer', text: 'A person on the property team offers an invitation for one relationship on one lease. They can revoke it until you activate.' },
            { title: 'Your link', text: 'You open the link, which carries a token and nothing about the resident, and check the details are right.' },
            { title: 'Activate', text: 'You set your own sign-in. From then on you reach only what your relationship covers.' },
          ] },
        { id: 'rules', title: 'The rules behind it', list: [
          'The relationship is the permission. Hiding a button is never the control: the server checks every request.',
          'A family account is its own access domain. No staff account reaches Family, and no family account reaches the property team\'s screens.',
          'No default view of the resident\'s maintenance requests, roommates, messages, community activity or settings, and no way to act as the resident.',
          'Sharing more later is a decision for the resident and a privacy review, and nothing is shared by default.',
        ] },
      ],
    },
    {
      path: 'tasks', label: 'Tasks and documents', title: 'What is asked of you, by when', summary: 'A task centre for a guarantor: what to sign, what proof to send and where each one stands.', kicker: 'Tasks and documents', pose: 'checklist',
      bands: [
        { id: 'works', title: 'What works today', lead: 'Documents are a status and a reference code. No document content is kept in the demonstration.',
          items: [
            w('Task centre', 'Every task shows its deadline, what is overdue or due soon first, and the page where it is done.'),
            w('Sign a guaranty', 'Signing is a simulated dialog, offered only to a named signer, and it shows completion once recorded.'),
            w('Send proof', 'Proof of insurance is given as a reference code. Its status, expiry and receipt are shown, never the document itself, with a reminder when the cover is ending.'),
            w('Know your obligation', 'The guaranty matched to you in plain words, its dated changes, your history and receipts, and a question tied to it. It comes from a simulated source and is not legal advice.'),
            w('Pay as an authorized payer', 'Your authority and its end date, your payment history and export, a declined payment and its next step, an autopay record you can end, reminders without amounts and a question tied to a payment. Every payment is simulated.'),
          ] },
        { id: 'not', tone: 'warm', title: 'What is not built', lead: 'Said plainly, so the page never implies more than it does.',
          items: [
            p('Staff review of proof', 'A property employee accepting or returning what you send. For now a status is shown and nothing reviews it.'),
            p('A real e-signature system', 'The signing dialog is a stand-in. Nothing here connects to a signing service.'),
          ] },
        { id: 'trust', title: 'What each task tells you', list: [
          'What it is, who it is for and which lease it belongs to.',
          'Its status and where that status came from.',
          'Its deadline, shown as a date and as how many days remain.',
          'Why you cannot act on it, when you cannot (for example, you are not a named signer).',
        ] },
      ],
    },
    {
      path: 'money', label: 'Charges and paying', title: 'Only the charges that are yours', summary: 'See what your relationship covers and pay through a hosted page that never asks for a card or bank detail here.', kicker: 'Charges and paying', pose: 'thumbs-up',
      bands: [
        { id: 'works', title: 'What works today',
          items: [
            w('Your charges', 'A simulated authority\'s record for each relationship: the charge, its status and its due date. It is not a ledger and is never added to the resident\'s.'),
            w('Pay', 'A hand-off to a simulated hosted payment page that records a reference. The amount is never in the request, and no card or bank field appears anywhere in the app.'),
            w('A confirmation', 'After paying, the reference and status show on the charge.'),
            w('An autopay record', 'An authorized payer can set up an autopay record with a limit and end date, and end it. It is a record only: nothing is collected.'),
          ] },
        { id: 'limits', tone: 'warm', title: 'Limits worth knowing', list: [
          'Nothing moves money. The demonstration connects to no payment system.',
          'A payer sees only the charges they are named to pay, and a guarantor only those the guaranty covers.',
          'An emergency contact has no Money page at all.',
        ] },
        { id: 'plan', title: 'Planned', items: [
          p('Plain-words statements', 'Explaining each line of a statement without making a second ledger. Not built.'),
        ] },
      ],
    },
    {
      path: 'movein', label: 'Move-in and notices', title: 'Arrival day, and what the building needs you to know', summary: 'A move-in checklist, arrival details and property notices, with emergencies kept apart from everything else.', kicker: 'Move-in and notices', pose: 'idea',
      bands: [
        { id: 'works', title: 'What works today',
          items: [
            w('Arrival and parking', 'Where to go and where to park on move-in day, as the property states it.'),
            w('Your checklist', 'Only the items that are yours as a guarantor. Mark one done and see who to ask if it is blocked.'),
            w('Property notices', 'Official notices with their source and time, never mixed with an offer.'),
            w('Your notification choices', 'Separate from the resident\'s. An emergency contact hears emergency notices only, and emergencies cannot be turned off.'),
          ] },
        { id: 'honest', tone: 'warm', title: 'Nothing is actually sent', list: [
          'The delivery log is worked out from your choices, so you can see what would be sent. No message leaves the demonstration.',
          'A notice says who it is from and when.',
        ] },
        { id: 'plan', title: 'Planned', items: [
          p('Resident-shared appointment and status', 'The resident\'s move-in appointment shown to you. This is a recorded decision: nothing about the resident is shared by default, so it is not built.'),
        ] },
      ],
    },
  ],

  crew: [
    {
      path: 'queue', label: 'The work queue', title: 'Work offered, accepted and assigned', summary: 'Offers that expire, a plain answer and a fixed-topic question, all inside the company\'s own view.', kicker: 'The work queue', pose: 'checklist',
      bands: [
        { id: 'works', title: 'What works today',
          items: [
            w('Offers', 'A job offered to the company shows its place, window and when the offer lapses. Expiry is worked out when you look, so it never goes stale.'),
            w('Accept or decline', 'Declining asks for a reason. Only a company that can take new work can accept, and the page says why when it cannot.'),
            w('Assign a worker', 'A dispatcher gives an accepted job to a worker who is able to take it. A job with a visit cannot be quietly reassigned.'),
            w('Ask a question', 'Pick a fixed topic and add a short note with no contact detail. The property replies in the same thread.'),
          ] },
        { id: 'who', tone: 'warm', title: 'Who sees which job', table: { caption: 'Crew roles', head: ['Role', 'Sees', 'Can'], rows: [
          ['Vendor administrator', 'The company, its workers and its documents, and every job of the company.', 'Everything a dispatcher can, plus run the company account.'],
          ['Dispatcher', 'Every job of the company.', 'Accept, decline, assign and ask.'],
          ['Field technician', 'Only the job or batch they are assigned or lead.', 'Work the visit and mark units.'],
        ] } },
        { id: 'rules', title: 'Rules', list: [
          'A vendor sees only its own company and its own jobs.',
          'Every change checks the company, the assignment and the state again in the database, and is audited with codes only.',
          'A suspended company or worker takes no new work, worked out from dates and a hand-set status.',
        ] },
      ],
    },
    {
      path: 'field', label: 'In the field', title: 'The visit, from arrival to hand-over', summary: 'Arrive, tick the checklist, record materials and labour, add sample evidence and complete.', kicker: 'In the field', pose: 'thumbs-up',
      bands: [
        { id: 'steps', title: 'One visit', steps: [
          { title: 'Arrive', text: 'Record arrival. Only the assigned person can, only on an accepted job.' },
          { title: 'Do and tick', text: 'Work through a fixed checklist, and add the materials and the labour used.' },
          { title: 'Show it', text: 'Attach one of five sample pictures as evidence. In the demonstration it is a code, never a file.' },
          { title: 'Hand over', text: 'Complete the visit. The page lists what is still missing before it can be handed over.' },
        ] },
        { id: 'unit', title: 'New: notes on the unit', lead: 'Two things you can add beside the visit.', items: [
          w('Unit checks', 'Pest, water or unit inspection checks, answered item by item on the visit page once you have arrived.'),
          w('Record on unit', 'From the work queue, say a unit was treated, something needs replacing, a part was used or a door or lock was repaired.'),
        ] },
        { id: 'blocked', tone: 'warm', title: 'When it cannot be done', lead: 'Four fixed reasons can block a visit (for example no access), so the property sees why, not just that it stopped.', list: [
          'A blocked visit is kept with its reason and shown to the property.',
          'Nothing here changes the formal work order status: the property decides.',
        ] },
        { id: 'plan', title: 'Planned', items: [
          p('Door and access credentials', 'Time-bound credentials from an access-control system. Not built, and no credential is issued.'),
          p('Real photo upload', 'The demonstration takes a sample code, not a file.'),
        ] },
      ],
    },
    {
      path: 'unit', label: 'Unit records and checks', title: 'Say what you found in the unit', summary: 'Record a treatment, a replacement, a used part or a door repair, and run a pest, water or unit check, without a single photo or name.', kicker: 'Unit records and checks', pose: 'thumbs-up',
      bands: [
        { id: 'record', title: 'Record on unit', lead: 'On an accepted job that names a unit, the work queue has a Record on unit button. Add a note of up to 200 characters, leaving out names, emails and phone numbers.',
          table: { caption: 'What you can record and where the office sees it', head: ['What happened', 'Where the office sees it'], rows: [
            ['The unit was treated', 'Furniture, pests and water review'],
            ['Something needs replacing', 'Furniture, pests and water review'],
            ['A part was used', 'Stores, turn materials and warranties review'],
            ['A door or lock was repaired', 'Access, keys and site security review'],
          ] } },
        { id: 'rules', tone: 'warm', title: 'How it behaves', list: [
          'The property office sees the record and closes it. It does not change the work order.',
          'Only jobs you can already see are offered, and only once accepted.',
          'The same record already waiting on a unit is not added twice.',
        ] },
        { id: 'checks', title: 'Unit checks', lead: 'On the visit page, after you have arrived, the person assigned to the job can record a check. Every item gets one answer, including Not checked, so a check never reads as passing what nobody looked at.',
          table: { caption: 'The three checks', head: ['Check', 'Looks at', 'Answers'], rows: [
            ['Pest check', 'Kitchen, bathroom, bedrooms, entry, bins and storage', 'Clear, Signs seen, Pests seen, Not checked'],
            ['Water check', 'Kitchen sink, bathroom sink, shower or tub, toilet, ceilings', 'Dry, Damp or stain, Leaking, Not checked'],
            ['Unit inspection', 'Smoke alarm, fire extinguisher, windows and locks, outlets and switches, taps and drains, heating and cooling', 'Good, Worn, Damaged, Missing, Not checked'],
          ] } },
        { id: 'honest', title: 'Kept simple on purpose', list: [
          'A check is codes only: no photos, files or free text, and nothing about who lives there.',
          'Checks are online only.',
          'Move-in and move-out checks belong to the property team, who have their own Field checks page in Campus Insights under Work.',
        ] },
      ],
    },
    {
      path: 'review', label: 'Review and turn crews', title: 'The property checks the work', summary: 'Accept, send back or reject with a reason, and plan turn crews by floor and phase.', kicker: 'Review and turn crews', pose: 'checklist',
      bands: [
        { id: 'review', title: 'Review', lead: 'These are the property team\'s screens, shown here so a vendor knows what to expect.',
          items: [
            w('Accept, send back or reject', 'A fixed reason goes with every decision. A job is sent back for rework at most twice, and the visit returns to arrived so the vendor can fix it.'),
            w('Late review', 'A job waiting more than two days is flagged. That limit is an untuned starting value.'),
            w('Every decision is audited', 'With codes, so a result can be traced to what happened.'),
          ] },
        { id: 'turns', tone: 'warm', title: 'Turn crews', lead: 'A turn is the work between one resident leaving and the next arriving.',
          items: [
            w('A batch', 'One crew lead\'s day on one floor of one building, in one phase: repair, paint, clean or furnish.'),
            w('Each unit', 'Pending, done or rework, with a fixed reason for rework.'),
            w('Readiness', 'Ready, waiting or past, read from the turn board and never moving it.'),
          ] },
        { id: 'limits', title: 'Limits', list: [
          'Starting limits are 12 units to a batch, 8 batches a day per lead and 14 days ahead. They are untuned.',
          'A batch needs an approved company and a lead who can take the day.',
        ] },
      ],
    },
    {
      path: 'scorecards', label: 'Scorecards', title: 'The company\'s own work, measured', summary: 'Seven measures of a company\'s work, shown to the company and to the property, with no worker named.', kicker: 'Scorecards', pose: 'idea',
      bands: [
        { id: 'measures', title: 'What is measured', lead: 'Seven measures, each a ratio of sums over the last 90 days, so a small job never counts as much as a big one. A measure with nothing behind it says so and is never zero.',
          items: [
            w('Acceptance time and decline rate', 'Average hours from an offer to the company accepting, and declined over answered.'),
            w('First-time fix and rework rate', 'Accepted with no rework round over closed jobs, and jobs sent back at least once over jobs reviewed.'),
            w('Late finish', 'Visits finished after their booked day over visits handed over.'),
            w('Evidence completeness and compliance expiry', 'Hand-overs with every checklist item and a before and an after picture, and documents ended or ending within 30 days.'),
            w('Rework heat map', 'Where rework concentrates across properties, watched by monitors that tell the property team when a company runs behind.'),
          ] },
        { id: 'rules', tone: 'warm', title: 'Rules', list: [
          'A company sees only its own scorecard, and only manager roles see it at all.',
          'No worker is ranked or named.',
          'The starting values are untuned and the page says so.',
        ] },
        { id: 'plan', title: 'Planned', items: [
          p('Invoices and payment status', 'Submitting an invoice is not approving it. Not built, and no vendor action ever authorizes a posting or a payment.'),
        ] },
      ],
    },
  ],

  leasing: [
    {
      path: 'browse', label: 'Browse and compare', title: 'What is open, and how sure we are', summary: 'Public pages for each property with rate-card rent and open beds, each with the date it was checked.', kicker: 'Browse and compare', pose: 'idea',
      bands: [
        { id: 'works', title: 'What works today', lead: 'Open to anyone, with no account.',
          items: [
            w('Properties and amenities', 'Each property has a page with its amenities and a plain description.'),
            w('Open beds', 'A count with its as-of date and a label for how recent it is. Few left, none left and unknown are told apart.'),
            w('Rent', 'The rate card alone. It is never an all-in price, and no revenue assumption is used.'),
            w('Fees on every lease', 'Under the rent, a property page lists the monthly fees every lease carries, by name and amount, on top of rent. When none is recorded, nothing is shown.'),
          ] },
        { id: 'honest', tone: 'warm', title: 'How it stays honest', list: [
          'An unknown count says unknown. It is never shown as zero.',
          'The labels are Recent, Older and No count, so you can judge the number.',
          'Nothing here promises a bed, a price or a date.',
          'The fee list covers monthly fees charged on every lease. It is not a total of everything you might pay.',
        ] },
        { id: 'plan', title: 'Planned', items: [
          p('Roommate search', 'Finding people to share with. Not built.'),
          p('Photos and virtual tours', 'Not built.'),
        ] },
      ],
    },
    {
      path: 'tours', label: 'Tours', title: 'See it with a person', summary: 'Book a staffed tour at a time that is free, then find, move or cancel it with your reference.', kicker: 'Tours', pose: 'wave',
      bands: [
        { id: 'steps', title: 'Booking', steps: [
          { title: 'Choose a time', text: 'Times for the next two weeks, starting tomorrow, from the property\'s weekly windows less the tours already booked.' },
          { title: 'Confirm', text: 'You get a reference. You and the property hold the same booking.' },
          { title: 'Change your mind', text: 'Find the booking by reference and the email you used. Move it twice at most, or cancel.' },
        ] },
        { id: 'rules', tone: 'warm', title: 'Limits and fallbacks', list: [
          'Three bookings a day per email, which is an untuned starting value.',
          'Places and the daily limit are checked again in one transaction, so two people cannot take the same last time.',
          'A reminder is worked out and shown, never sent.',
          'A property with no windows says so and offers a person instead.',
        ] },
        { id: 'plan', title: 'Planned', items: [p('Self-guided tours', 'Only for properties that can support them safely, with a person as the fallback. Not built.')] },
      ],
    },
    {
      path: 'ask', label: 'Questions and a person', title: 'Answers you can trust, and a person when you want one', summary: 'Approved answers to common questions, and a hand-off to a human who follows up.', kicker: 'Questions and a person', pose: 'thinking',
      bands: [
        { id: 'answers', title: 'Approved answers', lead: 'Fourteen fixed answers under one wording version. None may use a promising word, so no answer can promise a price, discount or lease term.',
          items: [w('Ask', 'Choose or search the approved answers about floor plans, amenities, policies and tours.')] },
        { id: 'person', tone: 'warm', title: 'Talk to a person', lead: 'Leave a fixed topic, an optional note and how you would like to hear back.',
          list: [
            'Your consent is recorded with the wording version you saw.',
            'A note is plain text of at most 300 characters and holds no email address.',
            'A simple bot check runs, and five questions a day per email is the starting limit (untuned).',
            'A new and a repeated question get the same reply, so the form never says whether an address was seen.',
          ] },
        { id: 'plan', title: 'Planned', items: [p('A prospect assistant', 'A conversational helper has a named slot and stays off. Nothing converses with a visitor today.')] },
      ],
    },
    {
      path: 'apply', label: 'Save and apply', title: 'From looking to a lease, without losing your place', summary: 'Verify, save up to five places and hand off to the application, which is simulated.', kicker: 'Save and apply', pose: 'checklist',
      bands: [
        { id: 'steps', title: 'The path', steps: [
          { title: 'Verify', text: 'Confirm an email or phone with a code. In the demonstration the code is shown on screen and only a hash is kept.' },
          { title: 'Save', text: 'Keep up to five places and choose how we may contact you.' },
          { title: 'Hand off', text: 'Start one application. The application system is simulated, so its status moves only when it reports.' },
          { title: 'Lease signed', text: 'A report of a signed lease issues a Campus Living invitation code carrying your first name, the property and the source. No resident account is made.' },
        ] },
        { id: 'rules', tone: 'warm', title: 'Rules', list: [
          'Saving, contact choices and the hand-off need a verified email.',
          'An earlier enquiry with the same email is linked only after you verify, and it is never changed.',
          'Codes last 15 minutes, allow five tries and five codes a day per channel (untuned).',
        ] },
        { id: 'plan', title: 'Planned', items: [p('Screening, the lease and payment', 'They stay with their own systems. Nothing here replaces them.')] },
      ],
    },
    {
      path: 'group', label: 'Group and summer stays', title: 'Need several beds? Ask once', summary: 'A short enquiry for a summer, intern or group stay, from an organisation that needs more than one bed.', kicker: 'Group and summer stays', pose: 'wave',
      bands: [
        { id: 'steps', title: 'How to ask', lead: 'It works for a verified prospect or an applicant, on the Me page.', steps: [
          { title: 'Verify first', text: 'Sign in as a verified prospect or an applicant and open Me.' },
          { title: 'Fill in four things', text: 'The property, who is asking (up to 100 characters), how many beds (1 to 500) and the arrival date, after today.' },
          { title: 'Send', text: 'It goes to the leasing team, who see it in the Summer and short stays review in Campus Insights.' },
          { title: 'Wait for a person', text: 'Nothing is held or priced until the team answers.' },
        ] },
        { id: 'works', title: 'What works today', items: [
          w('Group or summer stay card', 'One short form on Me for a property with a public listing.'),
          w('A person on the other side', 'The enquiry lands in the leasing team\'s short stay review, with the organisation, beds and arrival date.'),
        ] },
        { id: 'honest', tone: 'warm', title: 'What it does not do', list: [
          'It does not hold a block of beds or quote a price.',
          'No confirmation is emailed. The page says it was sent.',
          'It is not an application, and nothing is signed or paid.',
        ] },
      ],
    },
    {
      path: 'team', label: 'For the leasing team', title: 'Why leads are lost, and openings that run late', summary: 'Two additions for staff: record why a lead did not go ahead, and see signed beds in units that will not be ready in time.', kicker: 'For the leasing team', pose: 'thinking',
      bands: [
        { id: 'lost', title: 'Lost reasons', lead: 'For a leasing consultant: on the Follow up tab, the next step page of a lead has a Did not go ahead? card.',
          table: { caption: 'The six reasons', head: ['Reason', 'Use it when'], rows: [
            ['Price', 'The cost is what put them off.'],
            ['Location', 'The place does not suit them.'],
            ['No reply from them', 'They stopped answering.'],
            ['Chose somewhere else', 'They took another place.'],
            ['Plans changed', 'They no longer need a place as they did.'],
            ['Nothing available', 'There was no bed that fitted.'],
          ] } },
        { id: 'where', tone: 'warm', title: 'Where the reasons go', list: [
          'The Lead desk review in Campus Insights counts them, shown beside the warehouse history and never added to it.',
          'Recording a reason is what the person said or did, not a proof of why.',
        ] },
        { id: 'late', title: 'Openings running late', lead: 'For the leasing manager, on the Recovery tab. It appears only when an opening is running late.', items: [
          w('Signed beds affected', 'For each late opening: the property, the planned opening date, the units now forecast later and the signed beds they hold.'),
          p('Fee waiver proposal', 'A leasing manager proposing to waive a fee. Not built.'),
        ] },
      ],
    },
  ],

  connect: [
    {
      path: 'agreements', label: 'Agreements and access', title: 'What an agreement lets you see', summary: 'Access follows the agreement: which properties, which features and which people.', kicker: 'Agreements and access', pose: 'wave',
      bands: [
        { id: 'works', title: 'What works today',
          items: [
            w('Agreements and entitlements', 'Each agreement lists the properties it covers and the features it allows. A feature outside the agreement is not shown.'),
            w('Property summary', 'Aggregate counts for a property. A group too small to be anonymous is hidden, not rounded.'),
            w('Access review', 'When your access is next reviewed, and who can end it.'),
          ] },
        { id: 'never', tone: 'warm', title: 'Never included by default', list: [
          'Resident-level records of any kind: conduct, wellness, academic or enrolment.',
          'Resident rosters, or unrestricted work-order notes and resident messages.',
          'Campus internal finances and employee commentary.',
          'Anything that needs a separately approved data-sharing workflow, with purpose, scope, retention and audit, rather than a dashboard.',
        ] },
        { id: 'plan', title: 'Planned', items: [p('Link to project and asset results', 'Tying partnership performance to the results of a project or asset. Not built.')] },
      ],
    },
    {
      path: 'measures', label: 'Scorecard and reports', title: 'Measures both sides agreed', summary: 'Four agreed bed-count measures with their definitions, and reporting packages approved before you see them.', kicker: 'Scorecard and reports', pose: 'idea',
      bands: [
        { id: 'works', title: 'What works today',
          items: [
            w('The scorecard', 'Four agreed bed-count measures: rentable, leased and vacant beds, and leased occupancy. Each has a definition, a source note and a refresh date, and one with no data says so and is never zero.'),
            w('Reporting packages', 'A package freezes its measures when it is made, so what you read does not change afterwards.'),
            w('Approval', 'A package is visible to you only after someone other than its author approved it, and the check repeats at the moment of approval.'),
          ] },
        { id: 'rules', tone: 'warm', title: 'Rules', list: [
          'Small numbers are suppressed by one rule everywhere, so no screen can pick a person out.',
          'Reports are in the app only. There is no email delivery.',
          'A rejected package is kept, with its reason, and is never shown to a partner.',
        ] },
      ],
    },
    {
      path: 'obligations', label: 'Obligations and evidence', title: 'A commitment is complete only with its proof', summary: 'What each side owes, by when, and the evidence that closes it.', kicker: 'Obligations and evidence', pose: 'checklist',
      bands: [
        { id: 'works', title: 'What works today',
          items: [
            w('The register', 'Every obligation with its owner, due date and state. Due soon is within 14 days, an untuned starting value.'),
            w('Hand over evidence', 'A title and a reference code, never a link or a file. Campus accepts it or returns it with a fixed reason.'),
            w('Records', 'Staff can record a related item and mark it done.'),
          ] },
        { id: 'rule', tone: 'warm', title: 'The rule', lead: 'An obligation is complete only with its evidence, and the evidence has to be accepted, not just sent.', list: [
          'Evidence is attached to the obligation it answers.',
          'Returned evidence keeps its reason so the next attempt is clearer.',
          'Staff reach the same register through the property team\'s screens, scoped to the agreements they serve.',
        ] },
      ],
    },
    {
      path: 'room', label: 'Evidence room and notices', title: 'A shared place for what was agreed', summary: 'Approved packages and accepted evidence, short plain comments, resource links and relayed notices.', kicker: 'Evidence room and notices', pose: 'thumbs-up',
      bands: [
        { id: 'room', title: 'Evidence room',
          items: [
            w('Read', 'Approved packages and accepted evidence for the agreement.'),
            w('Comment', 'A required note of at most 200 plain characters with no address or link. At most three of your comments wait per package, and Campus replies once to each.'),
            w('Audit', 'Opening the room and commenting are recorded by role and time. What you read is never recorded.'),
          ] },
        { id: 'relay', tone: 'warm', title: 'Links and relayed notices',
          items: [
            w('Resource links', 'https addresses only. A link stays a draft until a second person approves it.'),
            w('Relayed emergency notices', 'The source\'s own words, of at most 200 characters, with the source, when it was issued, when it was relayed and whether it is current or earlier.'),
          ] },
        { id: 'rules', title: 'Rules', list: [
          'A relayed notice is never a Campus service notice. The originator stays the authority.',
          'Access to the evidence room is reviewed periodically through the same route as every other access.',
        ] },
      ],
    },
  ],
}

export interface TryPerson { name: string; story: string; intro: string; sees: readonly string[]; never: readonly string[] }

/** The fictional people each app offers, with what each sees and never sees. A test keeps the names in step with the app's profiles (`features/constituent/domain/apps.ts`). */
export const TRY_PEOPLE: Readonly<Record<AppId, readonly TryPerson[]>> = {
  ...EXTENDED_TRY_PEOPLE,
  family: [
    { name: 'Guarantor', story: 'Guarantor on one lease', intro: 'Guarantees one lease and is asked to sign, send proof and help on move-in day.', sees: ['Tasks and deadlines', 'The guaranty and proof of insurance', 'The charges the guaranty covers', 'Move-in steps and property notices'], never: ['The resident\'s maintenance, messages or community life', 'Charges that are not the guarantor\'s'] },
    { name: 'Authorized payer', story: 'Pays specific charges only', intro: 'Named to pay certain charges and nothing else.', sees: ['The charges they are named to pay', 'A simulated hosted page to pay them'], never: ['Documents and move-in steps', 'Any detail of the resident\'s day to day'] },
    { name: 'Emergency contact', story: 'Hears about emergencies only', intro: 'Is told when the property has an emergency.', sees: ['Emergency notices for the property'], never: ['Money and documents', 'Every notice that is not an emergency'] },
    { name: 'Family supporter', story: 'Supports, with no contract', intro: 'Is invited by the resident, who chooses what to share and can stop at any time.', sees: ['Shared move-in progress and tasks', 'Property guides, arrival details and building notices'], never: ['Money, documents and the lease', 'Anything the resident has not shared'] },
    { name: 'Move-in delegate', story: 'Helps with arrival only', intro: 'Is asked by the resident to help on move-in day.', sees: ['The shared appointment and a text pass', 'Tasks, pickups and notices given to them'], never: ['Money, documents and the lease', 'Maintenance records'] },
  ],
  crew: [
    { name: 'Vendor administrator', story: 'Runs the company account', intro: 'Runs a fictional company\'s account, its workers and its documents.', sees: ['The company, its coverage and documents', 'Every job and batch of the company', 'The company\'s scorecard'], never: ['Any other company', 'The property\'s internal notes'] },
    { name: 'Dispatcher', story: 'Accepts and assigns work', intro: 'Accepts offers and gives work to the right worker.', sees: ['The work queue', 'Turn batches', 'The company\'s scorecard'], never: ['Company administration', 'Invoices'] },
    { name: 'Field technician', story: 'Does the work on site', intro: 'Does the work and records it.', sees: ['Only the job or batch they are assigned or lead', 'The visit, checklist and evidence', 'Unit checks and records on their own job'], never: ['Other workers\' jobs', 'The company\'s scorecard'] },
  ],
  leasing: [
    { name: 'Visitor', story: 'Just looking, not signed in', intro: 'Looks around with no account.', sees: ['Properties, amenities and rate-card rent', 'Open beds with their as-of date', 'Tours and approved answers'], never: ['Anything saved', 'Any resident or lease data'] },
    { name: 'Verified prospect', story: 'Verified, with saved choices', intro: 'Has verified an email and kept some places.', sees: ['Everything a visitor sees', 'Saved places and contact choices', 'The application hand-off'], never: ['Any resident or lease data', 'Another prospect\'s choices'] },
    { name: 'Applicant', story: 'Completing an application', intro: 'Is completing an application and wants to know what is still outstanding.', sees: ['Their own application tasks and status', 'Saved places and the application hand-off'], never: ['Screening decisions', 'Anyone else’s application'] },
    { name: 'Co-applicant', story: 'Invited to someone’s application', intro: 'Was invited to another person’s application with an account of their own.', sees: ['Their own tasks on that application'], never: ['The main applicant’s documents and details', 'Screening decisions'] },
    { name: 'Guarantor', story: 'Guaranteeing someone’s lease', intro: 'Was invited to guarantee another person’s lease, with an account of their own made from the invitation link.', sees: ['Their own tasks and where the application stands'], never: ['The applicant’s documents and details', 'Payments and screening'] },
    { name: 'Family supporter', story: 'Helping a student choose', intro: 'Helps a student compare places and attend a tour without taking over their account.', sees: ['Public property content', 'What the student chooses to share'], never: ['Application status and lease documents', 'Payments and resident data'] },
    { name: 'Leasing consultant', story: 'Follows up and books tours', intro: 'Responds to prospects and moves them towards an application, at assigned properties.', sees: ['Their assigned properties', 'The lead and follow-up sections, with a reason when a lead does not go ahead'], never: ['Unrelated properties', 'Screening detail'] },
    { name: 'Tour coordinator', story: 'Runs tour day', intro: 'Makes sure each tour is safe, prepared and recorded.', sees: ['Their assigned property', 'The tour day sections'], never: ['Unrelated prospect records', 'Resident information'] },
    { name: 'Leasing manager', story: 'Leads leasing results', intro: 'Watches the funnel, the team and the recovery plan.', sees: ['Their assigned properties', 'The funnel, team and recovery sections'], never: ['Applicant-sensitive records', 'Properties outside their scope'] },
    { name: 'Marketing manager', story: 'Creates qualified demand', intro: 'Manages property content, campaigns and lead quality for a region.', sees: ['Their assigned region', 'The content, campaign and audience sections'], never: ['Applicant screening', 'Resident private data'] },
  ],
  connect: [
    { name: 'Housing director', story: 'Agreed aggregate measures and reports', intro: 'Represents a fictional university in a partnership agreement.', sees: ['The agreement and its properties', 'The scorecard and approved packages', 'Obligations and the evidence room'], never: ['Resident-level records', 'Campus\'s internal finances'] },
    { name: 'Facilities representative', story: 'Project milestones and building conditions', intro: 'Follows the buildings and projects an agreement covers.', sees: ['Project milestones and decisions at the agreed level'], never: ['The scorecard unless the agreement allows it', 'Resident-level records'] },
  ],
}
