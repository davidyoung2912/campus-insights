import { useState } from 'react'
import { Check, FileText, List, Radar } from '../../../shared/ui/icons'
import { CHANGED_SINCE, CHANGES } from '../domain/sample'

/** The Recently Changed mock. The card only summarizes: a change opens the drawer that completes it, a finding in Signals and a routine update in Context. */
export default function RecentlyChanged({ onOpen }: { onOpen: (drawer: 'signals' | 'context') => void }) {
  const [findings, setFindings] = useState(false)
  const [reviewed, setReviewed] = useState<readonly string[]>([])
  const rows = CHANGES.filter((c) => (!findings || c.finding) && !reviewed.includes(c.id))
  return (
    <div className="rail-card__group">
      <p className="rail-card__note"><span className="rail-card__tag">Sample</span> {CHANGED_SINCE}</p>
      <div className="rail-card__filter">
        <button type="button" className="chip" aria-pressed={!findings} onClick={() => setFindings(false)}><List aria-hidden="true" className="btn__icon" />All</button>
        <button type="button" className="chip" aria-pressed={findings} onClick={() => setFindings(true)}><Radar aria-hidden="true" className="btn__icon" />Findings</button>
      </div>
      {rows.length === 0 && <p className="rail-card__note" role="status">All reviewed.</p>}
      <ul className="rail-card__list" aria-label="Changes">
        {rows.map((c) => {
          const Icon = c.finding ? Radar : FileText
          return (
            <li key={c.id} className={c.finding ? 'rail-card__change rail-card__change--finding' : 'rail-card__change'}>
              <button type="button" className="rail-card__link rail-card__link--button" onClick={() => onOpen(c.finding ? 'signals' : 'context')}>
                <Icon aria-hidden="true" className="btn__icon" />
                <span>
                  {c.finding && <em>Mycroft finding: </em>}<strong>{c.title}</strong><br />
                  {c.where} · {c.who} · {c.when}
                </span>
              </button>
              <button type="button" className="rail-card__done" aria-label={`Mark reviewed: ${c.title}`} onClick={() => setReviewed([...reviewed, c.id])}>
                <Check aria-hidden="true" />
              </button>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
