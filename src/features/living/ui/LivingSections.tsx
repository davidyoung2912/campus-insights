import { Link } from 'react-router'
import { Card } from '../../../shared/ui/Card'
import { ListChecks } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { allSections } from '../domain/livingNav'
import { useLiving } from '../hooks/livingContext'

const STATUS = { LIVE: null, PREVIEW: { badge: 'info', label: 'Preview' }, PLANNED: { badge: 'neutral', label: 'Planned' } } as const

/** Every page the resident may open, grouped by where it lives, so nothing is ever out of reach. */
export default function LivingSections() {
  const { me } = useLiving()
  if (!me) return null
  return (
    <>
      <PageHeader title="All sections" subtext={`Every page in the ${me.stage.label} phase`} icon={ListChecks} back />
      <div className="page">
        {allSections(me).map((g, i) => (
          <Card key={g.label} labelledBy={`lv-sect-${i}`}>
            <h2 id={`lv-sect-${i}`}>{g.label}</h2>
            <ul className="living-sections">
              {g.items.map((it) => {
                const s = STATUS[it.status]
                return <li key={it.route}><Link to={it.route}>{it.label}</Link>{s && <span className={`badge badge--${s.badge}`}>{s.label}</span>}</li>
              })}
            </ul>
          </Card>
        ))}
      </div>
    </>
  )
}
