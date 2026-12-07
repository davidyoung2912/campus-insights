import { useState } from 'react'
import { formatValue } from '../logic/format'
import { waterfall, type BridgeRowInput } from '../logic/waterfall'

const W = 640
const H = 240
const PAD = { left: 8, right: 8, top: 22, bottom: 44 }

/** A bridge as a waterfall. The SVG is decorative: the bridge table beside it carries every value as text. Increases and decreases differ by label sign and position, not colour alone. */
export function WaterfallChart({ rows }: { rows: BridgeRowInput[] }) {
  const w = waterfall(rows)
  const [hot, setHot] = useState<number | null>(null)
  if (!w) return null
  const span = w.max - w.min || 1
  const y = (v: number) => PAD.top + (H - PAD.top - PAD.bottom) * (1 - (v - w.min) / span)
  const band = (W - PAD.left - PAD.right) / w.bars.length
  const fill = { start: 'var(--primary)', end: 'var(--primary)', up: 'var(--success)', down: 'var(--danger)' } as const
  return (
    <svg viewBox={`0 0 ${W} ${H}`} className="waterfall" aria-hidden="true" focusable="false">
      <line x1={PAD.left} x2={W - PAD.right} y1={y(0)} y2={y(0)} stroke="var(--border)" />
      {w.bars.map((b, i) => {
        const x = PAD.left + band * i + band * 0.15
        const top = y(Math.max(b.from, b.to))
        const height = Math.max(2, Math.abs(y(b.from) - y(b.to)))
        const sign = b.kind === 'up' ? '+' : ''
        return (
          <g key={i} className={`waterfall__bar${hot === i ? ' is-hot' : ''}${hot !== null && hot !== i ? ' is-dim' : ''}`} style={{ ['--i' as string]: i }}
            onPointerEnter={(e) => { if (e.pointerType === 'mouse') setHot(i) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setHot(null) }} onClick={() => setHot(hot === i ? null : i)}>
            <title>{`${b.label}: ${sign}${formatValue(b.value, 'CURRENCY')}`}</title>
            <rect x={x - band * 0.15} y={PAD.top - 20} width={band} height={H - PAD.top - PAD.bottom + 20} fill="transparent" />
            <rect x={x} y={top} width={band * 0.7} height={height} rx="3" fill={fill[b.kind]} fillOpacity="0.9" className="waterfall__rect" />
            <text x={x + band * 0.35} y={top - 5} textAnchor="middle" className="waterfall__value">{sign}{formatValue(b.value, 'CURRENCY', { compact: true })}</text>
            <text x={x + band * 0.35} y={H - 26} textAnchor="middle" className="waterfall__label">{b.label.length > 14 ? `${b.label.slice(0, 13)}…` : b.label}</text>
          </g>
        )
      })}
    </svg>
  )
}
