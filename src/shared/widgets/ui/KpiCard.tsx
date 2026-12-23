import { Link, useParams } from 'react-router'
import { AskFigureButton } from '../../ask/AskFigure'
import { DigInLink } from '../../datascope/DigInLink'
import { useOptionalWorkspace } from '../../workspace/useWorkspace'
import { ArrowDown, ArrowRight, ArrowUp, Minus } from '../../ui/icons'
import { changeDisplay, severityDisplay } from '../logic/favourability'
import { sparkline } from '../logic/sparkline'
import { kpiBullet } from '../logic/kpiBullet'
import { formatValue, formatVariance, isNumber, NOT_AVAILABLE } from '../logic/format'
import { trustForCertification } from '../logic/trust'
import { safeRoute } from '../logic/widgetModel'
import { propertyIdFromRoute } from '../logic/chart'
import type { KpiCardData } from '../../api/types'
import { AskWinstonButton } from '../../winston/AskWinstonButton'
import { definitionQuestion } from '../../winston/askQuestions'
import { kpiRoute } from '../logic/yardstick'
import { MetricDefinitionPopover } from './MetricDefinitionPopover'
import { TrustBadge } from './TrustBadge'
import { YardstickLine } from './YardstickLine'

const ARROWS = { up: ArrowUp, down: ArrowDown, flat: ArrowRight, none: Minus } as const

/** One headline figure. A missing value reads "Not available" (never 0); the change shows direction and judgement in words and a symbol. */
export function KpiCard({ card, now }: { card: KpiCardData; now: number }) {
  const m = card.metric
  // A question is asked about one property's figure: a portfolio figure differs by who is looking.
  const params = useParams()
  const workspace = useOptionalWorkspace()
  const propertyId = params.propertyId ?? workspace?.selection?.propertyId
  const hasValue = isNumber(m.value)
  const text = hasValue ? (m.displayValue || formatValue(m.value, m.unit)) : NOT_AVAILABLE
  const change = changeDisplay(m.trend, m.favorability)
  const Arrow = ARROWS[change.arrow]
  const sev = severityDisplay(card.severity)
  const trust = trustForCertification(m.certificationStatus)
  const route = safeRoute(m.drilldownRoute ?? card.route)
  const bullet = hasValue ? kpiBullet(m) : null
  const spark = card.spark ? sparkline(card.spark.values, 96, 24) : null
  const yard = m.yardstick
  // The change line already says "vs budget" or "vs last year" with the amount, so those add only the standing to it.
  const onChangeLine = hasValue && isNumber(m.variance) && (yard?.sourceCode === 'BUDGET' || yard?.sourceCode === 'PRIOR_YEAR')
  return (
    <article className="kpi" aria-label={card.title}>
      <div className="kpi__top">
        <h3 className="kpi__title"><Link to={kpiRoute(m.code)}>{card.title}</Link></h3>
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
      {yard && hasValue && <YardstickLine yardstick={yard} textless={onChangeLine} />}
      {bullet && (
        <>
          <svg className="kpi__bullet" viewBox="0 0 100 10" preserveAspectRatio="none" aria-hidden="true" focusable="false">
            <rect x="0" y="0" width="100" height="10" className="kpi__bullet-track" />
            <rect x="0" y="3" width={bullet.valueAt * 100} height="4" className="kpi__bullet-bar" />
            {bullet.priorAt !== null && <rect x={bullet.priorAt * 100 - 0.5} y="1.5" width="1" height="7" className="kpi__bullet-prior" />}
            {bullet.targetAt !== null && <rect x={bullet.targetAt * 100 - 0.5} y="0.5" width="1" height="9" className="kpi__bullet-target" />}
          </svg>
          <span className="visually-hidden">{bullet.text}</span>
        </>
      )}
      {spark && card.spark && (
        <>
          <svg className="kpi__spark" viewBox="0 0 96 24" aria-hidden="true" focusable="false">
            <path d={spark.path} fill="none" stroke="var(--primary)" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />
            {spark.last && <circle cx={spark.last.x} cy={spark.last.y} r="2.5" fill="var(--primary)" />}
          </svg>
          <span className="visually-hidden">Trend over {spark.points} points, {card.spark.from} to {card.spark.to}: from {formatValue(spark.first, m.unit)} to {formatValue(spark.latest, m.unit)}.</span>
        </>
      )}
      {card.subtitle && <p className="kpi__sub">{card.subtitle}</p>}
      <div className="kpi__foot">
        {trust.rank > 0 && <TrustBadge certification={m.certificationStatus} />}
        {sev && <span className={`badge badge--${sev.tone}`}>{sev.label}</span>}
        <AskWinstonButton question={definitionQuestion(card.title, m.code)} about={card.title} label="Explain" />
        {workspace && propertyId && /^[A-Z]{2,4}-\d{3}$/.test(m.code) && <AskFigureButton anchor={{ propertyId, anchorKind: 'METRIC', anchorCode: m.code, label: card.title }} />}
        {workspace && hasValue && <DigInLink className="kpi__dig" metricCode={m.code} about={card.title} place={{ regionId: workspace.selection?.regionId, propertyId: propertyIdFromRoute(route ?? '') ?? propertyId }} />}
        {route && <Link className="kpi__link" to={route}>Details</Link>}
      </div>
    </article>
  )
}
