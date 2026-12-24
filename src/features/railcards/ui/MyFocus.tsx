import { useState } from 'react'
import { Check } from '../../../shared/ui/icons'
import { FOCUS } from '../domain/sample'
import { CardLink } from './CardLink'

/** The My Focus mock: the few things to do next, most pressing first. Done here is on screen only; the Work drawer completes the job. */
export default function MyFocus({ onOpen }: { onOpen: (drawer: 'work') => void }) {
  const [done, setDone] = useState<readonly string[]>([])
  const rows = FOCUS.filter((f) => !done.includes(f.id))
  return (
    <div className="rail-card__group">
      <p className="rail-card__note" role="status"><span className="rail-card__tag">Sample</span> <strong>{rows.length === 0 ? 'All done' : `${rows.length} to do next`}</strong></p>
      <ol className="rail-card__list" aria-label="To do next">
        {rows.map((f) => (
          <li key={f.id} className="rail-card__change">
            <span className="rail-card__item"><strong>{f.title}</strong><br />{f.where}<br />Due {f.due}</span>
            <button type="button" className="rail-card__done" aria-label={`Done: ${f.title}`} onClick={() => setDone([...done, f.id])}>
              <Check aria-hidden="true" />
            </button>
          </li>
        ))}
      </ol>
      <CardLink label="Open in Work" onClick={() => onOpen('work')} />
    </div>
  )
}
