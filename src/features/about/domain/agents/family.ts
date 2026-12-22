import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const FAMILY_PLAN: AppPlan = {
  headline: 'Clear guidance for the people helping from a distance',
  lead: 'A parent or guarantor wants to do the right thing without prying. The proposal explains exactly what is asked of them, and says plainly what is not theirs to see.',
  why: [
    'Families arrive occasionally, often anxious and usually with a deadline: a guaranty to sign, a payment to make, a move-in to plan. They do not learn the system, so every unclear step becomes a phone call, frequently to the student and then to the office.',
    'Privacy is the heart of this app. A relationship grants a narrow view, it can be withdrawn, and a student is an adult. Intelligence must make the narrow view easier to understand, never quietly widen it.',
  ],
  tailored: cards([
    ['Scope before anything', 'What may be seen is worked out by the server before any question is considered.'],
    ['Says what is not shared', 'Instead of a vague answer, it states that this is the resident’s to share.'],
    ['Written for occasional visitors', 'Plain words, no jargon, one next step at a time.'],
    ['Money with care', 'It explains status and points to the secure payment page. It never asks for card or bank details.'],
    ['No inference about the student', 'It does not guess where they are, how they are doing or what they spend.'],
  ]),
  moments: moments([
    ['An invitation arrives', 'A long email and no idea which parts matter.', 'A three-step list with what each is, why it is asked and by when.'],
    ['A payment question', 'A call to the office that ends in “we cannot discuss that”.', 'What this payer may see, what the status is, and who to ask about the rest.'],
    ['Move-in week', 'The family and the student work from different information.', 'A shared checklist containing only what the resident agreed to share.'],
  ]),
  agents: [
    agent('tasks', 'Family Task Guide', 'Proposed', 'Tells you what is yours to do, and nothing more.', 'Parents, guarantors and payers', 'A question, a new task or a date coming up.',
      ['Lists only your delegated tasks', 'Explains each in plain words', 'Says clearly when something is not shared with you'], 'A short answer and a checklist.', 'Handles routine steps', 'Widens what you can see because you asked nicely.', 'Less confusion for families and fewer calls for staff.', 'The task centre and relationship rules work today, with no model.'),
    agent('guaranty', 'Guaranty and Document Guide', 'Proposed', 'Walks a guarantor through the paperwork.', 'Guarantors', 'An invitation, a missing document or a question.',
      ['Explains what is required and how to send it securely', 'Shows what is complete and what is left', 'Hands off to a person for judgement calls'], 'A checklist and support hand-off.', 'Handles routine steps', 'Interprets legal effect or decides who qualifies.', 'Complete packets sooner and fewer last-week scrambles.', 'Document tasks and a simulated signing step exist today.'),
    agent('payments', 'Payment Responsibility Guide', 'Proposed', 'Explains what is due from you and where to pay it.', 'Authorized payers', 'A due date, a status change or a question.',
      ['States the status the payment system reports', 'Links to the secure payment page', 'Opens a support case for disputes'], 'A safe explanation and a link.', 'Handles routine steps', 'Collects card details, promises settlement or changes a balance.', 'Fewer missed payments and less worry.', 'Charges by relationship and a simulated hand-off work today.'),
    agent('arrival', 'Move-In Coordinator for Families', 'Proposed', 'Helps everyone turn up prepared.', 'Families and residents', 'A move-in date or a change to the arrival plan.',
      ['Combines shared tasks with public arrival information', 'Reminds by the channel you chose', 'Asks the resident before sharing anything more'], 'A shared logistics checklist.', 'Handles routine steps', 'Reveals anything the resident has not chosen to share.', 'Calmer move-ins with the resident in control.', 'A move-in checklist and notice choices exist today.'),
  ],
  connects: cards([
    ['From Living', 'Only items the resident has shared appear here.'],
    ['From Leasing', 'A confirmed guaranty need can start an invitation.'],
    ['To the property team', 'Support cases arrive with the question and context, not the family’s whole history.'],
  ]),
  never: ['Show anything beyond the relationship’s grant', 'Keep working after a grant is withdrawn or expires', 'Speak to the student’s grades, health, whereabouts or habits', 'Take card or bank details in conversation', 'Give legal advice'],
  rollout: cards([
    ['1. Permissions proven', 'Delegation, expiry and withdrawal tested before any intelligence is added.'],
    ['2. Explain', 'Plain-language answers about delegated tasks and documents.'],
    ['3. Remind and coordinate', 'Consented reminders and shared move-in planning.'],
  ]),
  measures: measures([
    ['Tasks done on time', 'Share of delegated tasks completed by their date', 'Unauthorized disclosure, which must be zero'],
    ['Fewer calls', 'Support contacts per invited family member', 'Access attempted after expiry'],
  ]),
  faq: faqs([
    ['Can I ask about my student?', 'You can ask anything; it answers only within your grant and tells you when something is theirs to share.'],
    ['What if the resident withdraws access?', 'It ends at once, including in the assistant.'],
  ]),
}
