import { later, list, partly, proposed, steps, table, tiles, v, type ExtendedAbout } from './define'

export const TALENT_ABOUT: ExtendedAbout = {
  technical: {
    audienceNote: 'Talent would separate identity, job assignment, manager relationship and location, so each person sees their own records and managers see only their own teams.',
    trust: ['Course completion is never shown as proof of practical ability.', 'An aggregate is hidden when the group is small enough to identify someone.', 'Nothing here ranks a candidate, scores a person or changes pay or status.'],
  },
  overview: {
    summary: 'Onboarding, learning, role readiness, coverage and development, so people are prepared for the work and supported in it.',
    intro: 'Campus Talent is proposed for candidates, new hires, site teams, managers and the people who support them. It is not the HR, payroll, benefits, applicant tracking or learning system of record.',
    points: [
      { title: 'Join', text: 'Honest roles, and a preboarding checklist that means day one starts on time.' },
      { title: 'Learn', text: 'Learning by role, approved knowledge, and ability verified by a person.' },
      { title: 'Grow', text: 'Coverage seen early, development goals that get reviewed and paths to the next role.' },
    ],
    items: [
      v('Employee workspace', 'Role, location, manager, learning and actions in one place.'),
      v('Onboarding checklist and role paths', 'Owners, due dates and manager verification.'),
      v('Knowledge search', 'Approved articles with source and review date.'),
      v('Manager readiness view', 'What is unmet and the evidence for what is met.'),
      later('Payroll and benefits', 'These stay in the systems that own them.'),
      later('Candidate ranking, automated performance scoring and monitoring', 'Not planned, by design.'),
    ],
    limits: ['No ranking of candidates, no inference of protected characteristics, no health inference.', 'No recommendation about pay, promotion or ending employment.', 'No hidden surveillance profile of any employee.', 'Employment analytics need HR, legal and fairness review before they are shown.'],
    faq: [
      { q: 'Is it our HR system?', a: 'No. Restricted changes go to the authoritative HR process; this app is the experience around it.' },
      { q: 'Will software score me?', a: 'No. A manager verifies ability against a written rubric, and you can see the evidence.' },
      { q: 'Is any of it working yet?', a: 'No. It is a preview of personas and pages.' },
    ],
  },
  pages: [
    { path: 'onboarding', label: 'Join and onboard', title: 'Ready on day one', summary: 'Roles, preboarding and a path with owners.', kicker: 'Join and onboard', pose: 'wave', bands: [
      steps('path', 'From offer to independent', 'Proposed steps for every new hire.', [['Offer accepted', 'A checklist appears with owners and dates.'], ['Readiness', 'Equipment, access, manager and training are tracked.'], ['First weeks', 'Learning, shadowing and practice.'], ['Verified', 'A manager confirms the skills a role needs.']]),
      tiles('candidate', 'Candidates and new starters', 'Proposed.', [v('Approved role descriptions', 'What the job is, where it is and what it needs.'), v('Honest status', 'Shown only when the recruiting source says it.'), later('Question answering', 'Approved onboarding answers, with personal matters routed to HR.')], 'warm'),
    ] },
    { path: 'learning', label: 'Learning and readiness', title: 'Finishing a course is not the same as being ready', summary: 'Role learning, approved knowledge and verified competency.', kicker: 'Learning and readiness', pose: 'idea', bands: [
      tiles('learn', 'Learning that fits the job', 'Proposed.', [v('Assigned by role and property', 'With effective dates and versions.'), v('Currency and expiry', 'Certifications do not lapse unnoticed.'), v('Season checklists', 'Leasing season, turns and move-in.'), later('Short lessons and scenarios', 'Microlearning for frontline procedures.')]),
      list('competency', 'Verifying ability', 'A rubric, a person and evidence.', ['A manager records what they observed against a defined rubric.', 'Readiness lists what is still unmet before duties can be assigned.', 'Learners and trainers can flag content that is unclear or out of date.'], 'warm'),
    ] },
    { path: 'workforce', label: 'Coverage and development', title: 'See the gap before the shift', summary: 'Coverage, seasonal pressure, development and mobility.', kicker: 'Coverage and development', pose: 'checklist', bands: [
      tiles('coverage', 'Planning', 'Proposed.', [v('Required against available', 'From authoritative sources, routed to a manager with options.'), v('Seasonal assumptions', 'Leasing, turns and move-in peaks.'), v('Goals and coaching', 'Agreed, reviewed and visible only to those who should see them.'), later('Workload forecasting', 'A forecast of pressure, never a decision about a person.')]),
      list('measure', 'How we would know it works', 'Baselines first.', ['Time to productivity and onboarding done by target date.', 'Training completion and expiry, and uncovered shifts.', 'Internal fill rate and aggregate retention.', 'Manager hours spent on onboarding administration.'], 'warm'),
    ] },
    { path: 'privacy', label: 'People first', title: 'What we would never build', summary: 'The employment safeguards that come before any feature.', kicker: 'People first', pose: 'thinking', bands: [
      table('lines', 'Where a person decides', 'Software may prepare. People decide.', 'Human control', ['Task', 'Software may', 'A person'], [['Onboarding', 'Guide milestones and spot blockers', 'Manager or HR verifies readiness'], ['Questions', 'Answer from approved policy', 'HR handles sensitive matters'], ['Staffing', 'Highlight pressure', 'Manager decides staffing'], ['Development', 'Help draft a plan', 'Employee and manager agree it']]),
      list('guard', 'Safeguards we would add', 'Our suggestions on top of the requirements.', ['Every screen about a person says who can see it, and the person can see the list.', 'Minimum group size on every aggregate, checked in the database, not only in the screen.', 'A named owner and a review date for every measure about people.', 'An easy way to dispute a record.'], 'warm'),
    ] },
  ],
  next: {
    summary: 'A proposal for a workforce experience that sits beside the systems of record and keeps people in charge.',
    principle: 'Start with what helps the employee today: a checklist, a path and knowledge. Aggregate insight comes only once privacy thresholds are agreed.',
    horizons: [
      { id: 'now', title: 'First: the employee workspace', lead: 'Help the person before reporting on them.', items: [
        proposed('Onboarding checklist and paths', 'Owners, dates, completion links and manager verification.'),
        proposed('Knowledge search', 'Approved articles with a source and a review date.'),
        proposed('Manager readiness view', 'Unmet requirements and evidence for the team.'),
      ] },
      { id: 'next', title: 'Next: coverage', lead: 'Plan the peaks.', items: [
        partly('Workforce review', 'Staffing seen beside turns and move-in.', 'Campus Insights has a fictional workforce review for staff.', 'Coverage from scheduling sources, routing to managers and employee accounts.'),
        proposed('Integrations', 'HR, recruiting, time and learning systems, each with a named owner and freshness.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'With review by HR, legal and fairness.', items: [
        proposed('Aggregate learning effectiveness', 'Whether readiness changes service, at safe group sizes.'),
        proposed('Development conversation helper', 'Organizes goals and context the employee chose to share.'),
        proposed('Peer mentoring', 'Match willing mentors to new starters.'),
      ] },
    ],
    boundaries: ['No candidate ranking or automated employment decisions.', 'No surveillance or health inference.', 'Never changes pay, status or disciplinary records.'],
  },
}
