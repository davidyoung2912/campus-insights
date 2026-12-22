import { describe, expect, it } from 'vitest'
import { alignOf, ariaSort, cellText, nextSort, sortRows, toCards, type ColumnInput } from './table'
import { kindOf, planWidgets, hasContent, safeRoute } from './widgetModel'
import { KIND_LABEL } from './chartViews'

const cols: ColumnInput[] = [
  { key: 'name', label: 'Property', dataType: 'TEXT' },
  { key: 'occ', label: 'Occupancy', dataType: 'PERCENT' },
  { key: 'beds', label: 'Beds', dataType: 'NUMBER' },
]
const rows = [{ name: 'Birch', occ: 0.9, beds: 400 }, { name: 'Aspen', occ: null, beds: 250 }, { name: 'Cedar', occ: 0.95, beds: null }]

describe('table', () => {
  it('formats cells and never shows a missing one as 0', () => {
    expect(cellText(cols[1], rows[0])).toBe('90.0%')
    expect(cellText(cols[1], rows[1])).toBe('Not available')
    expect(cellText(cols[2], rows[2])).toBe('Not available')
  })
  it('formats a ratio column as a multiple, right aligned, and a missing one as not available', () => {
    const dscr: ColumnInput = { key: 'dscr', label: 'DSCR', dataType: 'RATIO' }
    expect(cellText(dscr, { dscr: 1.4833 })).toBe('1.48x')
    expect(cellText(dscr, { dscr: null })).toBe('Not available')
    expect(alignOf(dscr)).toBe('right')
  })
  it('sorts with missing values last in both directions', () => {
    expect(sortRows(rows, cols, { key: 'occ', dir: 'asc' }).map((r) => r.name)).toEqual(['Birch', 'Cedar', 'Aspen'])
    expect(sortRows(rows, cols, { key: 'occ', dir: 'desc' }).map((r) => r.name)).toEqual(['Cedar', 'Birch', 'Aspen'])
    expect(sortRows(rows, cols, { key: 'name', dir: 'asc' }).map((r) => r.name)).toEqual(['Aspen', 'Birch', 'Cedar'])
    expect(sortRows(rows, cols, null)).toEqual(rows)
  })
  it('cycles sort and reports aria-sort', () => {
    const a = nextSort(null, 'occ')
    const b = nextSort(a, 'occ')
    expect(a).toEqual({ key: 'occ', dir: 'asc' })
    expect(b).toEqual({ key: 'occ', dir: 'desc' })
    expect(nextSort(b, 'occ')).toBeNull()
    expect(ariaSort(a, 'occ')).toBe('ascending')
    expect(ariaSort(a, 'name')).toBe('none')
  })
  it('right-aligns numbers and builds phone cards', () => {
    expect(alignOf(cols[2])).toBe('right')
    expect(alignOf(cols[0])).toBe('left')
    const cards = toCards(rows, cols)
    expect(cards[0]).toEqual({ title: 'Birch', lines: [{ label: 'Occupancy', text: '90.0%' }, { label: 'Beds', text: '400' }] })
  })
})

describe('widget plan', () => {
  const w = (key: string, widgetType: string, priority?: number, visible?: boolean) => ({ key, widgetType, title: key, priority, visible })
  it('orders by priority, drops hidden and unknown widgets', () => {
    const plan = planWidgets([w('c', 'LINE', 3), w('a', 'KPI_STRIP', 1), w('x', 'HOLOGRAM', 0), w('h', 'BAR', 2, false), w('b', 'TABLE', 1)])
    expect(plan.map((p) => p.widget.key)).toEqual(['a', 'b', 'c'])
    expect(plan.map((p) => p.kind)).toEqual(['kpis', 'table', 'chart'])
  })
  it('maps every API widget type', () => {
    for (const t of ['KPI_STRIP', 'LINE', 'AREA', 'BAR', 'STACKED_BAR', 'FUNNEL', 'TABLE', 'EXCEPTION_LIST', 'ACTION_QUEUE', 'NARRATIVE', 'RANKING']) expect(kindOf(t)).not.toBeNull()
    for (const t of Object.keys(KIND_LABEL)) expect(kindOf(t)).toBe('chart')
  })
  it('detects missing payloads', () => {
    expect(hasContent('kpis', { ...w('a', 'KPI_STRIP'), kpis: [] })).toBe(false)
    expect(hasContent('narrative', { ...w('a', 'NARRATIVE'), text: '  ' })).toBe(false)
    expect(hasContent('ranking', { ...w('a', 'RANKING'), items: [{}] })).toBe(true)
  })
  it('links only internal routes', () => {
    expect(safeRoute('/performance')).toBe('/performance')
    expect(safeRoute('//evil.test')).toBeUndefined()
    expect(safeRoute('https://evil.test')).toBeUndefined()
  })
})

describe('numbers in cells', () => {
  const col = (dataType: string) => ({ key: 'v', label: 'V', dataType }) as unknown as ColumnInput
  it('rounds to two decimals and drops trailing zeros, whatever the type the server names', () => {
    expect(cellText(col('DAYS'), { v: 286.3333333333333 })).toBe('286.33')
    expect(cellText(col('DAYS'), { v: 211.33333333333334 })).toBe('211.33')
    expect(cellText(col('DAYS'), { v: 8 })).toBe('8')
    expect(cellText(col('NUMBER'), { v: 1234.5 })).toBe('1,234.5')
    expect(cellText(col('COUNT'), { v: 12 })).toBe('12')
  })
})
