import type { CollectionsForecastData } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'
import { formatValue } from '../../../shared/widgets/logic/format'
import { monthText } from './collections'

/** The cash forecast as stairs (docs/visual-pages-plan.md, VI2): received, the method tried on earlier months, and ahead. Separate flights, never added. */
export function forecastStairs(d: Pick<CollectionsForecastData, 'history' | 'backtests' | 'forecast'>): PictureData {
  const step = (group: string, month: string, value: number, projected: boolean): Mark[] => value < 0 ? [] : [{
    id: `${group}-${month}`, label: `${group}, ${monthText(month)}`, group, lane: monthText(month), value,
    valueText: formatValue(value, 'CURRENCY', { compact: true }), ...(projected ? { projected } : {}),
  }]
  return {
    kind: 'stairs', title: 'Cash received, the method tested, and forecast',
    marks: d.forecast.length === 0 ? [] : [
      // A month with no cash applied is not zero cash: it has no step.
      ...d.history.filter((h) => h.hasData).flatMap((h) => step('Received', h.month, h.netReceived, false)),
      ...d.backtests.flatMap((b) => step('Tested forecast', b.month, b.predicted, true)),
      ...d.forecast.flatMap((f) => step('Forecast', f.month, f.amount, true)),
    ],
  }
}
