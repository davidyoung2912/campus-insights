/**
 * The About site's things to play with: what a visitor came for, a few unit turns to move and the beds-to-target arithmetic. Framework-free, with made-up figures.
 * The turn stages and risk rule, and the beds-to-target sums, are the server's own (Metrics/TurnRisk.cs, ToolCalculators.PaceTarget); gates/about.test.ts checks the stages.
 */
import type { DeviceStore } from '../../../shared/data/deviceStorage'
import type { Track } from './path'

/* ---------- What brings you here? ---------- */

export interface Interest { id: string; label: string; pages: readonly string[]; tools: readonly string[]; questions: readonly string[]; track: Track | null; username: string }

export const INTERESTS: readonly Interest[] = [
  { id: 'leadership', label: 'Running the business', pages: ['story', 'product', 'value'], tools: ['Compare properties', 'Property visit sheet', 'Copy a briefing'], questions: ['What needs me today?', 'Which properties moved the most in the last 30 days?'], track: null, username: 'demo.ceo' },
  { id: 'leasing', label: 'Filling beds', pages: ['story', 'product', 'charts'], tools: ['Beds to target', 'Rate change check', 'Funnel back-solver'], questions: ['Show me the five lowest properties by leased occupancy.', 'What does leased occupancy mean?'], track: 'Leasing', username: 'demo.leasing' },
  { id: 'operations', label: 'Running properties', pages: ['product', 'together', 'workbench'], tools: ['Turn capacity', 'Move-in readiness', 'Repair or replace'], questions: ['Summarise my open high-severity exceptions.', 'How do I add a note here?'], track: 'Operations', username: 'demo.pm.e001' },
  { id: 'finance', label: 'Money and reporting', pages: ['value', 'trust', 'charts'], tools: ['NOI sensitivity', 'Covenant headroom', 'Variance commentary'], questions: ['Why is NOI off?', 'Which properties are furthest below NOI budget?'], track: 'Finance', username: 'demo.cfo' },
  { id: 'risk', label: 'Partners and risk', pages: ['security', 'together', 'trust'], tools: ['Deadline radar', 'Gate readiness', 'Can I quote this?'], questions: ['What needs me today?', 'How do I use this?'], track: 'Partners and risk', username: 'demo.legal' },
]

const KEY = 'ci.about.interest'

export function readInterest(store: DeviceStore | null): Interest | null {
  try { return INTERESTS.find((i) => i.id === store?.getItem(KEY)) ?? null } catch { return null }
}

export function saveInterest(store: DeviceStore | null, id: string | null): void {
  try { if (id === null) store?.removeItem(KEY); else store?.setItem(KEY, id) } catch { /* a blocked store only means the choice is not remembered */ }
}

/* ---------- A few turns to move ---------- */

export const STAGES: readonly string[] = ['Inspect', 'Repair', 'Paint', 'Clean', 'Furnish', 'Sign off', 'Ready']
export const DAYS_PER_STAGE = 2
/** The demonstration database warns when more than this many turns are at risk. */
export const AT_RISK_LIMIT = 5

export interface Turn { unit: string; stage: number; daysLeft: number }
export type Risk = 'Ready' | 'Late' | 'At risk' | 'On track'

export function riskOf(t: Turn): Risk {
  if (t.stage >= STAGES.length - 1) return 'Ready'
  if (t.daysLeft < 0) return 'Late'
  return (STAGES.length - 1 - t.stage) * DAYS_PER_STAGE > t.daysLeft ? 'At risk' : 'On track'
}

export const START_TURNS: readonly Turn[] = [
  { unit: '101', stage: 1, daysLeft: 8 }, { unit: '102', stage: 3, daysLeft: 4 }, { unit: '103', stage: 2, daysLeft: 6 }, { unit: '104', stage: 4, daysLeft: 2 },
  { unit: '201', stage: 0, daysLeft: 10 }, { unit: '202', stage: 5, daysLeft: 1 }, { unit: '203', stage: 2, daysLeft: 5 }, { unit: '204', stage: 3, daysLeft: 9 },
  { unit: '301', stage: 6, daysLeft: 3 }, { unit: '302', stage: 4, daysLeft: 7 },
]

export const moveOn = (turns: readonly Turn[], unit: string): Turn[] => turns.map((t) => (t.unit === unit ? { ...t, stage: Math.min(STAGES.length - 1, t.stage + 1) } : t))

export const countOf = (turns: readonly Turn[], ...risks: Risk[]): number => turns.filter((t) => risks.includes(riskOf(t))).length

/** Worst first, as on the board. */
export const boardOrder = (turns: readonly Turn[]): Turn[] => {
  const rank: Record<Risk, number> = { Late: 0, 'At risk': 1, 'On track': 2, Ready: 3 }
  return turns.toSorted((a, b) => rank[riskOf(a)] - rank[riskOf(b)] || a.daysLeft - b.daysLeft)
}

/* ---------- Beds to target ---------- */

export const PACE_START = { target: 600, leased: 468, weeks: 36, recent: 2.1 }

export function bedsToTarget(target: number, leased: number, weeks: number) {
  const remaining = Math.max(0, target - leased)
  return { remaining, perWeek: weeks > 0 ? remaining / weeks : null }
}
