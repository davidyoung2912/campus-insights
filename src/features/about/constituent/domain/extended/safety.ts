import { later, list, partly, proposed, steps, table, tiles, v, type ExtendedAbout } from './define'

export const SAFETY_ABOUT: ExtendedAbout = {
  technical: {
    audienceNote: 'Safety would restrict each case by sensitivity and role, keep reporter identity apart, and give a facilities responder the task without the case.',
    trust: ['Immediate danger always points to 911 or the local emergency service first.', 'A message separates verified facts from instructions and unknowns, and says when the next update comes.', 'Delivered is never presented as acknowledged or acted on.'],
  },
  overview: {
    summary: 'Easier reporting, current plans, coordinated follow-up and learning from incidents. It is never emergency dispatch.',
    intro: 'If anyone is in immediate danger, call 911 or your local emergency service. Campus Safety is proposed as a readiness and coordination tool, not dispatch, police, fire, EMS, alarms or access control.',
    points: [
      { title: 'Prepare', text: 'Plans with owners and review dates, verified rosters and drills that produce actions.' },
      { title: 'Report', text: 'A few guided steps, a reference number and an honest account of what happens next.' },
      { title: 'Respond', text: 'Clear ownership, approved messages and hazards fixed and verified.' },
    ],
    items: [
      v('Safety information', 'Approved property guidance and emergency contacts.'),
      v('Non-emergency intake', 'Guided reporting with anonymous or confidential options where policy allows.'),
      v('Case routing and corrective actions', 'Owner, status, evidence and independent verification.'),
      v('Preparedness', 'Versioned plans, rosters and drills.'),
      later('Urgent notification and response coordination', 'Only after 24/7 ownership, fallback channels, runbooks and drills are proven.'),
      later('Emergency dispatch replacement, facial recognition, person scoring', 'Never planned.'),
    ],
    limits: ['It is not 911, dispatch, law enforcement, fire, EMS or an alarm system.', 'No assistant judges credibility or blame, or predicts whether a named person is dangerous.', 'No facial recognition and no general resident surveillance.', 'No report is suppressed, and no emergency message is sent without approval.'],
    faq: [
      { q: 'What do I do in an emergency?', a: 'Call 911 or your local emergency service first.' },
      { q: 'Can I report anonymously?', a: 'Where policy permits, yes, and the app would explain the limits rather than promise absolute confidentiality.' },
      { q: 'Is any of it working yet?', a: 'No. It is a preview of personas and pages, and it takes no reports.' },
    ],
  },
  pages: [
    { path: 'prepare', label: 'Prepare', title: 'Ready before it happens', summary: 'Guidance, plans, rosters and drills.', kicker: 'Prepare', pose: 'checklist', bands: [
      tiles('ready', 'Readiness', 'The proposed first wave.', [v('Current guidance', 'Each page has an owner and a review date.'), v('Versioned plans', 'A named approver for every plan.'), v('Response rosters', 'Primary and fallback contacts with verification dates.'), v('Drills', 'Participants, findings and corrective actions.')]),
      list('extra', 'Our additions', 'Cheap ideas with real effect.', ['Guidance that opens offline and on a weak signal.', 'A short orientation inside Campus Living at move-in.', 'A readiness score only as a checklist of facts, never a rating of people.'], 'warm'),
    ] },
    { path: 'report', label: 'Report', title: 'Speaking up should be easy', summary: 'Guided intake with a reference and a safe contact preference.', kicker: 'Report', pose: 'wave', bands: [
      table('types', 'Five kinds, different paths', 'Routing follows approved rules, confirmed by a person.', 'Report kinds', ['Kind', 'What happens'], [['Emergency', 'You are told to call 911 first. The app is not dispatch.'], ['Urgent', 'Escalation with fallback contacts.'], ['Routine concern', 'Queued with an owner.'], ['Maintenance hazard', 'A task for facilities or a crew.'], ['Feedback', 'Recorded and reviewed.']]),
      list('care', 'Care for reporters', 'What a good intake does.', ['Says what is and is not confidential.', 'Asks how it is safe to contact you.', 'Gives a reference and what to expect.', 'Never leaves details in a lock-screen preview.'], 'warm'),
    ] },
    { path: 'respond', label: 'Respond', title: 'Clear ownership, verified words', summary: 'Triage, messages, cases and evidence.', kicker: 'Respond', pose: 'thinking', bands: [
      steps('flow', 'From report to closure', 'Every step is on the timeline.', [['Triage', 'Category, severity, property and owner.'], ['Coordinate', 'Assign, escalate or hold, with a reason.'], ['Communicate', 'Approved messages with facts, instructions, unknowns and next update.'], ['Remedy', 'Least-privilege tasks, independently verified.'], ['Close', 'A reason, a disposition and any required review.']]),
      tiles('cases', 'Records that hold up', 'Proposed.', [v('Restricted notes', 'Observation kept apart from opinion.'), v('Evidence history', 'Who added it, when and who opened it.'), v('Redacted partner summaries', 'Coordination without over-disclosure.'), v('Retention and legal hold', 'Applied by policy.')], 'warm'),
    ] },
    { path: 'prevent', label: 'Prevent and learn', title: 'The point is fewer repeats', summary: 'Trends, after-action reviews and readiness measures.', kicker: 'Prevent and learn', pose: 'idea', bands: [
      tiles('learn', 'Learning', 'Proposed.', [v('Recurring hazards', 'Seen as privacy-controlled aggregates with coverage and confidence stated.'), v('After-action reviews', 'Lessons with owners and dates.'), v('Readiness measures', 'Small groups suppressed.'), later('Scenario training', 'Simulated drills.')]),
      list('measure', 'How we would know it works', 'Speed and follow-through, without more exposure.', ['Report to acknowledgement and acknowledgement to triage.', 'Plan review currency and drill completion.', 'Corrective action closure and repeat hazard rate.', 'Reporter confidence, without any rise in privacy exposure.'], 'warm'),
    ] },
  ],
  next: {
    summary: 'A governance-first proposal: information and preparedness first, urgent response only once it can be relied on.',
    principle: 'Do not launch urgent response until a 24/7 owner, fallback channels, runbooks and tested escalation exist.',
    horizons: [
      { id: 'now', title: 'First: information and preparedness', lead: 'Low risk, high value.', items: [
        proposed('Property guidance and contacts', 'With owners and review dates.'),
        proposed('Plans, rosters and drills', 'Versioned, approved and verified.'),
      ] },
      { id: 'next', title: 'Next: non-emergency intake', lead: 'Concerns that are not urgent.', items: [
        proposed('Guided reporting and case queue', 'Categories, owners, references and closure rules.'),
        partly('Hazards to work orders', 'A physical hazard becomes a fixed job.', 'Campus Living takes repair requests and Campus Crew has a work queue, kept apart.', 'A link from a safety case to a least-privilege task and independent verification.'),
        partly('Relayed notices', 'Official words with their source and time.', 'Campus Connect relays emergency notices in the source’s own words to its audiences.', 'Safety-owned messages with a designated approver and delivery status.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Only after live exercises.', items: [
        proposed('Urgent notification', 'Approved, targeted, multi-channel and tested.'),
        proposed('Recurring hazard detection', 'Mycroft over aggregates, never over people.'),
        proposed('University coordination', 'Defined shared duties with redacted summaries.'),
      ] },
    ],
    boundaries: ['Never a replacement for 911 or emergency services.', 'Never scores or predicts people, and never uses facial recognition.', 'Never sends an emergency message without its approver.'],
  },
}
