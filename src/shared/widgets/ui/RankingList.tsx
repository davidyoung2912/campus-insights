import { Link } from 'react-router'
import { formatValue, NOT_AVAILABLE, isNumber } from '../logic/format'
import type { RankingItem } from '../logic/adapt'
import { safeRoute } from '../logic/widgetModel'

/** An ordered list with a bar per item, scaled to the largest value. The rank is written as a number, not implied by position alone. */
export function RankingList({ title, items, headingLevel = 3 }: { title: string; items: readonly RankingItem[]; headingLevel?: 2 | 3 }) {
  const top = Math.max(0, ...items.map((i) => (isNumber(i.value) ? Math.abs(i.value) : 0)))
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  return (
    <section className="ranking">
      <Heading className="chart__title">{title}</Heading>
      <ol className="ranking__list">
        {items.map((it, n) => {
          const route = safeRoute(it.route)
          return (
            <li key={`${n}-${it.label}`} className="ranking__item">
              <span className="ranking__rank">{n + 1}</span>
              <span className="ranking__body">
                <span className="ranking__label">{route ? <Link to={route}>{it.label}</Link> : it.label}</span>
                {it.note && <span className="muted"> {it.note}</span>}
                <span className="ranking__track" aria-hidden="true"><span className="ranking__bar" style={{ width: `${isNumber(it.value) && top > 0 ? Math.max(2, (Math.abs(it.value) / top) * 100) : 0}%` }} /></span>
              </span>
              <span className="ranking__value">{isNumber(it.value) ? formatValue(it.value, it.unit) : NOT_AVAILABLE}</span>
            </li>
          )
        })}
      </ol>
    </section>
  )
}
