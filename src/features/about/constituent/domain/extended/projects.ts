import { later, list, partly, proposed, steps, table, tiles, v, type ExtendedAbout } from './define'

export const PROJECTS_ABOUT: ExtendedAbout = {
  technical: {
    audienceNote: 'Project accounts would be scoped to named projects and packages for each organization, so a contractor sees only the work assigned to its company.',
    trust: ['Schedule and cost figures show their source and how fresh they are.', 'The party that corrects a defect cannot be the one who verifies it.', 'A change moves the baseline only after an approval, and the old baseline is kept.'],
  },
  overview: {
    summary: 'Development, construction and capital projects from authorization to handover, keeping what was approved, built, changed, inspected and accepted joined up.',
    intro: 'Campus Projects is proposed for everyone who turns a capital decision into a building that operations can run. Its difference is continuity, from the first approval to the last open defect.',
    points: [
      { title: 'Plan', text: 'A register, stage gates with evidence, and a decision log that stops the same argument twice.' },
      { title: 'Build', text: 'Schedule, cost and change against an approved baseline, with progress proven by evidence.' },
      { title: 'Hand over', text: 'Inspections, commissioning and a package that operations accepts item by item.' },
    ],
    items: [
      v('Project register and stage gates', 'Scope, budget, baseline, evidence and approvers.'),
      v('Milestones and change requests', 'Baseline against forecast, with approval thresholds.'),
      v('Document links', 'Current drawings, RFIs and submittals with reviewers and due dates.'),
      v('Deficiencies and handover checklist', 'Severity, owner, verification and acceptance.'),
      later('Full model authoring and construction accounting', 'These stay in the tools built for them.'),
      later('Full critical-path replacement', 'The schedule of record stays where it is.'),
    ],
    limits: ['No assistant approves a change order, pay application, contract, baseline or substantial completion.', 'A contractor never sees another contractor’s records.', 'Field photo location and tracking need an explicit policy and legal review first.', 'It does not replace scheduling, modelling or accounting tools.'],
    faq: [
      { q: 'Does it replace our scheduling tool?', a: 'No. It would read approved milestones and add governance, evidence and handover around them.' },
      { q: 'Who can close a deficiency?', a: 'Someone other than the party who corrected it, where independent verification is required.' },
      { q: 'Is any of it working yet?', a: 'This app is a preview. Campus Insights already has a staff view of projects and stage gates over fictional data.' },
    ],
  },
  pages: [
    { path: 'governance', label: 'Governance and design', title: 'Decisions that stay decided', summary: 'A register, stage gates, a decision log and current documents.', kicker: 'Governance and design', pose: 'checklist', bands: [
      steps('gates', 'Stage gates', 'A project advances only with its evidence and approvals.', [['Feasibility', 'The case and the evidence for it.'], ['Design approval', 'Approved scope packages linked to deliverables and acceptance criteria.'], ['Construction start', 'Contracts, baseline and permits in place.'], ['Completion', 'Commissioning, handover and open items agreed.']]),
      tiles('design', 'Design coordination', 'Proposed.', [v('Versioned documents', 'Status, author, reviewer, effective date and what it supersedes.'), v('RFIs and submittals', 'Routed with due dates and escalation; approve, reject, revise or conditional.'), v('Linked impact', 'A design issue shows its drawing revisions, changes and affected work.'), later('Field drawings offline', 'Current drawings on a phone with no signal.')], 'warm'),
    ] },
    { path: 'controls', label: 'Schedule, cost and change', title: 'One baseline, honestly compared', summary: 'Milestones, progress, commitments and changes, with nothing mixed up.', kicker: 'Schedule, cost and change', pose: 'idea', bands: [
      table('money', 'Numbers that must stay apart', 'Mixing these is how projects surprise people.', 'Cost words', ['Term', 'Means'], [['Approved budget', 'What was authorized.'], ['Committed', 'Signed contracts and orders.'], ['Actual', 'Cost incurred.'], ['Pending change', 'Requested, not approved.'], ['Contingency', 'Held for the unknown.'], ['Forecast final cost', 'The honest expectation at completion.']]),
      tiles('change', 'Schedule and change', 'Proposed.', [v('Baseline and forecast', 'Variance is measured the same way every time.'), v('Blocked and at-risk rules', 'Plain rules, not guesses, flag milestones early.'), v('Change requests', 'Cause, impact, alternatives, evidence and thresholds with separation of duties.'), later('Delay correlation', 'Mycroft could join a late RFI, a long-lead item and an approval bottleneck into one warning.')], 'warm'),
    ] },
    { path: 'handover', label: 'Quality and handover', title: 'Finished means operations can run it', summary: 'Inspections, deficiencies, commissioning and acceptance.', kicker: 'Quality and handover', pose: 'thumbs-up', bands: [
      tiles('quality', 'Quality that closes', 'Proposed.', [v('Inspections', 'Assigned, photographed and turned into corrective actions.'), v('Independent verification', 'The correcting party cannot self-verify.'), v('Commissioning records', 'System, equipment, test, result, issue and acceptance.'), v('Handover package', 'Assets, warranties, manuals, as-builts, permits, training and open items.')]),
      steps('accept', 'Acceptance, item by item', 'The receiving team says yes, yes with conditions, or no, and why.', [['Assemble', 'The package is checked for missing records.'], ['Review', 'Operations accepts, accepts conditionally or rejects.'], ['Follow up', 'Open defects are tracked into the warranty period.'], ['Learn', 'Early performance is compared with what was assumed.']], 'warm'),
    ] },
    { path: 'lifecycle', label: 'From project to property', title: 'The hand-off the suite makes possible', summary: 'What operations, leasing and residents receive when a project finishes.', kicker: 'From project to property', pose: 'wave', bands: [
      steps('flow', 'One story across apps', 'Proposed cross-app workflow.', [['Projects', 'Scope, milestones, assets and handover are agreed.'], ['Commissioning', 'Readiness is verified and accepted by operations.'], ['Insights', 'Approved operating assumptions and measures arrive.'], ['Leasing', 'Verified inventory and opening dates appear.'], ['Living', 'Resident services switch on when acceptance criteria are met.']]),
      list('measure', 'How we would know it works', 'Baselines first, then improvement.', ['Milestones on baseline and forecast final cost variance.', 'Change value and cycle time by cause; RFI and submittal turnaround.', 'Critical deficiencies at handover and first-pass completeness.', 'Days from substantial completion to operational readiness, and early-life defects.'], 'warm'),
    ] },
  ],
  next: {
    summary: 'A proposal for project delivery through handover, starting from the development screens Campus Insights already has.',
    principle: 'Governance and handover first, because that is where continuity is lost and where no other tool in the story holds it.',
    horizons: [
      { id: 'now', title: 'First: register, gates and handover', lead: 'The backbone.', items: [
        partly('Register and stage gates', 'Projects with gates that need evidence and a second person.', 'Campus Insights shows capital projects and four stage gates to staff, with fictional data.', 'Project-team accounts, a decision log and roles per organization.'),
        proposed('Change requests', 'Impact, alternatives, thresholds and versioned baselines.'),
        proposed('Handover checklist', 'Acceptance by the receiving team, item by item.'),
      ] },
      { id: 'next', title: 'Next: the field', lead: 'Where evidence is made.', items: [
        proposed('Progress and deficiencies on a phone', 'Photos, location by room and independent verification.'),
        proposed('RFIs and submittals', 'Routing, due dates and linked impact.'),
        proposed('Pay application checks', 'Compare with commitments and progress, and route the differences.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Learning from each project.', items: [
        proposed('Recovery scenarios', 'Compare options and resource constraints.'),
        proposed('Portfolio lessons', 'Recurring design and contractor patterns fed back into the next scope.'),
        proposed('Assumption review', 'Early operating results beside the underwriting.'),
      ] },
    ],
    boundaries: ['No automatic approval of anything that commits money or accepts work.', 'It will not replace the accounting, scheduling or modelling tools of record.', 'No location tracking of people without an agreed policy.'],
  },
}
