import { later, list, partly, proposed, steps, table, tiles, v, type ExtendedAbout } from './define'

export const CAPITAL_ABOUT: ExtendedAbout = {
  technical: {
    audienceNote: 'Capital accounts would be their own access domain, with each partner linked to named entities and investments and each partner relationship searched separately, so one partner can never reach another.',
    trust: ['Every measure will carry its definition, period, source and as-of time.', 'A published pack keeps its exact snapshot and cannot be quietly rewritten.', 'A missing feed is never reported as a covenant breach.'],
  },
  overview: {
    summary: 'A controlled, explainable view of investment performance, reporting, capital activity and covenants for investors, partners, lenders and the teams who serve them.',
    intro: 'Campus Capital is proposed for the people whose money is in the buildings, and for the teams who answer to them. It coordinates approved information from the systems that own it. It is not the ledger, the treasury or the fund administrator.',
    points: [
      { title: 'Report', text: 'Packs built from approved, versioned snapshots, published once and reproducible afterwards.' },
      { title: 'Review', text: 'Covenants, risks and variances surfaced early, each with its evidence and an owner.' },
      { title: 'Decide', text: 'Decision briefs with assumptions and alternatives in view. A person decides, and the reasons are kept.' },
    ],
    items: [
      v('Partner access', 'Invitations, grants by entity and document class, expiry and revocation.'),
      v('Approved report library', 'Published packs with their snapshot, definitions and approvals.'),
      v('Reporting calendar and inquiries', 'Due dates, owners and a tracked reply for every question.'),
      v('Covenants and decision briefs', 'Obligations with thresholds, and briefs that keep hypothetical values apart.'),
      later('Capital transaction execution', 'Calls and distributions are displayed, never executed.'),
      later('Fund accounting and investor tax reporting', 'These stay with the systems and firms that own them.'),
    ],
    limits: ['It is not the accounting ledger, treasury platform or fund administrator.', 'No assistant makes or recommends the final investment decision.', 'No sensitive investor information in chat channels or notification previews.', 'A receipt or acknowledgement is not legal acceptance unless the agreement says so.'],
    faq: [
      { q: 'Does it replace our accounting system?', a: 'No. It would read approved figures from it and show their source and reconciliation state.' },
      { q: 'Can one investor see another?', a: 'No. Access is per entity and document class, checked on the server for every request.' },
      { q: 'Is any of it working yet?', a: 'No. The personas and pages are a preview so the shape can be discussed before anything is built.' },
    ],
  },
  pages: [
    { path: 'access', label: 'Partners and access', title: 'Access follows the relationship, not the login', summary: 'Legal entities, funds, investments and partners are modelled apart from user accounts.', kicker: 'Partners and access', pose: 'wave', bands: [
      table('who', 'Seven people, seven views', 'Each sees what the job needs and no more.', 'What each persona reaches', ['Persona', 'Reaches', 'Does not reach'], [
        ['Investor / limited partner', 'Published reporting and notices for their investments', 'Other partners, drafts, decision briefs'],
        ['Joint-venture partner', 'Entity reporting, approvals asked of them, coordination', 'Other ventures, internal scenarios'],
        ['Lender', 'Defined financial and covenant reporting', 'Equity partner activity'],
        ['Capital relations', 'Calendar, communications, inquiries, access grants', 'Investment decisions, accounting entries'],
        ['Investment manager', 'Performance, covenants, briefs, scenarios', 'Access administration'],
        ['Capital accounting', 'Inputs, reconciliations, capital activity, evidence', 'Decision briefs'],
        ['Investment committee', 'Portfolio performance and decision material', 'Partner servicing'],
      ]),
      steps('invite', 'From invitation to revocation', 'Proposed steps for every external representative.', [['Verify', 'The partner organization and the person are verified.'], ['Grant', 'Access is given by entity, investment, document class, period and action.'], ['Review', 'Grants expire and are recertified on a schedule.'], ['Revoke', 'Removal takes effect promptly and stays in the audit history.']], 'warm'),
    ] },
    { path: 'reporting', label: 'Reporting', title: 'One approved version of the truth', summary: 'Measures with definitions, and packs that can be reproduced exactly.', kicker: 'Reporting', pose: 'checklist', bands: [
      tiles('measures', 'Performance you can inspect', 'Proposed for the first release.', [v('Definitions and dates', 'Each measure says what it means, its period, source and as-of time.'), v('Unlike values kept apart', 'Actuals, budget, forecast, underwriting and scenario are never added or mixed.'), v('Source and reconciliation status', 'Material values show whether they have been reconciled.')]),
      steps('states', 'The life of a pack', 'A draft can never be mistaken for a report.', [['Draft', 'Assembled from a versioned snapshot.'], ['Validation', 'Finance checks inputs and reconciliation.'], ['Approved', 'Someone other than the author approves.'], ['Published', 'The snapshot, definitions, attachments and time are frozen.'], ['Superseded or withdrawn', 'Kept and labelled, never deleted.']], 'warm'),
      tiles('extras', 'Later ideas', 'Valuable, but not first.', [later('Templates by partner type', 'Less manual formatting without weakening disclosure rules.'), later('Watermarked downloads', 'Partner use with each disclosure logged.')]),
    ] },
    { path: 'activity', label: 'Capital activity', title: 'Notices that arrive, and questions that get answered', summary: 'Calls, contributions, distributions, notices and inquiries in one secure place.', kicker: 'Capital activity', pose: 'thumbs-up', bands: [
      tiles('events', 'Capital events', 'Shown from the system that records them.', [v('Calls, contributions and distributions', 'Status, dates, amount, entity and source reference where permitted.'), v('Secure notices', 'Delivery and acknowledgement instead of sensitive email attachments.'), v('Inquiries with a clock', 'Routed to an authorized owner with a response time.')]),
      list('history', 'A history that stays', 'Our suggestion: make the record the product.', ['Every notice, reply and acknowledgement searchable by those permitted.', 'Who saw what and when, kept for audit and legal hold.', 'A partner’s questions linked to the report line they are about, so the next person does not ask again.'], 'warm'),
    ] },
    { path: 'oversight', label: 'Covenants and decisions', title: 'See risk early, decide with the evidence', summary: 'Obligations, exceptions, decision briefs and scenarios, with people in charge of every conclusion.', kicker: 'Covenants and decisions', pose: 'thinking', bands: [
      table('status', 'Four answers, never two', 'A covenant is not simply green or red.', 'Covenant states', ['State', 'Means'], [['Confirmed breach', 'Complete, verified data crosses the threshold.'], ['Approaching', 'Inside a warning margin, with time to act.'], ['Missing data', 'A feed has not arrived. No breach is declared.'], ['Unverified', 'A condition is reported but not yet checked.']]),
      tiles('briefs', 'Decision support', 'Proposed.', [v('Decision briefs', 'Recommendation, assumptions, alternatives, risks, evidence and approvals together.'), v('Versioned scenarios', 'Hypothetical values stay hypothetical.'), v('Thesis check', 'Current performance beside what was approved, so drift is visible.'), later('Assistant drafting', 'It could summarize variance drivers and assemble evidence for an analyst. It never decides.')], 'warm'),
      list('measure', 'How we would know it works', 'Outcomes, not logins. Baselines come first.', ['Hours to produce a reporting cycle, and on-time publication.', 'Adjustments needed after publication.', 'Age of unresolved exceptions and time to answer an inquiry.', 'Obligations identified before their due date, and close-to-publication time.']),
    ] },
  ],
  next: {
    summary: 'A proposal for partner reporting and capital stewardship, and the parts of it that Campus Insights already has a start on.',
    principle: 'Read first, then controlled workflow, then write-back that a person approves. Partner access and approved reporting come before anything clever.',
    horizons: [
      { id: 'now', title: 'First: access and approved reports', lead: 'The narrowest useful thing a partner could be given.', items: [
        partly('Report approval by a second person', 'Nothing reaches a partner until someone other than its author approves.', 'Campus Insights already holds partner and investor reports until a second person approves them.', 'Frozen snapshots for capital partners, a partner-facing library and invitations.'),
        partly('Ownership positions and distributions', 'Commitments, calls and distributions by vehicle.', 'Campus Insights has an investor dashboard over fictional ownership data for staff.', 'A partner-facing view, capital notices and acknowledgements.'),
        proposed('Partner invitations and grants', 'Verified organizations and people, scoped by entity and document class.'),
        proposed('Inquiry workflow', 'Owners, due dates and replies linked to reports.'),
      ] },
      { id: 'next', title: 'Next: oversight', lead: 'Finding trouble while it is small.', items: [
        proposed('Covenant watch', 'Thresholds, owners and four states, watched by Mycroft.'),
        proposed('Decision briefs', 'One place for the recommendation, the alternatives and the decision.'),
        proposed('Reporting calendar', 'Due dates per partner with reminders and on-time measures.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Only after the basics have earned trust.', items: [
        proposed('Stress tests and sensitivities', 'Scenarios over approved assumptions.'),
        proposed('Investor question assistant', 'Answers only from published material the person is entitled to, and hands everything else to a person.'),
        proposed('Close the loop with projects', 'Show approved thesis, capital works and actual performance side by side.'),
      ] },
    ],
    boundaries: ['It will not execute capital transactions or keep the books.', 'It will not decide an investment.', 'It will not share one partner’s information with another.'],
  },
}
