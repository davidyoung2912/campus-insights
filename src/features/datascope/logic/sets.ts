/**
 * Saved property sets (docs/datascope-plan.md, DS6d). A set is applied as an ordinary property filter, so the server needs nothing more to read it and the
 * reader's own scope still decides what is shown.
 */
import type { DataScopeSet } from '../../../shared/api/types'
import type { Analysis } from './spec'

export const MIN_IN_SET = 2

/** The analysis narrowed to a set's properties, in place of any property filter. */
export const applySet = (a: Analysis, set: DataScopeSet): Analysis => ({
  ...a,
  filters: [...a.filters.filter((f) => f.dimension !== 'PROPERTY'), { dimension: 'PROPERTY', values: set.properties.map((p) => p.propertyId) }],
})

/** The set the property filter is, if it is exactly one of them. */
export function appliedSet(a: Analysis, sets: readonly DataScopeSet[]): DataScopeSet | undefined {
  const values = new Set(a.filters.find((f) => f.dimension === 'PROPERTY')?.values)
  return sets.find((s) => s.properties.length === values.size && s.properties.every((p) => values.has(p.propertyId)))
}
