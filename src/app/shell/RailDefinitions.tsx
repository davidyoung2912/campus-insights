import { useState, useSyncExternalStore } from 'react'
import { pageMetrics, type PageMetric } from '../../shared/tools/pageMetrics'
import { Button } from '../../shared/ui/Button'
import { Dialog } from '../../shared/ui/Dialog'
import { ChevronDown, CircleHelp } from '../../shared/ui/icons'
import { MetricDefinitionText } from '../../shared/widgets/ui/MetricDefinitionText'
import { RAIL_DEFINITIONS } from '../../shared/rail/railCard'

/** The metrics on this page, each opening its plain-language definition. */
export function RailDefinitions() {
  const metrics = useSyncExternalStore(pageMetrics.subscribe, pageMetrics.get)
  const [asked, setAsked] = useState<PageMetric | null>(null)
  const [all, setAll] = useState(false)
  if (metrics.length === 0 && !asked) return null
  return (
    <div className="rail-card__group">
      <ul className="rail-card__list" aria-label="Definitions">
        {(all ? metrics : metrics.slice(0, RAIL_DEFINITIONS)).map((m) => (
          <li key={m.code}>
            <button type="button" className="rail-card__link rail-card__link--button" aria-haspopup="dialog" onClick={() => setAsked(m)}>
              <CircleHelp aria-hidden="true" className="btn__icon" />
              <span>{m.label}</span>
            </button>
          </li>
        ))}
      </ul>
      {!all && metrics.length > RAIL_DEFINITIONS && <Button icon={ChevronDown} variant="secondary" onClick={() => setAll(true)}>Show all {metrics.length}</Button>}
      {asked && (
        <Dialog title={asked.label} subtext="What this figure means." icon={CircleHelp} onClose={() => setAsked(null)}>
          <MetricDefinitionText code={asked.code} heading={false} />
        </Dialog>
      )}
    </div>
  )
}
