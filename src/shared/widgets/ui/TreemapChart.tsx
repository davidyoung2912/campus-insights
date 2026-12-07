import { useState } from 'react'
import { isMarked, type Mark } from '../logic/chartInsight'
import { formatValue } from '../logic/format'
import { treemapTiles, tileFitsLabel } from '../logic/treemap'
import { tickName, wrapTick, type ChartSeriesInput } from '../logic/chart'

/** Label type is large because the treemap is scaled down to fit a phone: about 16px here reads as roughly 11px on a 360px screen. */
const LABEL_CHAR = 9.5
const LINE = 20
const W = 640
const H = 300
/** Series colours (theme tokens), repeated for further tiles. Tiles are told apart by their labels and the legend list, not by colour alone. */
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']

/** A treemap: area is the share of the whole. Loaded on demand (it pulls in d3-hierarchy, ADR-013). The legend list carries every value and share as text. */
export default function TreemapChart({ series, unit, marks }: { series: ChartSeriesInput | undefined; unit: string; marks: readonly Mark[] }) {
  const tiles = treemapTiles(series, W, H)
  const [hot, setHot] = useState<number | null>(null)
  const cls = (base: string, label: string, i: number) => `${base} spot-able${marks.length > 0 && isMarked(marks, label) ? ' is-spot' : ''}${hot === i ? ' is-hot' : ''}`
  return (
    <div className="treemap">
      <svg viewBox={`0 0 ${W} ${H}`} className="treemap__svg" aria-hidden="true" focusable="false">
        {tiles.map((t, i) => (
          <g key={t.index} transform={`translate(${t.x},${t.y})`}>
            <g className={cls('treemap__tile', t.label, i)} onPointerEnter={(e) => { if (e.pointerType === 'mouse') setHot(i) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setHot(null) }} onClick={() => setHot(hot === i ? null : i)}>
            <rect width={t.width} height={t.height} rx="4" fill={COLOURS[i % 5]} fillOpacity="0.85" stroke="var(--bg)" strokeWidth="1" />
            {tileFitsLabel(t) && (() => {
              const lines = wrapTick(tickName(t.label), Math.floor((t.width - 16) / LABEL_CHAR), t.height >= 76 ? 2 : 1)
              const valueY = 24 + lines.length * LINE
              return (
                <>
                  {lines.map((l, k) => <text key={k} x="9" y={22 + k * LINE} className="treemap__label">{l}</text>)}
                  {t.height >= valueY + 12 && <text x="9" y={valueY} className="treemap__value">{formatValue(t.value, unit, { compact: true })}</text>}
                </>
              )
            })()}
            </g>
          </g>
        ))}
      </svg>
      <ul className="donut__legend">
        {tiles.map((t, i) => (
          <li key={t.index} className={cls('donut__item', t.label, i)} onPointerEnter={(e) => { if (e.pointerType === 'mouse') setHot(i) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setHot(null) }}>
            <svg width="14" height="14" aria-hidden="true"><rect width="14" height="14" rx="3" fill={COLOURS[i % 5]} /></svg>
            <span>{t.label}</span> <strong>{formatValue(t.value, unit)}</strong> <span className="muted">({formatValue(t.share, 'PERCENT')})</span>
          </li>
        ))}
      </ul>
    </div>
  )
}
