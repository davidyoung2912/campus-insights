/** The relationships that can explore data of their own (DataScope DS10 and DS11), as app:profile or profile for the two team apps. The server decides access. */
export const TEAM_EXPLORERS: ReadonlySet<string> = new Set(['leasing_manager', 'marketing_manager', 'community_manager'])
export const OUTSIDE_EXPLORERS: ReadonlySet<string> = new Set(['crew:admin', 'crew:dispatcher', 'connect:director'])

/** A few questions to show on the welcome page, by app. For a proposed app they are what it could answer. */
export const EXPLORE_QUESTIONS: Readonly<Record<string, readonly string[]>> = {
  leasing: ['Which sources turn into leases?', 'How do the kinds of tour go?', 'What does a lease cost by source?'],
  living: ['What do residents ask about?', 'Which events do people come to?', 'When are the rooms busy?'],
  crew: ['How do offers go, by trade?', 'Where does work come back?', 'Why are offers declined?'],
  connect: ['How has leased occupancy moved?', 'Which agreement has overdue obligations?'],
  capital: ['How does each fund’s income compare by vintage?', 'Which covenants have the least headroom?'],
  projects: ['Which projects have milestones furthest past baseline?', 'What are change orders costing, by cause?'],
  talent: ['Which roles have required learning overdue, by property?', 'Where does coverage fall short before move-in?'],
  marketplace: ['Which services are delivered on time?', 'When does demand peak?'],
  safety: ['Where do hazards recur?', 'Are corrective actions closing on time?'],
}

export const canExplore = (app: string, profile: string): boolean => TEAM_EXPLORERS.has(profile) || OUTSIDE_EXPLORERS.has(`${app}:${profile}`)
