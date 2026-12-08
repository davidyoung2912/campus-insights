import type { KpiCardData } from '../api/types'

/**
 * What the page is showing right now: its headline cards and how fresh its data is. Whatever draws them reports them, so a tool reads exactly what the person sees (after the
 * comparison choice and their own widget arrangement), not whatever happens to be cached. Memory only; framework-free.
 */
export interface FigureStatus {
  dataStatus: string
  asOfUtc?: string
  warnings: readonly string[]
}

export type FigureReport = { cards: readonly KpiCardData[] } | { status: FigureStatus }

export interface PageFigures {
  cards: readonly KpiCardData[]
  statuses: readonly FigureStatus[]
}

const reports = new Set<FigureReport>()
const listeners = new Set<() => void>()
let snapshot: PageFigures = { cards: [], statuses: [] }

function publish(): void {
  const cards = new Map<string, KpiCardData>()
  const statuses: FigureStatus[] = []
  // The same strip can be drawn twice (the page and its presentation), so a card is counted once.
  for (const r of reports) {
    if ('cards' in r) for (const c of r.cards) cards.set(`${c.key}|${c.metric.code}`, c)
    else statuses.push(r.status)
  }
  snapshot = { cards: [...cards.values()], statuses }
  listeners.forEach((l) => l())
}

export const pageFigures = {
  get: (): PageFigures => snapshot,
  report(report: FigureReport): () => void {
    reports.add(report)
    publish()
    return () => {
      reports.delete(report)
      publish()
    }
  },
  subscribe(listener: () => void): () => void {
    listeners.add(listener)
    return () => void listeners.delete(listener)
  },
}
