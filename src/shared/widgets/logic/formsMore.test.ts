import { createElement } from 'react'
import { renderToStaticMarkup } from 'react-dom/server'
import { describe, expect, it } from 'vitest'
import { SAMPLE_GROUPS } from '../../../features/about/domain/samples'
import FormChartMore from '../ui/FormChartMore'
import type { ChartPointInput, ChartSeriesInput } from './chart'
import { compatibleKinds } from './chartViews'
import { formSummary, formTable } from './forms'
import {
  boxRows, divergingRows, dumbbellRows, isMore, marimekkoColumns, metricTree, MORE_KINDS, processMap, survivalCurves, tornadoRows, waffle,
} from './formsMore'
import { toSeries } from './adapt'

const series = (points: ChartPointInput[], id = 's', unit = 'COUNT'): ChartSeriesInput => ({ id, name: id, unit, points })
const samples = SAMPLE_GROUPS.flatMap((g) => g.samples).flatMap((s) => (isMore(s.kind) ? [{ kind: s.kind, title: s.title, series: toSeries({ widgetType: s.kind, title: s.title, series: s.series }) }] : []))

describe('the second set of chart forms', () => {
  it('draws, tables and describes a sample of every one, and offers no other view of it', () => {
    expect(samples.map((s) => s.kind).sort()).toEqual([...MORE_KINDS].sort())
    for (const s of samples) {
      const table = formTable(s.kind, s.series)
      expect(table.rows.length, s.kind).toBeGreaterThan(0)
      for (const row of table.rows) expect(row.length, s.kind).toBe(table.head.length)
      expect(formSummary(s.kind, s.title, s.series), s.kind).toContain(s.title)
      expect(formSummary(s.kind, s.title, [])).toBe(`${s.title}. No values to show.`)
      expect(compatibleKinds(s.kind, s.series)).toEqual(s.kind === 'ROOMBOARD' ? [s.kind, 'BUILDING'] : [s.kind])
      const html = renderToStaticMarkup(createElement(FormChartMore, { kind: s.kind, series: s.series }))
      expect(html.length, s.kind).toBeGreaterThan(100)
      expect(html, s.kind).not.toMatch(/NaN|undefined|Infinity/)
    }
  })

  it('leaves out a cohort that rises and a box with too few observations', () => {
    expect(survivalCurves([series([{ x: 0, y: 1 }, { x: 1, y: 0.8 }], 'a'), series([{ x: 0, y: 0.5 }, { x: 1, y: 0.6 }], 'b')]).map((c) => c.id)).toEqual(['a'])
    const box = { y: 3, low: 1, q1: 2, q3: 4, high: 5 }
    expect(boxRows(series([{ x: 'few', size: 4, ...box }, { x: 'enough', size: 5, ...box }])).map((r) => r.label)).toEqual(['enough'])
  })

  it('compares only like units and orders a tornado by swing', () => {
    expect(dumbbellRows([series([{ x: 'a', y: 1 }], 'x', 'COUNT'), series([{ x: 'a', y: 2 }], 'y', 'CURRENCY')])).toEqual([])
    const low = series([{ x: 'small', y: 9, target: 10 }, { x: 'big', y: 2, target: 10 }])
    const high = series([{ x: 'small', y: 11 }, { x: 'big', y: 20 }])
    expect(tornadoRows([low, high]).map((r) => r.label)).toEqual(['big', 'small'])
  })

  it('splits one series by sign, sizes columns by their totals and never fills past a hundred squares', () => {
    expect(divergingRows([series([{ x: 'a', y: -4 }, { x: 'b', y: 2 }])]).map((r) => [r.left, r.right])).toEqual([[4, null], [null, 2]])
    expect(marimekkoColumns([series([{ x: 'a', y: 30 }, { x: 'b', y: 10 }]), series([{ x: 'a', y: null }, { x: 'b', y: 10 }], 't')]).map((c) => c.width)).toEqual([0.6, 0.4])
    const thirds = waffle(series([{ x: 'a', y: 1 }, { x: 'b', y: 1 }, { x: 'c', y: 1 }]))
    expect(thirds.parts.map((p) => p.squares)).toEqual([34, 33, 33])
    const part = waffle(series([{ x: 'a', y: 0.4 }], 's', 'PERCENT'))
    expect(part.cells.filter((c) => c === 0)).toHaveLength(40)
    expect(part.cells).toHaveLength(100)
  })

  it('lays steps out left to right, keeps a step back as a back link, and does not follow a loop in a tree', () => {
    const map = processMap(series([{ x: 'a', y: 2, links: [{ to: 'b', value: 2 }] }, { x: 'b', y: 2, links: [{ to: 'a', value: 1 }, { to: 'nowhere' }] }]))
    expect(map.nodes.map((n) => n.col)).toEqual([0, 1])
    expect(map.edges.map((e) => e.back)).toEqual([false, true])
    const tree = metricTree(series([{ x: 'a', y: 1, links: [{ to: 'b', related: true }] }, { x: 'b', y: 1, links: [{ to: 'a' }] }]))
    expect(tree?.children[0]).toMatchObject({ key: 'b', related: true, children: [] })
  })
})
