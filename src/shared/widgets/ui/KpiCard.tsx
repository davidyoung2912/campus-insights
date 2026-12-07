import { Link } from 'react-router'
import { ArrowDown, ArrowRight, ArrowUp, Minus } from '../../ui/icons'
import { changeDisplay, severityDisplay } from '../logic/favourability'
import { formatValue, formatVariance, isNumber, NOT_AVAILABLE } from '../logic/format'
import { trustForCertification } from '../logic/trust'
import { safeRoute } from '../logic/widgetModel'
import type { KpiCardData } from '../../api/types'
import { MetricDefinitionPopover } from './MetricDefinitionPopover'
import { TrustBadge } from './TrustBadge'

const ARROWS = { up: ArrowUp, down: ArrowDown, flat: ArrowRight, none: Minus } as const

/** One headline figure. A missing value reads "Not available" (never 0); the change shows direction and judgement in words and a symbol. */
export function KpiCard({ card, now }: { card: KpiCardData; now: number }) {
  const m = card.metric
  const hasValue = isNumber(m.value)
  const text = hasValue ? (m.displayValue || formatValue(m.value, m.unit)) : NOT_AVAILABLE
  const change = changeDisplay(m.trend, m.favorability)
  const Arrow = ARROWS[change.arrow]
  const sev = severityDisplay(card.severity)
  const trust = trustForCertification(m.certificationStatus)
  const route = safeRoute(m.drilldownRoute ?? card.route)
  return (
    <article className="kpi" aria-label={card.title}>
      <div className="kpi__top">
        <h3 className="kpi__title">{card.title}</h3>
        <MetricDefinitionPopover metric={m} now={now} />
      </div>
      <p className={`kpi__value${hasValue ? '' : ' kpi__value--na'}`}>{text}</p>
      {hasValue && isNumber(m.variance) && (
        <p className={`kpi__change kpi__change--${change.tone}`}>
          <Arrow aria-hidden="true" />
          <span>{formatVariance(m.variance, m.varianceUnit, m.unit)}</span>
          <span className="visually-hidden">, {change.words}</span>
          {m.comparisonLabel && <span className="kpi__vs"> vs {m.comparisonLabel}</span>}
        </p>
      )}
      {card.subtitle && <p className="kpi__sub">{card.subtitle}</p>}
      <div className="kpi__foot">
        {trust.rank > 0 && <TrustBadge certification={m.certificationStatus} />}
        {sev && <span className={`badge badge--${sev.tone}`}>{sev.label}</span>}
        {route && <Link className="kpi__link" to={route}>Details</Link>}
      </div>
    </article>
  )
}
