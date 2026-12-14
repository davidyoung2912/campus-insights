import { hasFindingMarks } from './chartFindings'
import { hasOutcomeCheck, hasRecommendations } from './recommendation'

/**
 * How much logic stands behind a chart (Phase 27 C11), framework-free. A chart that is watched by a Mycroft monitor, has playbooks for its next steps, or both is a decision chart; every other
 * chart draws and explains but does not follow anything. The signal is read from the same lists the chart's own panels use, so it cannot promise what the chart does not do.
 */
export interface ChartDepth {
  monitored: boolean
  playbooks: boolean
  outcome: boolean
  rows: readonly { key: 'monitored' | 'playbooks' | 'outcome'; yes: boolean; text: string }[]
  /** A short sentence for the button's accessible name. */
  summary: string
}

export function chartDepth(metricCode: string | undefined | null): ChartDepth | null {
  const monitored = hasFindingMarks(metricCode)
  const playbooks = hasRecommendations(metricCode)
  if (!monitored && !playbooks) return null
  const outcome = hasOutcomeCheck(metricCode)
  const rows = [
    { key: 'monitored', yes: monitored, text: monitored ? 'Watched by Mycroft' : 'Not watched by Mycroft' },
    { key: 'playbooks', yes: playbooks, text: playbooks ? 'Next steps from playbooks' : 'No playbooks' },
    { key: 'outcome', yes: outcome, text: outcome ? 'Outcome check after an action' : 'No outcome check' },
  ] as const
  const has = [monitored && 'watched by Mycroft', playbooks && 'has next steps', outcome && 'checks the outcome'].filter(Boolean).join(', ')
  return { monitored, playbooks, outcome, rows, summary: `Decision chart: ${has}` }
}
