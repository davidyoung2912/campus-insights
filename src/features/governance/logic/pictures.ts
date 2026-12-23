/** The pictures of Governance (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import { GAUGE_ITEMS, RAIL_ITEMS } from '../../../domain/pictures'
import type { CertificationCalendarItem, DatasetGovernanceData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { hoursText } from './governanceModel'

/** Each dataset's age against its own limit, those past it first. */
export function datasetGauges(datasets: readonly DatasetGovernanceData[]): PictureData {
  return {
    kind: 'gauge', title: `Dataset age against its limit, up to ${GAUGE_ITEMS}, those past it first`,
    marks: [...datasets].sort((a, b) => Number(b.isOverdue) - Number(a.isOverdue)).slice(0, GAUGE_ITEMS).map((d) => ({
      id: d.datasetCode, label: d.datasetCode, value: d.ageHours, valueText: hoursText(d.ageHours), target: d.limitHours, targetText: hoursText(d.limitHours),
      state: d.isOverdue ? 'bad' : 'good', stateText: d.isOverdue ? 'Past its limit' : 'Within its limit',
    })),
  }
}

export function reviewRail(items: readonly CertificationCalendarItem[]): PictureData {
  return {
    kind: 'rail', title: `Next metric reviews, the earliest ${RAIL_ITEMS}`,
    marks: items.filter((m) => m.nextReviewOn).sort((a, b) => a.nextReviewOn!.localeCompare(b.nextReviewOn!)).slice(0, RAIL_ITEMS).map((m) => ({
      id: m.metricCode, label: m.metricName, date: m.nextReviewOn!.slice(0, 10),
      state: (m.daysUntilDue ?? 0) < 0 ? 'bad' : 'next', stateText: (m.daysUntilDue ?? 0) < 0 ? 'Overdue' : 'Due',
    })),
  }
}
