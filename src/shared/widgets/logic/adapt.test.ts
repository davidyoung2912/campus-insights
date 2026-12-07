import { describe, expect, it } from 'vitest'
import { toRankingItems, toSeries } from './adapt'
import { DASHBOARD, LINE } from '../../../features/gallery/fixtures'
import { planWidgets } from './widgetModel'

describe('adapters', () => {
  it('maps API chart series to chart input, keeping gaps', () => {
    const s = toSeries(LINE)
    expect(s).toHaveLength(2)
    expect(s[0].points[2].y).toBeNull()
  })
  it('reads ranking items, skipping unlabeled ones and keeping a missing value as null', () => {
    expect(toRankingItems([{ label: 'A', value: 2 }, { name: 'B' }, { value: 5 }, { label: 'C', value: 'x' }])).toEqual([
      { label: 'A', value: 2, unit: 'COUNT', note: undefined, route: undefined },
      { label: 'B', value: null, unit: 'COUNT', note: undefined, route: undefined },
      { label: 'C', value: null, unit: 'COUNT', note: undefined, route: undefined },
    ])
  })
  it('plans the gallery dashboard: priority order, unknown type dropped', () => {
    expect(planWidgets(DASHBOARD.widgets).map((p) => p.widget.key)).toEqual(['kpis', 'trend', 'table', 'none'])
  })
})
