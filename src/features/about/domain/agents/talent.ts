import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const TALENT_PLAN: AppPlan = {
  headline: 'Help people learn the job, never judge them',
  lead: 'Campus Talent is proposed. Its intelligence would help new and seasonal staff get ready, and is deliberately barred from scoring or ranking anyone.',
  why: [
    'Site teams swell at leasing season and turn. New people need answers quickly and managers need to know what is still unmet before assigning a duty.',
    'This is also where software can do real harm. So the design starts with what is forbidden: no ranking, no health or protected-trait inference, no hidden monitoring and no recommendation about pay or employment.',
  ],
  tailored: cards([
    ['Supports, never scores', 'Help flows to the learner; judgements stay with trained people.'],
    ['Sensitive goes to people', 'Personal, pay or grievance questions route straight to HR.'],
    ['You can see who sees', 'Each person can see who has access to their records.'],
    ['Group sizes protected', 'No aggregate small enough to identify someone.'],
  ]),
  moments: moments([['First week', 'Asks a busy colleague the same question three times.', 'Gets the approved answer with its source and date, and a clear next practice task.'], ['Before peak', 'Discovers an expired certificate on the busiest day.', 'Sees the gap weeks ahead with options to fill it.']]),
  agents: [
    agent('onboard', 'Onboarding Companion', 'Proposed', 'Keeps a new starter’s first weeks on track.', 'New hires and managers', 'An offer is accepted or a step is due.', ['Shows what is next and who owns it', 'Flags blockers such as missing equipment', 'Answers from approved onboarding content'], 'A live checklist.', 'Handles routine steps', 'Judges how someone is doing.', 'Ready on day one.'),
    agent('knowledge', 'Role Knowledge Guide', 'Proposed', 'Answers “how do I do this?” for frontline procedures.', 'Site teams', 'A question.', ['Retrieves the current approved article', 'Cites source and review date', 'Offers a short practice scenario'], 'A cited answer.', 'Explains and drafts', 'Invents procedure or handles personal matters.', 'Faster learning, consistent service.'),
    agent('readiness', 'Certification and Readiness Reminder', 'Proposed', 'Stops qualifications lapsing unnoticed.', 'Staff and managers', 'An expiry approaches.', ['Uses dates and requirements by rule', 'Lists unmet items before duties', 'Suggests available sessions'], 'A reminder and list.', 'Handles routine steps', 'Treats a finished course as proven ability.', 'Safer, compliant shifts.'),
    agent('coverage', 'Coverage Planning Helper', 'Proposed', 'Shows seasonal pressure ahead of time.', 'Site managers', 'A peak approaches or a gap appears.', ['Compares required with available from source systems', 'Offers options for a manager to weigh', 'Says which source each figure came from'], 'A coverage view.', 'Explains and drafts', 'Makes a staffing or employment decision.', 'Fewer uncovered shifts.'),
  ],
  connects: cards([['With Crew', 'Credential rules stay consistent for field work.'], ['To Insights', 'Only protected aggregates.']]),
  never: ['Rank, score or screen candidates or staff', 'Infer protected characteristics or health', 'Recommend pay, promotion or ending employment', 'Watch people covertly'],
  rollout: cards([['1. Knowledge', 'Cited answers, with HR and legal review of content.'], ['2. Onboarding', 'Checklists and reminders.'], ['3. Planning', 'Coverage views, after fairness review.']]),
  measures: measures([['Ready sooner', 'Time to productivity', 'Complaints about fairness or privacy'], ['Fewer lapses', 'Expired certifications', 'Any individual scoring, which must be zero']]),
  faq: faqs([['Will it affect my review?', 'No. It is designed so it cannot.'], ['Is any of this built?', 'No. It is a proposal.']]),
}
