import { Link } from 'react-router'
import { useRequests } from '../hooks/useDaily'
import { useLiving } from '../hooks/livingContext'
import { useTouchpointList } from '../hooks/useTouchpoints'
import { findQuestions } from '../domain/questions'
import { searchRecords } from '../domain/recordSearch'

/** Under the page results in Search: common questions, and the resident's own updates and repairs that match. Reads only their own record, and only while Search is open. */
export function LivingRecordSearch({ query, onClose }: { query: string; onClose: () => void }) {
  const { me } = useLiving()
  const updates = useTouchpointList('', 'all').data?.items ?? []
  const requests = useRequests().data?.items ?? []
  const track = me?.tabs.flatMap((t) => t.pages).find((p) => p.key === 'track')?.route
  const found = searchRecords(query, updates, requests, track)
  const questions = findQuestions(query, me?.tabs.flatMap((t) => t.pages) ?? [])
  return (
    <>
    {questions.length > 0 && (
      <section aria-label="Common questions">
        <h3>Common questions</h3>
        <ul className="stack">
          {questions.map((q) => (
            <li key={q.id}>
              {q.route ? <Link to={q.route} onClick={onClose}><strong>{q.title}</strong></Link> : <strong>{q.title}</strong>}
              <p className="muted">{q.text}</p>
            </li>
          ))}
        </ul>
      </section>
    )}
    {found.length > 0 && (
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
    )}
    </>
  )
}
