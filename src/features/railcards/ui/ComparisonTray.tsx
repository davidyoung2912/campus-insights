import { useState } from 'react'
import { Plus, Trash2, X } from '../../../shared/ui/icons'
import { PAGE_PROPERTY, TRAY_START, type SampleProperty } from '../domain/sample'
import { CardLink } from './CardLink'

/** The Comparison Tray mock. The card only collects what to compare; the Compare drawer does the comparing. */
export default function ComparisonTray({ onOpen }: { onOpen: (drawer: 'compare') => void }) {
  const [tray, setTray] = useState<readonly SampleProperty[]>(TRAY_START)
  const added = tray.some((p) => p.id === PAGE_PROPERTY.id)
  return (
    <div className="rail-card__group">
      <p className="rail-card__note" role="status"><span className="rail-card__tag">Sample</span> <strong>{tray.length === 0 ? 'Nothing to compare yet' : `${tray.length} to compare`}</strong></p>
      <ul className="rail-card__list" aria-label="Comparison tray">
        {tray.map((p) => (
          <li key={p.id} className="rail-card__change">
            <span className="rail-card__item"><strong>{p.name}</strong><br />{p.note}</span>
            <button type="button" className="rail-card__done" aria-label={`Remove ${p.name}`} onClick={() => setTray(tray.filter((t) => t.id !== p.id))}>
              <X aria-hidden="true" />
            </button>
          </li>
        ))}
      </ul>
      <button type="button" className="rail-card__link rail-card__link--button" disabled={added} onClick={() => setTray([...tray, PAGE_PROPERTY])}>
        <Plus aria-hidden="true" className="btn__icon" />
        <span>Add {PAGE_PROPERTY.name}</span>
      </button>
      <button type="button" className="rail-card__link rail-card__link--button" disabled={tray.length === 0} onClick={() => setTray([])}>
        <Trash2 aria-hidden="true" className="btn__icon" />
        <span>Clear</span>
      </button>
      <CardLink label="Open in Compare" onClick={() => onOpen('compare')} />
    </div>
  )
}
