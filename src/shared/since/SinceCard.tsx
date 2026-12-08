import { useEffect, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { queryKeys } from '../api/queryKeys'
import { getSince } from '../api/teamworkEndpoints'
import type { SinceItem } from '../api/types'
import { deviceStore } from '../data/deviceStorage'
import { Card } from '../ui/Card'
import { Mascot } from '../ui/Mascot'
import { useWorkspace } from '../workspace/useWorkspace'
import { lastVisitKey, nextVisit, sinceGroups } from './sinceModel'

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
  const { owner, user } = useWorkspace()
  const allowed = user?.permissions.includes('PORTFOLIO.READ') ?? false
  const key = lastVisitKey(owner.userId)
  const [visit] = useState(() => nextVisit(deviceStore()?.getItem(key) ?? null, new Date().toISOString()))
  useEffect(() => { deviceStore()?.setItem(key, JSON.stringify(visit)) }, [key, visit])
  const query = useQuery({ queryKey: queryKeys.team(owner, 'since', { since: visit.since ?? '' }), queryFn: ({ signal }) => getSince(visit.since, signal), enabled: allowed })
  const data = query.data?.data
  if (!data) return null
  const groups = visit.since ? sinceGroups(data) : []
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
