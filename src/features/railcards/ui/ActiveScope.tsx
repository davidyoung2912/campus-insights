import { useState } from 'react'
import { SlidersHorizontal } from '../../../shared/ui/icons'
import { SCOPE_PARTS, SCOPES } from '../domain/sample'
import { CardLink } from './CardLink'

/** The Active Scope mock. Changing the scope redraws this card only; the page and the context bar are untouched. */
export default function ActiveScope({ onOpen }: { onOpen: (drawer: 'explore') => void }) {
  const [id, setId] = useState(SCOPES[0].id)
  const [changing, setChanging] = useState(false)
  const scope = SCOPES.find((s) => s.id === id) ?? SCOPES[0]
  return (
    <div className="rail-card__group">
      <p className="rail-card__note" role="status"><span className="rail-card__tag">Sample</span> <strong>{scope.name}</strong></p>
      <dl className="rail-card__facts">
        <dt>Period</dt><dd>{scope.period}</dd>
        <dt>Properties</dt><dd>{scope.properties}</dd>
        <dt>Scenario</dt><dd>{scope.scenario}</dd>
      </dl>
      <p className="rail-card__note">Affects {SCOPE_PARTS} parts of this page. A sample: your page does not change.</p>
      <button type="button" className="rail-card__link rail-card__link--button" aria-expanded={changing} onClick={() => setChanging(!changing)}>
        <SlidersHorizontal aria-hidden="true" className="btn__icon" />
        <span>Change scope</span>
      </button>
      {changing && (
        <div className="rail-card__filter" role="group" aria-label="Sample scopes">
          {SCOPES.map((s) => (
            <button key={s.id} type="button" className="chip" aria-pressed={s.id === id} onClick={() => { setId(s.id); setChanging(false) }}>
              <SlidersHorizontal aria-hidden="true" className="btn__icon" />{s.name}
            </button>
          ))}
        </div>
      )}
      <CardLink label="Open in Explore" onClick={() => onOpen('explore')} />
    </div>
  )
}
