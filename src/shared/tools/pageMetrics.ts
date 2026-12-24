/** The metrics whose figures are on screen, reported by whatever draws them, so the rail card can offer their definitions (docs/left-rail-card-plan.md, L5). Memory only; framework-free. */
export interface PageMetric { code: string; label: string }

const reports = new Map<string, PageMetric>()
const listeners = new Set<() => void>()
let snapshot: readonly PageMetric[] = []

function publish(): void {
  const all = [...reports.values()]
  // Two figures of one metric are one definition; the first label on the page names it.
  snapshot = all.filter((m, i) => all.findIndex((o) => o.code === m.code) === i)
  listeners.forEach((l) => l())
}

export const pageMetrics = {
  get: (): readonly PageMetric[] => snapshot,
  /** `id` is the drawing component's own, so a redraw replaces its entry. Returns the removal. */
  report(id: string, metric: PageMetric): () => void {
    reports.set(id, metric)
    publish()
    return () => {
      if (reports.get(id) !== metric) return
      reports.delete(id)
      publish()
    }
  },
  subscribe(listener: () => void): () => void {
    listeners.add(listener)
    return () => void listeners.delete(listener)
  },
}
