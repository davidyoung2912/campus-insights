import { useState } from 'react'
import { Link } from 'react-router'
import { portfolioMap, type MapItem } from '../logic/portfolioMap'
import { safeRoute } from '../logic/widgetModel'
import { useHighlight } from './useHighlight'

/**
 * Properties as hexagon tiles grouped by region, darker for a higher value. It is a tile map, not a geographic one: position carries no distance. Each tile is a link
 * (or a stop for the keyboard) whose name is its full sentence, tiles light up with the same property in other charts, and a missing value is an outline.
 */
export function PortfolioMap({ items, regionOf }: { items: readonly MapItem[]; regionOf: (item: MapItem) => string | undefined }) {
  const groups = portfolioMap(items, regionOf)
  const h = useHighlight([])
  const [read, setRead] = useState<string | null>(null)
  return (
    <div className="pmap">
      <div className="pmap__groups">
        {groups.map((g) => (
          <section key={g.region} className="pmap__group" aria-label={`${g.region}, ${g.hexes.length} ${g.hexes.length === 1 ? 'property' : 'properties'}`}>
            <h4 className="pmap__region">{g.region}</h4>
            <svg viewBox={`0 0 ${g.width} ${g.height}`} width={g.width} height={g.height} className="pmap__svg" role="group" aria-label={g.region}>
              {g.hexes.map((x) => {
                const to = safeRoute(x.route)
                const tile = (
                  <g className={h.cls(`pmap__tile${x.level === null ? ' pmap__tile--na' : ''}`, x.label)} style={{ ['--level' as string]: x.level ?? 0 }} onClick={() => setRead(x.text)} {...h.on(x.label)}>
                    <polygon points={x.points} className="pmap__hex" />
                    <text x={x.cx} y={x.cy} textAnchor="middle" dominantBaseline="central" className="pmap__value">{x.shown}</text>
                  </g>
                )
                return to ? <Link key={x.label} to={to} aria-label={x.text}>{tile}</Link> : <g key={x.label} tabIndex={0} role="img" aria-label={x.text} onFocus={() => setRead(x.text)}>{tile}</g>
              })}
            </svg>
          </section>
        ))}
      </div>
      <p className="pmap__read" aria-live="polite">{(h.hot ? groups.flatMap((g) => g.hexes).find((x) => x.label === h.hot)?.text : null) ?? read ?? 'Point at or focus a tile to read it.'}</p>
      <p className="muted pmap__key">Tiles are grouped by region, not placed on a map. Darker means a higher value; an outlined tile has no value.</p>
    </div>
  )
}
