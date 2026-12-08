import { Link } from 'react-router'
import { portfolioMap, type MapItem } from '../logic/portfolioMap'
import { safeRoute } from '../logic/widgetModel'
import { useHighlight } from './useHighlight'

/**
 * Properties as named tiles grouped by region, darker for a higher value. It is a tile map, not a geographic one: position carries no distance. Each tile with a page is a link,
 * tiles light up with the same property in other charts, and a missing value is a dashed outline.
 */
export function PortfolioMap({ items, regionOf }: { items: readonly MapItem[]; regionOf: (item: MapItem) => string | undefined }) {
  const groups = portfolioMap(items, regionOf)
  const h = useHighlight([])
  return (
    <div className="pmap">
      <div className="pmap__groups">
        {groups.map((g) => (
          <section key={g.region} className="pmap__group" aria-label={`${g.region}, ${g.tiles.length} ${g.tiles.length === 1 ? 'property' : 'properties'}`}>
            <h4 className="pmap__region">{g.region}</h4>
            <ul className="pmap__tiles">
              {g.tiles.map((t) => {
                const to = safeRoute(t.route)
                const body = (
                  <>
                    <span className="pmap__name">{t.label}</span>{' '}
                    <span className="pmap__value">{t.shown}</span>
                  </>
                )
                const cls = h.cls(`pmap__tile${t.level === null ? ' pmap__tile--na' : ''}`, t.label)
                const shade = { ['--level' as string]: t.level ?? 0 }
                return (
                  <li key={t.label} {...h.on(t.label)}>
                    {to ? <Link to={to} className={cls} style={shade} title={t.text}>{body}</Link> : <span className={cls} style={shade} title={t.text}>{body}</span>}
                  </li>
                )
              })}
            </ul>
          </section>
        ))}
      </div>
      <p className="muted pmap__key">Grouped by region, not placed on a map. Darker means a higher value; a dashed tile has no value.</p>
    </div>
  )
}
