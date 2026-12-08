import type { KpiYardstick } from '../../api/types'
import { yardstickBadge } from '../logic/yardstick'

/** The standing in a word, then what it is measured against. */
export function YardstickLine({ yardstick, textless }: { yardstick: KpiYardstick; textless?: boolean }) {
  const badge = yardstickBadge(yardstick)
  return (
    <p className="yard">
      {badge && <span className={`badge badge--${badge.tone}`}>{badge.label}</span>}
      {!textless && <span className={badge ? undefined : 'muted'}>{yardstick.text}</span>}
    </p>
  )
}
