import { useEffect, useId } from 'react'
import { Link } from 'react-router'
import type { KpiCardData } from '../../api/types'
import { pageFigures } from '../../tools/pageFigures'
import { ListChecks } from '../../ui/icons'
import { useWorkspace } from '../../workspace/useWorkspace'
import { formatValue, isNumber, NOT_AVAILABLE } from '../logic/format'
import { sparkline } from '../logic/sparkline'
import { kpiRoute, ownerName, standingSummary, worstFirst } from '../logic/yardstick'
import { YardstickLine } from './YardstickLine'

/** The person's measures and where each stands, worst first. Each opens its own page; one that needs work can start an action. */
export function Scorecard({ cards, title = 'My scorecard' }: { cards: readonly KpiCardData[]; title?: string }) {
  const { user } = useWorkspace()
  const canAct = user?.permissions.includes('ACTIONS.WRITE') ?? false
  const heading = useId()
  // The tool drawer reads the figures that are on screen.
  useEffect(() => pageFigures.report({ cards }), [cards])
  if (cards.length === 0) return null
  return (
    <section className="scorecard" aria-labelledby={heading}>
      <div className="scorecard__head">
        <h2 id={heading}>{title}</h2>
        <p className="muted">{standingSummary(cards)}</p>
      </div>
      <ul>
        {worstFirst(cards).map((c) => {
          const m = c.metric
          const spark = c.spark ? sparkline(c.spark.values, 96, 24) : null
          const owner = ownerName(m.ownerRoleCode)
          const needsWork = m.yardstick?.statusCode === 'BEHIND' || m.yardstick?.statusCode === 'WATCH'
          return (
            <li key={c.key} className="scorecard__row">
              <div className="scorecard__name">
                <Link to={kpiRoute(m.code)}>{c.title}</Link>
                {owner && <span className="muted">Owner: {owner}</span>}
              </div>
              <p className="scorecard__value">{isNumber(m.value) ? m.displayValue || formatValue(m.value, m.unit) : NOT_AVAILABLE}</p>
              <div className="scorecard__stand">
                {m.yardstick && <YardstickLine yardstick={m.yardstick} />}
                {spark && c.spark && (
                  <>
                    <svg className="kpi__spark" viewBox="0 0 96 24" aria-hidden="true" focusable="false">
                      <path d={spark.path} fill="none" stroke="var(--primary)" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />
                    </svg>
                    <span className="visually-hidden">Trend from {formatValue(spark.first, m.unit)} to {formatValue(spark.latest, m.unit)}.</span>
                  </>
                )}
              </div>
              <div className="scorecard__act">
                {canAct && needsWork && (
                  <Link className="chip" to="/work" state={{ draftAction: `Improve ${c.title}`.slice(0, 200) }} aria-label={`Create an action for ${c.title}`}><ListChecks aria-hidden="true" /> Create action</Link>
                )}
              </div>
            </li>
          )
        })}
      </ul>
    </section>
  )
}
