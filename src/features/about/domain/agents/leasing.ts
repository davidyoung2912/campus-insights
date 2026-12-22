import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const LEASING_PLAN: AppPlan = {
  headline: 'A quick, honest answer at any hour, and a person when it matters',
  lead: 'Students and families search late at night, in groups and against a term date. The proposal helps them move forward while never promising what nobody has checked.',
  why: [
    'A prospect who waits two days for a reply has usually toured somewhere else. Yet the worst answer is a confident wrong one: a bed that is gone, a price that is not the price, a suggestion that someone would or would not be approved. Campus Leasing already refuses to do those things. Intelligence here is about being faster and clearer inside exactly the same limits.',
    'It is also where fairness matters most. Everyone asking the same question should get the same substance. So matching is done by rules anyone can read, on what the person chose to say, and the model’s part is limited to understanding the question and wording the answer from approved content.',
  ],
  tailored: cards([
    ['Speaks student housing', 'It knows a bed from a unit, a term from a month, how a roommate group works and why a guarantor is asked for.'],
    ['Only published, only dated', 'Availability and rent always carry the date they were checked. An unknown count stays unknown.'],
    ['No sizing people up', 'It never infers who someone is, never scores applicants and never steers anyone toward or away from a property.'],
    ['Works without an account', 'A visitor gets help without signing in, and nothing personal is kept until they choose to leave it.'],
    ['Hands over gracefully', 'The consultant receives the question, what was already said and what is still open, so nobody repeats themselves.'],
  ]),
  moments: moments([
    ['11 p.m., a first-year looking', 'Fills in a form and hears nothing until the office opens.', 'Gets the published options that fit, the date each was checked, an approved answer to the parking question and three free tour times.'],
    ['A half-finished application', 'The applicant cannot tell what is missing and gives up.', 'A plain checklist of what is left and why it is asked, with a person one tap away.'],
    ['A consultant’s morning', 'Reads through every lead to decide whom to call.', 'A queue ordered by who is waiting and why, each with a drafted reply to edit.'],
  ]),
  agents: [
    agent('concierge', 'Prospect Concierge', 'Proposed', 'Answers the questions people actually ask, and helps them take the next step.', 'Prospects and families', 'A question on the site, a new inquiry or a conversation left unfinished.',
      ['Understands the question in everyday words and asks a clarifying one if needed', 'Answers from approved content with the date checked', 'Offers a tour or a hand-off to a person'], 'An answer, a next step and, with consent, a tidy lead record.', 'Handles routine steps', 'Negotiates rent, judges eligibility or promises anything unpublished.', 'Fewer inquiries lost overnight, and consistent answers for everyone.', 'Fourteen approved answers and a consented hand-off work today, with no model.'),
    agent('match', 'Property Match Guide', 'Proposed', 'Helps compare floor plans and properties on what the person says matters.', 'Prospects choosing between options', 'Someone asks for options.',
      ['Gathers stated wishes: term, budget, features, group size', 'Ranks published options by a visible rule', 'Explains each trade-off plainly'], 'A short comparison with reasons and as-of dates.', 'Explains and drafts', 'Guesses at anything about the person that they did not say.', 'People find a fit faster and tour the right place.', 'Browse and compare pages with published rent and dated availability work today.'),
    agent('tour', 'Tour Planner', 'Partly built', 'Looks after the visit from first interest to follow-up.', 'Prospects, touring families and tour coordinators', 'A booking, a change, a missed visit or a completed tour.',
      ['Offers only free times', 'Drafts the directions and what to bring', 'Follows up with next steps and a task for staff'], 'A confirmed booking, an itinerary and a follow-up list.', 'Handles routine steps', 'Books without the visitor’s confirmation or grants access to a building.', 'More people arrive, and staff stop juggling calendars.', 'Booking, moving, cancelling and a staffed tour day work today. Personalized messages are new and nothing is sent.'),
    agent('apply', 'Application Guide', 'Partly built', 'Explains what is left to do, in plain words.', 'Applicants, co-applicants and guarantors', 'Help is opened, an item is overdue or someone asks for status.',
      ['Shows only that person’s own steps', 'Explains why each document is requested', 'Raises a support case when something is stuck'], 'A personal checklist and a clear way to a person.', 'Handles routine steps', 'Assesses credit or screening, or hints at the likelihood of approval.', 'Fewer abandoned applications and fewer “where am I?” calls.', 'A working checklist with simulated services exists; plain-language guidance is new.'),
    agent('followup', 'Consultant Follow-Up Copilot', 'Partly built', 'Gets the next conversation ready.', 'Leasing consultants and managers', 'A lead waits, goes quiet or comes back.',
      ['Summarizes what the person has asked and been told', 'Drafts a reply in the property’s voice', 'Orders the queue by waiting time and service commitments, with the reason shown'], 'An editable draft and an ordered queue.', 'Prepares for approval', 'Sends a message a consultant has not read.', 'More of the day spent talking to people, less writing them up.', 'A lead desk with queue reasons and recorded contacts works today. Summaries and drafts are new.'),
    agent('group', 'Roommate Group Helper', 'Proposed', 'Takes the friction out of signing as a group.', 'Friends leasing together', 'A group starts to form or one member stalls.',
      ['Explains how group leasing works', 'Tracks who was invited, who accepted and what is left', 'Reminds only after someone asks it to'], 'A shared progress view limited to what each may see.', 'Handles routine steps', 'Matches strangers by inferred personality or background.', 'Groups finish together instead of falling apart over logistics.', 'Sharing saved places with a family supporter exists; group formation is not built.'),
    agent('content', 'Listing and Answer Steward', 'Partly built', 'Keeps what the public reads correct.', 'Marketing and property reviewers', 'A question has no good answer, the same one keeps coming or content goes out of date.',
      ['Spots gaps and contradictions', 'Drafts a correction with its evidence', 'Routes it for a second person to approve'], 'A proposed edit with owner and effective date.', 'Explains and drafts', 'Publishes its own words.', 'Fewer wrong or missing answers, and fewer calls because of them.', 'Listing checks and two-person publishing work today. Gap detection is new.'),
  ],
  connects: cards([
    ['To Campus Living', 'A reported lease carries confirmed details forward, so a new resident is not asked twice.'],
    ['To Campus Family', 'Where a guarantor is needed and the relationship is confirmed, an invitation can follow.'],
    ['To Campus Insights', 'Leads, tours and questions become pace and conversion facts the team can act on.'],
  ]),
  never: ['Approve, decline or rank an applicant', 'Set or negotiate rent, concessions or lease terms', 'Infer protected characteristics or steer by proxy', 'State that a bed is held when it has only been looked at', 'Message someone who has not agreed to be contacted'],
  rollout: cards([
    ['1. Staff first', 'Summaries and drafts for consultants, where a person reads every word.'],
    ['2. Public answers', 'The concierge over approved content only, with fairness review and visible hand-off.'],
    ['3. Guided progress', 'Tour and application guidance with consent and reminders.'],
    ['4. Groups and matching', 'Once inventory freshness and group rules are proven.'],
  ]),
  measures: measures([
    ['Faster response', 'Time to first useful reply', 'Wrong availability or price stated, which should be zero'],
    ['More visits', 'Tours booked and attended', 'Opt-outs and complaints'],
    ['Finished applications', 'Share completed once started', 'Fair-treatment review of answers by topic'],
  ]),
  faq: faqs([
    ['Will a prospect know they are not talking to a person?', 'Yes. It would say so plainly and always offer a person.'],
    ['Could it promise me a room?', 'No. It can show what was published and when it was checked. Only the leasing process holds anything.'],
  ]),
}
