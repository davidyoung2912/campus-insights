/**
 * The sixteen demonstration personas, as listed in docs/demo-accounts.md. Every account is fictional and exists only in the seeded demo database.
 * The password is a public, intentionally weak demo credential; the sign-in page says so. Never reuse it anywhere real.
 */
export const DEMO_PASSWORD = 'CampusInsights-Demo-2026'

export interface DemoAccount {
  /** The user name, which is also what the sign-in form takes. */
  username: string
  /** The persona's name and what they do, as shown on the picker. */
  name: string
  role: string
}

export interface DemoAccountGroup {
  title: string
  blurb: string
  usernames: readonly string[]
}

/** How the sign-in page and the About site group the personas. Every account is in exactly one group. */
export const DEMO_ACCOUNT_GROUPS: readonly DemoAccountGroup[] = [
  { title: 'Leadership', blurb: 'The whole portfolio: performance, operations and finance.', usernames: ['demo.ceo', 'demo.coo', 'demo.cfo'] },
  { title: 'Properties and Regions', blurb: 'Close to the beds: occupancy, readiness and the queue of things to fix.', usernames: ['demo.asset.east', 'demo.regional.east', 'demo.pm.e001'] },
  { title: 'Leasing and Marketing', blurb: 'Demand, conversion and the channels that create it.', usernames: ['demo.leasing', 'demo.marketing', 'demo.analyst'] },
  { title: 'Operations and Delivery', blurb: 'Work orders, vendors and capital projects.', usernames: ['demo.facilities', 'demo.procurement', 'demo.development'] },
  { title: 'Partners, Investors and Risk', blurb: 'Restricted views of university partnerships, investor reporting and compliance.', usernames: ['demo.partner', 'demo.investor', 'demo.legal'] },
  { title: 'Data', blurb: 'Keeping every figure current, certified and explainable.', usernames: ['demo.dataadmin'] },
]

export const DEMO_ACCOUNTS: readonly DemoAccount[] = [
  { username: 'demo.ceo', name: 'Executive', role: 'Whole portfolio' },
  { username: 'demo.coo', name: 'COO', role: 'Operations across the portfolio' },
  { username: 'demo.cfo', name: 'Finance', role: 'Financial performance' },
  { username: 'demo.asset.east', name: 'Asset manager, East', role: 'East region assets' },
  { username: 'demo.regional.east', name: 'Regional manager, East', role: 'East region properties' },
  { username: 'demo.pm.e001', name: 'Property manager', role: 'Harborstone (E-001)' },
  { username: 'demo.leasing', name: 'Leasing manager', role: 'Leasing performance' },
  { username: 'demo.analyst', name: 'Business analyst', role: 'Leasing and occupancy analysis' },
  { username: 'demo.marketing', name: 'Marketing', role: 'Channels and campaigns' },
  { username: 'demo.partner', name: 'University partnerships', role: 'Partner universities' },
  { username: 'demo.facilities', name: 'Facilities', role: 'Work orders and readiness' },
  { username: 'demo.procurement', name: 'Procurement', role: 'Purchasing and vendors' },
  { username: 'demo.development', name: 'Development', role: 'Capital projects' },
  { username: 'demo.investor', name: 'Investor reporting', role: 'Investor views' },
  { username: 'demo.dataadmin', name: 'Data administrator', role: 'Data health and refresh' },
  { username: 'demo.legal', name: 'Legal and risk', role: 'Risk and compliance' },
]
