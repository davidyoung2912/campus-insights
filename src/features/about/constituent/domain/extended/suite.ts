import type { ExtensionId } from '../../../../../shared/product/product'
import type { SuiteRole } from '../../../suite/domain/role'

/**
 * How the five proposed apps sit in Campus One. Kept apart from the rest of their About words because the Campus One header, on the choose-your-app page, reads these and
 * should not pull every About page into the first download.
 */
export const EXTENDED_ROLES: Readonly<Record<ExtensionId, SuiteRole>> = {
  capital: {
    line: 'The stewardship: what the portfolio earns and owes, explained to the people who fund it.',
    detail: 'A proposed app for investors, joint-venture partners, lenders and the teams who serve them: approved reports, capital notices, inquiries, covenants and decision briefs.',
    part: 'Campus Capital would connect operating performance to investment stewardship and partner confidence.',
    gives: [{ title: 'Confidence', text: 'A figure a partner sees is the approved one, with its source and date.' }, { title: 'Early warning', text: 'Obligations and thresholds have owners before they are missed.' }, { title: 'Memory', text: 'Communications, acknowledgements and decisions are kept and findable.' }],
    draws: [{ title: 'Performance from Campus Insights', text: 'The same certified measures the team runs the portfolio with.' }, { title: 'Project progress', text: 'Capital works and milestones from Campus Projects.' }, { title: 'Partner commitments', text: 'University and partnership obligations from Campus Connect.' }],
    with: [{ app: 'insights', text: 'Supplies measures, approvals and the audit trail.' }, { app: 'projects', text: 'Shows what the capital is building.' }, { app: 'connect', text: 'Shows the commitments that affect value.' }],
    without: 'Without Campus Capital, partner reporting stays in spreadsheets and email, and no two packs are quite the same.',
    proof: ['A proposal with seven personas', 'No accounts or partner data yet', 'Staff report approval already exists in Campus Insights'],
  },
  projects: {
    line: 'The builder’s thread: from approved idea to a building ready to live in.',
    detail: 'A proposed app for sponsors, project teams, designers, contractors, inspectors and the operations people who inherit the result.',
    part: 'Campus Projects would connect capital authorization to physical delivery and operational readiness.',
    gives: [{ title: 'Certainty', text: 'Schedule and cost measured against one approved baseline.' }, { title: 'Quality', text: 'Defects with owners and independent closure.' }, { title: 'A clean start', text: 'Operations receives assets, warranties and procedures together.' }],
    draws: [{ title: 'Capital plan', text: 'The approved thesis and funding from Campus Capital.' }, { title: 'Field capability', text: 'Contractor and crew records shared with Campus Crew.' }, { title: 'Partner obligations', text: 'University commitments from Campus Connect.' }],
    with: [{ app: 'capital', text: 'Reports what capital is building.' }, { app: 'crew', text: 'Shares field work and evidence patterns.' }, { app: 'leasing', text: 'Receives opening dates and inventory.' }],
    without: 'Without Campus Projects, what was promised, changed and accepted lives in separate folders, and operations finds out the hard way.',
    proof: ['A proposal with ten personas', 'Stage gates already exist for staff in Campus Insights', 'No project-team accounts yet'],
  },
  talent: {
    line: 'The team behind every experience: prepared, qualified and supported.',
    detail: 'A proposed app for candidates, new hires, site staff, managers, HR, trainers, planners and leaders.',
    part: 'Campus Talent would connect workforce capability to the quality and consistency of operations.',
    gives: [{ title: 'Readiness', text: 'People know what to do and managers know who can do it.' }, { title: 'Coverage', text: 'Gaps and peaks are seen early.' }, { title: 'Growth', text: 'Goals, coaching and internal roles in view.' }],
    draws: [{ title: 'Seasonal demand', text: 'Turns and move-in volumes from Campus Insights.' }, { title: 'Field work', text: 'Crew workflows where they overlap.' }, { title: 'Resident outcomes', text: 'Service measures from Campus Living, in aggregate.' }],
    with: [{ app: 'insights', text: 'Receives aggregate measures with privacy thresholds.' }, { app: 'crew', text: 'Shares field procedures and qualifications.' }, { app: 'living', text: 'Shows how service felt, never who served.' }],
    without: 'Without Campus Talent, onboarding is a memory exercise and readiness is assumed.',
    proof: ['A proposal with nine personas', 'No employee data is held', 'Privacy limits written before features'],
  },
  marketplace: {
    line: 'The extras that make a move and a year easier, on terms people can see.',
    detail: 'A proposed app for residents, authorised supporters, merchants, the marketplace team and community partners.',
    part: 'Campus Marketplace would connect resident needs to trusted services, partner economics and possible incremental revenue.',
    gives: [{ title: 'Convenience', text: 'One place to find and follow optional services.' }, { title: 'Accountability', text: 'Providers are admitted, measured and suspended when needed.' }, { title: 'Value', text: 'Income and savings measured after costs.' }],
    draws: [{ title: 'Move-in moments', text: 'Timing from Campus Living.' }, { title: 'Delegation', text: 'What a resident lets a supporter pay for, from Campus Family.' }, { title: 'Field work', text: 'Crew coordination where it is needed.' }],
    with: [{ app: 'living', text: 'Shows order status to the resident.' }, { app: 'family', text: 'Lets a supporter pay only where delegated.' }, { app: 'crew', text: 'Coordinates field fulfilment.' }],
    without: 'Without Campus Marketplace, residents find services on their own, with no record of quality and no value returning to the community.',
    proof: ['A proposal with eight personas', 'No money moves', 'The merchant model is deliberately undecided'],
  },
  safety: {
    line: 'The watchfulness: a community that prepares, speaks up and learns.',
    detail: 'A proposed app for residents, coordinators, security, managers, university liaisons, facilities, risk, preparedness and emergency contacts.',
    part: 'Campus Safety would connect preparedness, reporting, response coordination and prevention.',
    gives: [{ title: 'Readiness', text: 'Current plans and contacts that answer.' }, { title: 'Response', text: 'Owners, timelines and verified words.' }, { title: 'Prevention', text: 'Repeat hazards found and fixed.' }],
    draws: [{ title: 'Orientation', text: 'Reaches residents through Campus Living.' }, { title: 'Field work', text: 'Hazards become crew tasks.' }, { title: 'Partner duties', text: 'Shared responsibilities through Campus Connect.' }],
    with: [{ app: 'living', text: 'Where residents read guidance and report.' }, { app: 'crew', text: 'Fixes physical hazards.' }, { app: 'connect', text: 'Coordinates university responsibilities.' }],
    without: 'Without Campus Safety, concerns arrive by any route, and nobody can say who owned them or whether the hazard came back.',
    proof: ['A proposal with nine personas', 'No reports are accepted', 'Emergency guidance comes first on every entry point'],
  },
}

export const EXTENDED_SUITE: Readonly<Record<ExtensionId, { role: string; headline: string; today: readonly string[]; next: readonly string[] }>> = {
  capital: { role: 'Investors, joint-venture partners, lenders and the finance and investment teams that serve them.', headline: 'Approved reporting and early warning, without becoming the ledger.', today: ['A proposed app: seven personas and placeholder pages you can walk through'], next: ['Partner access, a report library, a reporting calendar and inquiries (Proposed)', 'Covenant watch and decision briefs (Proposed)'] },
  projects: { role: 'Sponsors, development and construction teams, designers, inspectors and the operations team that receives the asset.', headline: 'Schedule, cost, change and handover, joined from approval to acceptance.', today: ['A proposed app: ten personas and placeholder pages you can walk through', 'Campus Insights already shows fictional projects and stage gates to staff'], next: ['Change control, field evidence and handover acceptance (Proposed)'] },
  talent: { role: 'Candidates, employees, managers, HR, trainers and workforce planners.', headline: 'Onboarding, learning and coverage, with people making every decision.', today: ['A proposed app: nine personas and placeholder pages you can walk through'], next: ['Employee workspace, onboarding, learning and readiness (Proposed)'] },
  marketplace: { role: 'Residents, supporters, merchants, marketplace operations and community partners.', headline: 'Optional, approved services with clear terms and accountable fulfilment.', today: ['A proposed app: eight personas and placeholder pages you can walk through'], next: ['A narrow pilot with vetted providers, booking and support (Proposed)'] },
  safety: { role: 'Residents, staff, safety teams, leadership and authorised partners.', headline: 'Prepare, report, respond and learn. Never a replacement for 911.', today: ['A proposed app: nine personas and placeholder pages you can walk through'], next: ['Safety information, preparedness, non-emergency intake and corrective actions (Proposed)'] },
}
