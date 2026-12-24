/** Stepping into a member from "Explain this number". The ranking and every figure are the server's. */
import type { DataScopeLimits } from '../../../shared/api/types'
import { setFilter, toSpec, type Analysis } from './spec'

/** Only what an explanation reads: the filters, the period and the comparison. */
export const explainSpec = (a: Analysis, compare: string) => ({ ...toSpec(a), rows: [], columns: [], sort: undefined, keep: undefined, lens: undefined, compare })

/** Keeps the member and breaks the figure down by the next most telling field. */
export function stepInFrom(a: Analysis, dimension: string, key: string, measure: string, compare: string, next: string | undefined, limits: DataScopeLimits): Analysis {
  const narrowed = setFilter(a, dimension, [key])
  const rows = (next ? [next] : narrowed.rows.filter((c) => c !== dimension)).slice(0, limits.maxRowDimensions)
  return { ...narrowed, rows, columns: narrowed.columns.filter((c) => c !== dimension && !rows.includes(c)), measures: [measure], compare, lens: undefined, sort: undefined, method: undefined }
}
