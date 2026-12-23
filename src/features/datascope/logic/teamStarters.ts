/** The ready questions of the team screens (DS10): a dataset and how it is arranged. A question whose dataset or codes the person lacks is not offered. */
import { defaultAnalysis, type Analysis } from './spec'
import type { Dataset } from './types'

export interface TeamStarter { id: string; question: string; dataset: string; rows: string[]; columns?: string[]; measures: string[] }

export const TEAM_STARTERS: readonly TeamStarter[] = [
  { id: 'sources', question: 'Which sources turn into leases?', dataset: 'FUNNEL', rows: ['SOURCE'], measures: ['PROSPECTS', 'TOUR_RATE', 'LEASE_RATE'] },
  { id: 'tours', question: 'How do the kinds of tour go?', dataset: 'FUNNEL', rows: ['TOUR_FORMAT'], measures: ['TOURED', 'APPLY_RATE', 'LEASE_RATE'] },
  { id: 'spend', question: 'What does a lease cost by source?', dataset: 'MARKETING', rows: ['SOURCE'], measures: ['SPEND', 'COST_PER_LEAD', 'COST_PER_LEASE'] },
  { id: 'service', question: 'What do residents ask about?', dataset: 'SERVICE', rows: ['TOPIC'], measures: ['REQUESTS', 'REPLY_HOURS', 'REPLIED_RATE'] },
  { id: 'turnout', question: 'Which events do people come to?', dataset: 'EVENTS', rows: ['KIND'], columns: ['PROPERTY'], measures: ['TURNOUT'] },
  { id: 'rooms', question: 'When are the rooms busy?', dataset: 'AMENITY', rows: ['AMENITY'], columns: ['TIME_BAND'], measures: ['BOOKED_RATE'] },
]

/** The analysis a starter opens, or null where its dataset or one of its codes is not offered. */
export function teamStarterAnalysis(starter: TeamStarter, datasets: readonly Dataset[]): Analysis | null {
  const d = datasets.find((x) => x.code === starter.dataset)
  const columns = starter.columns ?? []
  if (!d || ![...starter.rows, ...columns].every((c) => d.dimensions.some((x) => x.code === c)) || !starter.measures.every((c) => d.measures.some((m) => m.code === c))) return null
  return { ...defaultAnalysis(d), rows: [...starter.rows], columns: [...columns], measures: [...starter.measures] }
}
