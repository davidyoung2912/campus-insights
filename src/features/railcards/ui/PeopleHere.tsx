import { Eye, Pencil } from '../../../shared/ui/icons'
import { PEOPLE_HERE } from '../domain/sample'
import { CardLink } from './CardLink'

/** The People Here mock: who else has this open, and whether they are reading or writing. */
export default function PeopleHere({ onOpen }: { onOpen: (drawer: 'collaborate') => void }) {
  return (
    <div className="rail-card__group">
      <p className="rail-card__note"><span className="rail-card__tag">Sample</span> <strong>{PEOPLE_HERE.length} colleagues here</strong></p>
      <ul className="rail-card__list" aria-label="People">
        {PEOPLE_HERE.map((p) => {
          const Icon = p.editing ? Pencil : Eye
          return (
            <li key={p.name} className="rail-card__feed">
              <Icon aria-hidden="true" />
              <span>{p.name}<br />{p.where}</span>
              <strong>{p.editing ? 'Editing' : 'Viewing'}</strong>
            </li>
          )
        })}
      </ul>
      <CardLink label="Open in Collaborate" onClick={() => onOpen('collaborate')} />
    </div>
  )
}
