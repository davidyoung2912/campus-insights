import { formatValue } from '../logic/format'
import { waterfall, type BridgeRowInput } from '../logic/waterfall'

/**
 * A bridge as a waterfall on its side: one row per step, so every account category keeps its whole name however many there are and however narrow the page.
 * The picture is decorative: the bridge table beside it carries every value as text. Increases and decreases differ by sign and direction, not colour alone.
 */
export function WaterfallChart({ rows }: { rows: BridgeRowInput[] }) {
  const w = waterfall(rows)
  if (!w) return null
  const span = w.max - w.min || 1
  const at = (v: number) => ((v - w.min) / span) * 100
  return (
    <ol className="waterfall" aria-hidden="true">
      {w.bars.map((b, i) => {
        const sign = b.kind === 'up' ? '+' : ''
        return (
          <li key={i} className={`waterfall__row waterfall__row--${b.kind}`} style={{ ['--i' as string]: i }} title={`${b.label}: ${sign}${formatValue(b.value, 'CURRENCY')}`}>
            <span className="waterfall__label">{b.label}</span>
            <span className="waterfall__track">
              <span className="waterfall__rect" style={{ left: `${at(Math.min(b.from, b.to))}%`, width: `${(Math.abs(b.to - b.from) / span) * 100}%` }} />
            </span>
            <span className="waterfall__value">{sign}{formatValue(b.value, 'CURRENCY', { compact: true })}</span>
          </li>
        )
      })}
    </ol>
  )
}
