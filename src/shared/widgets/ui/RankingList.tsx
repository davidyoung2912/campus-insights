import { useState } from 'react'
import { Link } from 'react-router'
import { propertyIdFromRoute } from '../logic/chart'
import { MAP_MIN_ITEMS } from '../logic/portfolioMap'
import { useWorkspace } from '../../workspace/useWorkspace'
import { PortfolioMap } from './PortfolioMap'
import { useHighlight } from './useHighlight'
import { formatValue, NOT_AVAILABLE, isNumber } from '../logic/format'
import type { RankingItem } from '../logic/adapt'
import { safeRoute } from '../logic/widgetModel'
import { AskWinstonButton } from '../../winston/AskWinstonButton'
import { rowQuestion } from '../../winston/askQuestions'
import { List, LayoutGrid } from '../../ui/icons'
import { DigInLink } from '../../datascope/DigInLink'

/** An ordered list with a bar per item, scaled to the largest value. The rank is written as a number, not implied by position alone. */
export function RankingList({ title, items, headingLevel = 3, metricCode }: { title: string; items: readonly RankingItem[]; headingLevel?: 2 | 3; metricCode?: string }) {
  const top = Math.max(0, ...items.map((i) => (isNumber(i.value) ? Math.abs(i.value) : 0)))
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  const { filters, selection } = useWorkspace()
  const regionName = (route?: string) => {
    const id = route ? propertyIdFromRoute(route) : null
    const p = id ? filters?.properties.find((x) => x.propertyId.toLowerCase() === id) : undefined
    return p ? filters?.regions.find((r) => r.regionId === p.regionId)?.regionName : undefined
  }
  const placed = items.filter((i) => regionName(i.route) !== undefined).length
  const canMap = placed >= MAP_MIN_ITEMS && new Set(items.map((i) => i.unit)).size === 1
  const [view, setView] = useState<'list' | 'map'>('list')
  const h = useHighlight([])
  return (
    <section className="ranking">
      <div className="chart__head">
        <Heading className="chart__title">{title}</Heading>
        {metricCode && <DigInLink className="chart__dig" metricCode={metricCode} about={title} place={{ regionId: selection?.regionId, propertyId: selection?.propertyId }} />}
        {canMap && (
          <div className="chart__views" role="group" aria-label={`Show ${title} as`}>
            <button type="button" className="chip" aria-pressed={view === 'list'} onClick={() => setView('list')}><List aria-hidden="true" focusable="false" className="btn__icon" />List</button>
            <button type="button" className="chip" aria-pressed={view === 'map'} onClick={() => setView('map')}><LayoutGrid aria-hidden="true" focusable="false" className="btn__icon" />Tile Map</button>
          </div>
        )}
      </div>
      {canMap && view === 'map' ? <PortfolioMap items={items} regionOf={(i) => regionName(i.route)} /> : <ol className="ranking__list">
        {items.map((it, n) => {
          const route = safeRoute(it.route)
          return (
            <li key={`${n}-${it.label}`} className={h.cls('ranking__item', it.label)} {...h.on(it.label)}>
              <span className="ranking__rank">{n + 1}</span>
              <span className="ranking__body">
                <span className="ranking__head">
                  <span>
                    <span className="ranking__label">{route ? <Link to={route}>{it.label}</Link> : it.label}</span>
                    {it.note && <span className="muted"> {it.note}</span>}
                  </span>
                </span>
                <span className="ranking__track" aria-hidden="true"><span className="ranking__bar" style={{ width: `${isNumber(it.value) && top > 0 ? Math.max(2, (Math.abs(it.value) / top) * 100) : 0}%` }} /></span>
              </span>
              <span className="ranking__side">
                <span className="ranking__value">{isNumber(it.value) ? formatValue(it.value, it.unit) : NOT_AVAILABLE}</span>
                {route && <AskWinstonButton question={rowQuestion(route)} about={it.label} propertyId={propertyIdFromRoute(route) ?? undefined} label="Why?" />}
              </span>
            </li>
          )
        })}
      </ol>}
    </section>
  )
}
