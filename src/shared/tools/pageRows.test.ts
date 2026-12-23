import { describe, expect, it } from 'vitest'
import { pageRows } from './pageRows'

const table = (title: string) => ({ title, columns: [], rows: [{ a: 1 }], total: 1 })

describe('page rows', () => {
  it('keeps one list for each component that reports, and drops it when released', () => {
    const first = pageRows.report('a', table('One'))
    const again = pageRows.report('a', table('One, filtered'))
    const other = pageRows.report('b', table('Two'))
    expect(pageRows.get().map((t) => t.title)).toEqual(['One, filtered', 'Two'])
    first() // A release after a redraw does not remove the newer report.
    expect(pageRows.get()).toHaveLength(2)
    again()
    other()
    expect(pageRows.get()).toEqual([])
  })
})
