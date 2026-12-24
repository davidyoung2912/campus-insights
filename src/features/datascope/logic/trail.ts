/**
 * The trail: every arrangement visited, as a tree. Going to one already there (Back, or a click) rewinds to it; a new change from an earlier step starts a
 * branch and keeps the old one. An address holds codes and member keys only, so a step holds no data.
 */
import { METHOD_LABELS } from './method'
import { memberName } from './result'
import { COMPARE_LABELS, LENS_LABELS, type Analysis } from './spec'
import type { Dataset } from './types'

export interface Step { id: number; parent: number | null; address: string; label: string }
export interface Trail { steps: Step[]; current: number }

/** A starting value, untuned. Past it, the oldest step with nothing after it is dropped. */
export const MAX_STEPS = 60

export const emptyTrail: Trail = { steps: [], current: -1 }
export const currentStep = (t: Trail): Step | undefined => t.steps.find((s) => s.id === t.current)

export function visit(t: Trail, address: string, label: (from: Step | undefined) => string): Trail {
  const here = currentStep(t)
  if (here?.address === address) return t
  const near = t.steps.find((s) => s.address === address && (s.parent === t.current || s.id === here?.parent)) ?? t.steps.find((s) => s.address === address)
  if (near) return { ...t, current: near.id }
  const id = 1 + Math.max(0, ...t.steps.map((s) => s.id))
  let steps = [...t.steps, { id, parent: here?.id ?? null, address, label: label(here) }]
  if (steps.length > MAX_STEPS) {
    const spare = steps.find((s) => s.id !== id && !steps.some((x) => x.parent === s.id))
    if (spare) steps = steps.filter((s) => s !== spare)
  }
  return { steps, current: id }
}

/** The steps in reading order, each with how far in it sits: a second and later branch is drawn one level in. */
export function outline(t: Trail): { step: Step; level: number }[] {
  const out: { step: Step; level: number }[] = []
  const known = new Set(t.steps.map((s) => s.id))
  const childrenOf = (id: number) => t.steps.filter((s) => s.parent === id)
  const walk = (step: Step, level: number) => {
    out.push({ step, level })
    // Branches first, the first line of enquiry last, so it carries straight on.
    const [first, ...branches] = childrenOf(step.id)
    branches.forEach((b) => walk(b, level + 1))
    if (first) walk(first, level)
  }
  t.steps.filter((s) => s.parent === null || !known.has(s.parent)).forEach((s) => walk(s, 0))
  return out
}

/** One change in plain words. */
export function stepLabel(d: Dataset, before: Analysis | undefined, after: Analysis, names: ReadonlyMap<string, string>): string {
  if (!before) return `Started with ${d.label.toLowerCase()}`
  if (before.dataset !== after.dataset) return `Moved to ${d.label.toLowerCase()}`
  const field = (code: string) => d.dimensions.find((x) => x.code === code)?.label ?? code
  if (before.method !== after.method) return after.method ? METHOD_LABELS[after.method] : 'Back to the pivot'
  if (before.of !== after.of || before.field !== after.field || before.by !== after.by || before.peers !== after.peers) return 'Changed the method settings'
  const added = after.filters.find((f) => {
    const was = before.filters.find((x) => x.dimension === f.dimension)
    return was?.values.join() !== f.values.join() || was.exclude !== f.exclude
  })
  if (added?.exclude) return added.values.length === 1 ? `Left out ${memberName(names, added.dimension, added.values[0]!)}` : `Left out ${added.values.length} of ${field(added.dimension)}`
  if (added) return added.values.length === 1 ? `Narrowed to ${memberName(names, added.dimension, added.values[0]!)}` : `Filtered ${field(added.dimension)} to ${added.values.length}`
  const cleared = before.filters.find((f) => !after.filters.some((x) => x.dimension === f.dimension))
  if (cleared) return `Cleared the ${field(cleared.dimension).toLowerCase()} filter`
  if (before.rows.join() !== after.rows.join()) return after.rows.length > 0 ? `Rows by ${after.rows.map(field).join(', then ')}` : 'Took the rows out'
  if (before.columns.join() !== after.columns.join()) return after.columns.length > 0 ? `Across ${after.columns.map(field).join(' and ')}` : 'Took the columns out'
  if (before.measures.join() !== after.measures.join()) return `Figures: ${after.measures.map((c) => d.measures.find((m) => m.code === c)?.label ?? c).join(', ')}`
  if (before.compare !== after.compare) return after.compare ? `Compared with ${COMPARE_LABELS[after.compare]?.toLowerCase()}` : 'Stopped comparing'
  if (before.lens !== after.lens) return after.lens ? `Shown as ${LENS_LABELS[after.lens]?.toLowerCase()}` : 'Plain figures again'
  if (before.from !== after.from || before.to !== after.to || before.basis !== after.basis) return 'Changed the period'
  if (before.sort?.measure !== after.sort?.measure || before.sort?.direction !== after.sort?.direction) return 'Changed the order'
  return before.view !== after.view ? (after.view === 'chart' ? 'Drew a chart' : 'Back to the table') : 'Changed the view'
}
