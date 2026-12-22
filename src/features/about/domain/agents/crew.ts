import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const CREW_PLAN: AppPlan = {
  headline: 'Less typing, clearer jobs and better proof',
  lead: 'Crews work on ladders, in stairwells and against a turn calendar. The proposal gives them a clear job, lets them report by voice and photo, and catches what is missing before they leave.',
  why: [
    'Turn is the most compressed week of the year. A vague job description costs a visit, a missing photo costs a dispute, and an expired certificate found on the day costs the whole slot. These are language and coordination problems, which is where intelligence helps, while scheduling and eligibility stay with rules that give the same answer every time.',
    'Physical safety and access are not delegated. A picture is a clue, not a certificate. The person who did the work is never the one who accepts it.',
  ],
  tailored: cards([
    ['Made for gloves and poor signal', 'Short screens, voice first, and drafts a worker confirms before anything is sent.'],
    ['Sees only the job', 'A vendor sees its own work. No resident details beyond what the task needs.'],
    ['Rules for eligibility', 'Whether a worker may take a job is decided by dates and requirements, not by a model’s opinion.'],
    ['Optimizers do arithmetic', 'Sequencing is computed by a scheduling engine; the model explains the clashes.'],
    ['Evidence, not verdicts', 'It can say a required photo is missing. It cannot say the work is safe or accepted.'],
  ]),
  moments: moments([
    ['A new job', '“Fix bathroom” and a phone call to find out what that means.', 'Scope, checklist, skills, materials, deadline and the proof required, with open questions already sent to the dispatcher.'],
    ['Finishing a visit', 'Typing notes with one thumb in the car park.', 'Speak a few sentences; review the structured update; send.'],
    ['Mid-turn delay', 'Three crews idle because one task slipped.', 'A proposed re-sequence with the critical path, for the supervisor to approve.'],
  ]),
  agents: [
    agent('package', 'Job Package Builder', 'Proposed', 'Turns a work request into a job anyone can follow.', 'Dispatchers and technicians', 'A dispatch request, a turn batch or a new assignment.',
      ['Rewrites the description into scope and checklist', 'Lists ambiguities and asks them early', 'States the evidence needed'], 'A draft job package.', 'Prepares for approval', 'Dispatches without a person’s approval.', 'Right first time, fewer return trips.', 'Fixed checklists and fixed-topic questions work today.'),
    agent('match', 'Crew Match Advisor', 'Partly built', 'Suggests who can do the job, and why.', 'Dispatchers', 'A job is ready to assign.',
      ['Shortlists only eligible, credentialed crews', 'Explains trade-offs in capacity, location and terms', 'Flags anything expiring soon'], 'A ranked shortlist with reasons.', 'Prepares for approval', 'Assigns a job itself.', 'Faster dispatch and no ineligible assignments.', 'A rule already decides who may work a job. Ranked recommendations are new.'),
    agent('field', 'Field Voice and Photo Assistant', 'Proposed', 'Writes the update while the technician talks.', 'Field technicians', 'A voice note, a photo or a question about the job.',
      ['Turns speech into status, labour and materials', 'Asks for what is missing', 'Shows the draft before sending'], 'A structured update to confirm.', 'Prepares for approval', 'Treats a description of a photo as proof of completion.', 'Fuller records with less effort.', 'Checklists, material and labour lines and sample evidence codes exist today.'),
    agent('sequence', 'Turn Sequence Planner', 'Proposed', 'Keeps a floor of units moving in the right order.', 'Crew leads and supervisors', 'A delay, a new acceptance or a clash.',
      ['Models dependencies and access windows', 'Asks the scheduling engine for alternatives', 'Explains the critical path'], 'A versioned plan and its risks.', 'Prepares for approval', 'Changes the schedule without the supervisor.', 'Shorter turns and fewer idle hours.', 'A turn board and one-floor crew day exist today.'),
    agent('evidence', 'Completion Check Assistant', 'Partly built', 'Catches the missing photo before the crew drives away.', 'Technicians and quality reviewers', 'A job is submitted.',
      ['Compares what was sent with what the job requires', 'Flags gaps and possible mismatches', 'Queues the job for an independent reviewer'], 'A completeness report.', 'Prepares for approval', 'Accepts or rejects work, or certifies safety.', 'Fewer incomplete close-outs and disputes.', 'Rules already list what is missing before hand-over, and the property team accepts or returns work.'),
    agent('credentials', 'Credential Watch', 'Partly built', 'Makes sure nobody is surprised by an expired document.', 'Vendor administrators, dispatch and compliance', 'An upload, an approaching expiry or an assignment request.',
      ['Reads dates and types from documents', 'Reminds well ahead', 'Explains why someone is on hold'], 'A renewal task and a clear status.', 'Handles routine steps', 'Overrides a hold or verifies a document itself.', 'Compliance without last-minute cancellations.', 'Standing is worked out from dates today. Reading documents and reminders are new.'),
    agent('exceptions', 'Site Exception Coordinator', 'Proposed', 'Handles the no-access, the surprise and the delay.', 'Dispatchers, property managers and safety owners', 'A worker reports an exception or misses an arrival time.',
      ['Summarizes what happened', 'Chooses the approved escalation path', 'Drafts a notice for anyone affected'], 'An exception case with its escalation.', 'Prepares for approval', 'Grants access or resolves a hazard.', 'Problems reach the right person in minutes.', 'Exceptions with fixed reasons can be recorded today.'),
    agent('invoice', 'Invoice-to-Work Matcher', 'Proposed', 'Checks the bill against the work actually accepted.', 'Accounts payable and approvers', 'An invoice or a job close-out.',
      ['Reads line descriptions', 'Lets code compare quantities and rates', 'Lays out differences line by line'], 'A reconciliation packet.', 'Prepares for approval', 'Approves or pays anything.', 'Less review time and less overbilling.', 'Invoices are not built in this demonstration.'),
  ],
  connects: cards([
    ['From Living and Insights', 'Requests and turn batches arrive as authorized work.'],
    ['To the resident', 'Verified completion flows back as a plain update.'],
    ['To Insights', 'Delays, rework and readiness feed the move-in picture.'],
  ]),
  never: ['Issue a door credential or grant access', 'Declare a hazard safe or waive a safety step', 'Let a worker accept their own work', 'Rank or score named workers', 'Show a vendor another company’s jobs'],
  rollout: cards([
    ['1. Clear jobs', 'Job packages and clarifying questions.'],
    ['2. Easy reporting', 'Voice and photo drafts, tested on real phones and weak signal.'],
    ['3. Quality and compliance', 'Evidence completeness and credential watch.'],
    ['4. Turn orchestration', 'Sequencing once job data is dependable.'],
  ]),
  measures: measures([
    ['First-time completion', 'Jobs accepted without rework', 'False acceptance of incomplete work'],
    ['Faster dispatch', 'Time from ready to assigned', 'Ineligible assignments, which should be zero'],
    ['Turn on time', 'Units ready by deadline', 'Safety incidents and access failures'],
  ]),
  faq: faqs([
    ['Is it tracking workers?', 'No. It works on jobs and evidence, not on where people are or how they rank.'],
    ['What if the voice note is wrong?', 'The worker sees the draft and fixes it before sending.'],
  ]),
}
