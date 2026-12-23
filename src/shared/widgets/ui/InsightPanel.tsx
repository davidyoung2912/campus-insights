import { Button } from '../../ui/Button'
import { Link } from 'react-router'
import { ArrowRight, Telescope, Eye, X } from '../../ui/icons'
import { Mascot } from '../../ui/Mascot'
import type { ReactNode } from 'react'
import type { Insight } from '../logic/chartInsight'

/**
 * What stands out in the chart as drawn: the lead observation, how many more there are, and a Show Me button that steps through them, highlighting
 * what each one is about in the chart. The active observation is a polite live region so a screen reader hears each step.
 */
export function InsightPanel({ insights, spot, fallback, detail, dig, about, onShow, onNext, onClear }: { insights: readonly Insight[]; spot: number | null; fallback?: string; detail?: ReactNode; /** The DataScope address of the chart's figure, where there is one. */ dig?: string | null; about?: string; onShow: () => void; onNext: () => void; onClear: () => void }) {
  const more = insights.length - 1
  return (
    <div className="chart__hint">
      <Mascot pose="graphs" size={64} className="chart__hint-icon" />
      <div className="chart__hint-body">
        {insights.length > 0 && (spot === null ? (
          <>
            <p className="chart__insight">{insights[0].text}</p>
            {more > 0 && <p className="muted chart__insight-more">{more === 1 ? 'One more thing stands out.' : `${more} more things stand out.`}</p>}
          </>
        ) : (
          <p className="chart__insight" role="status" aria-live="polite">
            {insights[spot].text} <small className="muted">Insight {spot + 1} of {insights.length}</small>
          </p>
        ))}
        {spot !== null && detail}
        {insights.length > 0 && (
          <div className="chart__hint-actions">
            {spot === null
              ? <Button variant="secondary" icon={Eye} className="chart__show" onClick={onShow}>Show me</Button>
              : (
                <>
                  <Button variant="secondary" icon={ArrowRight} className="chart__show" onClick={onNext}>{insights.length > 1 ? (spot + 1 < insights.length ? 'Next' : 'Start again') : 'Show me'}</Button>
                  <Button variant="tertiary" icon={X} onClick={onClear}>Clear</Button>
                </>
              )}
            {dig && <Link className="chip chip--dig chart__hint-dig" to={dig}><Telescope aria-hidden="true" focusable="false" className="btn__icon" />Break Down<span className="visually-hidden"> {about}</span></Link>}
          </div>
        )}
        {fallback && <span className={insights.length > 0 ? 'muted' : undefined}>{fallback}</span>}
      </div>
    </div>
  )
}
