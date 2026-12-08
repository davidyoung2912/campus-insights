import { describe, expect, it } from 'vitest'
import { exportFileName, exportFilters, exportableTables, reportModule } from './exportModel'
import type { Widget } from '../../api/types'

const w = (key: string, extra: Partial<Widget> = {}) => ({ key, widgetType: 'TABLE', title: key, ...extra }) as Widget

describe('exportModel', () => {
  it('lists only visible table widgets, by priority', () => {
    const list = exportableTables([
      w('b', { priority: 2, table: { title: 'B', columns: [], rows: [], widgetType: 'TABLE' } as never }),
      w('hidden', { visible: false, table: { title: 'H', columns: [], rows: [], widgetType: 'TABLE' } as never }),
      w('a', { priority: 1, table: { title: 'A', columns: [], rows: [], widgetType: 'TABLE' } as never }),
      w('kpis'),
    ])
    expect(list.map((t) => t.key)).toEqual(['a', 'b'])
  })
  it('keeps only the filters the export accepts', () => {
    expect(exportFilters({ regionId: 'r', comparison: 'PRIOR', fromDate: '', termType: 'FALL' })).toEqual({ regionId: 'r', termType: 'FALL' })
  })
  it('makes a safe file name', () => {
    expect(exportFileName('Marketing', 'channels/../x', '2026-12-06')).toBe('campus-insights-marketing-channels-x-2026-12-06.csv')
  })
  it('names the module of a report', () => {
    expect(reportModule('finance')).toBe('FINANCE')
    expect(reportModule('regional')).toBe('PORTFOLIO')
  })
})
