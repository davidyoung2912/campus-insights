import type { KpiDetailData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { formatValue, isNumber, type MetricUnit } from '../../../shared/widgets/logic/format'

/** The measure against its target, from zero (docs/visual-pages-plan.md, VI1). No picture without both, or with a value below zero. */
export function targetGauge(detail: KpiDetailData): PictureData | null {
  const m = detail.metric
  if (!m || !isNumber(m.value) || !isNumber(m.targetValue) || m.value < 0 || m.targetValue < 0) return null
  const unit = m.unit as MetricUnit
  return {
    kind: 'gauge', title: 'Against target', limitWord: 'target',
    marks: [{ id: detail.definition.code, label: detail.definition.name, value: m.value, valueText: formatValue(m.value, unit), target: m.targetValue, targetText: formatValue(m.targetValue, unit) }],
  }
}
