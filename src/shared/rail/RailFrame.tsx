import type { ReactNode } from 'react'
import { Eye } from '../ui/icons'

/** The card at the foot of the left rail (wide screens only, by CSS): a coloured title bar over groups split by a line. The same in every app. */
export function RailFrame({ children }: { children: ReactNode }) {
  return (
    <section className="rail-card" aria-labelledby="rail-card-h">
      <div className="rail-card__head">
        <Eye aria-hidden="true" />
        <h2 id="rail-card-h">At a Glance</h2>
      </div>
      <div className="rail-card__body">{children}</div>
    </section>
  )
}
