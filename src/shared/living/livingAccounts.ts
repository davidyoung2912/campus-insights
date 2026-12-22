/**
 * The six demonstration residents (plan: docs/campus-living-plan.md section 4.7). All fictional; each stands at a different point of the lease, so each sees a different navigation.
 * The accounts are seeded by db/seed/09-living.sql (Phase CL2); the Living sign-in page signs them in (Phase CL3).
 */
export interface LivingAccount {
  username: string
  name: string
  /** The lease phase code, as the server will use it. */
  phase: 'PRE_ARRIVAL' | 'MOVE_IN' | 'DAILY' | 'COMMUNITY' | 'RENEWAL' | 'MOVE_OUT'
  phaseLabel: string
  story: string
}

/** The roommate and the Campus Living staff (LVP1, db/seed/48-living-personas.sql). */
export const LIVING_ROLE_ACCOUNTS: readonly { username: string; name: string; role: string; story: string }[] = [
  { username: 'demo.living.roommate', name: 'Ines', role: 'Roommate', story: 'Shares Maya’s home, not her account.' },
  { username: 'demo.living.manager', name: 'Rowan', role: 'Community manager', story: 'Resident experience for four properties.' },
  { username: 'demo.living.assistant', name: 'Devon', role: 'Community assistant', story: 'Shifts, events and common areas at one property.' },
  { username: 'demo.living.desk', name: 'Avery', role: 'Front desk coordinator', story: 'The service desk at one property.' },
]

export const LIVING_ACCOUNTS: readonly LivingAccount[] = [
  { username: 'demo.living.prearrival', name: 'Maya', phase: 'PRE_ARRIVAL', phaseLabel: 'Pre-Arrival', story: 'Moving in 12 days; three of six readiness items done.' },
  { username: 'demo.living.movein', name: 'Jordan', phase: 'MOVE_IN', phaseLabel: 'Move-In', story: 'Day 2; keys issued, inspection half done.' },
  { username: 'demo.living.daily', name: 'Priya', phase: 'DAILY', phaseLabel: 'Daily Routine', story: 'Rent due in 4 days; a repair under way and a package waiting.' },
  { username: 'demo.living.community', name: 'Mateo', phase: 'COMMUNITY', phaseLabel: 'Community', story: 'Two events to answer and a roommate agreement half done.' },
  { username: 'demo.living.renewal', name: 'Chloe', phase: 'RENEWAL', phaseLabel: 'Renewal', story: 'An early offer closes in 9 days; two of three roommates have decided.' },
  { username: 'demo.living.moveout', name: 'Sam', phase: 'MOVE_OUT', phaseLabel: 'Move-Out', story: '18 days to lease end; self-audit 60 percent done.' },
]
