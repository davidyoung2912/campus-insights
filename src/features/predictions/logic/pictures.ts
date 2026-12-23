/** The pictures of Predictions (docs/visual-pages-plan.md, VI6). Each says only what its response said. */
import type { PredictionData } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'
import { formatValue } from '../../../shared/widgets/logic/format'

/** Each prediction's typical miss against its limit. A miss that cannot be read on the limit's own scale is not drawn. */
export function missGauges(predictions: readonly PredictionData[]): PictureData {
  return {
    kind: 'gauge', title: 'Typical miss against the limit for each',
    marks: predictions.flatMap((p): Mark[] => {
      const miss = p.relativeLimit ? p.relativeMiss : p.typicalMiss
      if (miss == null) return []
      const unit = p.relativeLimit ? 'PERCENT' : p.unit
      return [{
        id: p.code, label: p.title, value: miss, valueText: formatValue(miss, unit), target: p.limit, targetText: formatValue(p.limit, unit),
        state: p.withheldReason ? 'bad' : 'good', stateText: p.withheldReason ? 'Withheld' : 'Shown', row: `prediction-${p.code}`,
        detail: p.withheldReason ? [p.withheldReason] : [`Tried ${p.tests} times`],
      }]
    }),
  }
}
