import { describe, expect, it } from 'vitest'
import { toSeries } from '../../../shared/widgets/logic/adapt'
import { compatibleKinds, isTimeAxis, KIND_LABEL } from '../../../shared/widgets/logic/chartViews'
import { isForm } from '../../../shared/widgets/logic/forms'
import { SAMPLE_GROUPS } from './samples'

const samples = SAMPLE_GROUPS.flatMap((g) => g.samples)
const seriesOf = (s: (typeof samples)[number]) => toSeries({ widgetType: 'LINE', title: s.title, series: s.series })

describe('About chart gallery samples', () => {
  it('has exactly one sample for every view the app can draw', () => {
    expect(samples.map((s) => s.kind).sort()).toEqual(Object.keys(KIND_LABEL).sort())
  })

  it('never shows a view on data the app would not offer it for', () => {
    // The special forms, flows, funnels and scatters arrive from the server as themselves; every other view must be one the app offers for that data.
    for (const s of samples.filter((x) => !isForm(x.kind) && !['SCATTER', 'SANKEY', 'FUNNEL'].includes(x.kind))) {
      const series = seriesOf(s)
      expect(compatibleKinds(isTimeAxis(series) ? 'LINE' : 'BAR', series), s.title).toContain(s.kind)
    }
  })

  it('keeps titles unique and every series filled', () => {
    expect(new Set(samples.map((s) => s.title)).size).toBe(samples.length)
    for (const s of samples) for (const series of s.series) expect(series.points.length, s.title).toBeGreaterThan(1)
  })
})
