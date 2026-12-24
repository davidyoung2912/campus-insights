import { Link } from 'react-router'
import type { SinceItem } from '../api/types'
import { Card } from '../ui/Card'
import { Mascot } from '../ui/Mascot'
import { sinceGroups } from './sinceModel'
import { useSince } from './useSince'

const Items = ({ items }: { items: readonly SinceItem[] }) => (
  <ul className="plain">
    {items.map((i) => (
      <li key={`${i.route ?? ''}${i.title}`}>
        {i.route ? <Link to={i.route}>{i.title}</Link> : i.title}
        {i.detail && <span className="muted"> {i.detail}</span>}
      </li>
    ))}
  </ul>
)

/** What changed since you were last here, and wins: completed actions whose measure really did improve. Nothing to say shows nothing. */
export function SinceCard() {
  const { data, since } = useSince()
  if (!data) return null
  const groups = since ? sinceGroups(data) : []
  return (
    <>
      {data.wins.length > 0 && (
        <Card labelledBy="wins-h">
          <div className="win">
            <Mascot pose="celebration" size={72} />
            <h2 id="wins-h">Wins</h2>
          </div>
          <Items items={data.wins} />
        </Card>
      )}
      {groups.length > 0 && (
        <Card>
          <details>
            <summary>Since your last visit: {groups.map((g) => `${g.items.length} ${g.title.toLowerCase()}`).join(', ')}</summary>
            {groups.map((g) => (
              <section key={g.key}>
                <h3>{g.title}</h3>
                <Items items={g.items} />
              </section>
            ))}
          </details>
        </Card>
      )}
    </>
  )
}
