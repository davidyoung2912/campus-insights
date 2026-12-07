import { formatValue } from '../logic/format'
import { treemapTiles, tileFitsLabel } from '../logic/treemap'
import type { ChartSeriesInput } from '../logic/chart'

const W = 640
const H = 300
/** Series colours (theme tokens), repeated for further tiles. Tiles are told apart by their labels and the legend list, not by colour alone. */
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']

/** A treemap: area is the share of the whole. Loaded on demand (it pulls in d3-hierarchy, ADR-013). The legend list carries every value and share as text. */
export default function TreemapChart({ series, unit }: { series: ChartSeriesInput | undefined; unit: string }) {
  const tiles = treemapTiles(series, W, H)
  return (
    <div className="treemap">
      <svg viewBox={`0 0 ${W} ${H}`} className="treemap__svg" aria-hidden="true" focusable="false">
        {tiles.map((t, i) => (
          <g key={t.index} transform={`translate(${t.x},${t.y})`}>
            <rect width={t.width} height={t.height} rx="4" fill={COLOURS[i % 5]} fillOpacity="0.85" stroke="var(--bg)" strokeWidth="1" />
            {tileFitsLabel(t) && (
              <>
                <text x="8" y="18" className="treemap__label">{t.label.length > Math.floor(t.width / 7) ? `${t.label.slice(0, Math.max(3, Math.floor(t.width / 7) - 1))}…` : t.label}</text>
                {t.height >= 44 && <text x="8" y="36" className="treemap__value">{formatValue(t.value, unit, { compact: true })}</text>}
              </>
            )}
          </g>
        ))}
      </svg>
      <ul className="donut__legend">
        {tiles.map((t, i) => (
          <li key={t.index}>
            <svg width="14" height="14" aria-hidden="true"><rect width="14" height="14" rx="3" fill={COLOURS[i % 5]} /></svg>
            <span>{t.label}</span> <strong>{formatValue(t.value, unit)}</strong> <span className="muted">({formatValue(t.share, 'PERCENT')})</span>
          </li>
        ))}
      </ul>
    </div>
  )
}
