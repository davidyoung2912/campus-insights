import { Link } from 'react-router'
import { useRequests } from '../hooks/useDaily'
import { useLiving } from '../hooks/livingContext'
import { useTouchpointList } from '../hooks/useTouchpoints'
import { searchRecords } from '../domain/recordSearch'

/** Under the page results in Search: the resident's own updates and repairs that match. Reads only their own record, and only while Search is open. */
export function LivingRecordSearch({ query, onClose }: { query: string; onClose: () => void }) {
  const { me } = useLiving()
  const updates = useTouchpointList('', 'all').data?.items ?? []
  const requests = useRequests().data?.items ?? []
  const track = me?.tabs.flatMap((t) => t.pages).find((p) => p.key === 'track')?.route
  const found = searchRecords(query, updates, requests, track)
  if (found.length === 0) return null
  return (
    <section aria-label="Your own items">
      <h3>Your own items</h3>
      <ul className="stack">
        {found.map((t) => (
          <li key={t.id}>
            <Link to={t.route!} onClick={onClose}><strong>{t.title}</strong></Link>
            <p className="muted">{t.text.length > 140 ? `${t.text.slice(0, 137)}...` : t.text}</p>
          </li>
        ))}
      </ul>
    </section>
  )
}
