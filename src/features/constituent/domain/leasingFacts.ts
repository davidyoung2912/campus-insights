import type { LeasingFactData, LeasingNearbyData } from '../../../shared/api/types'

/** Campus Leasing published facts (LSG9): framework-free words. The facts, amounts and dates are the server's. */

export interface FactGroup { topic: string; label: string; facts: LeasingFactData[] }

/** Facts grouped by topic, in the order the server sent them. */
export function factGroups(facts: readonly LeasingFactData[]): FactGroup[] {
  const groups: FactGroup[] = []
  for (const f of facts) {
    const g = groups.find((x) => x.topic === f.topic)
    if (g) g.facts.push(f)
    else groups.push({ topic: f.topic, label: f.topicLabel, facts: [f] })
  }
  return groups
}

/** "$35 once. Paid once with an application." */
export function factText(f: Pick<LeasingFactData, 'amount' | 'period' | 'detail'>): string {
  if (f.amount === null || f.amount === undefined) return f.detail
  return `$${f.amount} ${f.period === 'MONTHLY' ? 'a month' : 'once'}. ${f.detail}`
}

/** "Corner Market Grocery: about 8 min walking, 5 min by bus." */
export function nearbyText(n: Pick<LeasingNearbyData, 'name' | 'walkMinutes' | 'transitMinutes'>): string {
  const times = [n.walkMinutes != null ? `${n.walkMinutes} min walking` : '', n.transitMinutes != null ? `${n.transitMinutes} min by bus` : ''].filter(Boolean)
  return `${n.name}: about ${times.join(', ')}.`
}
