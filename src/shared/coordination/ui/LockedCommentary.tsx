import { useQuery } from '@tanstack/react-query'
import { getCommentary } from '../../api/cycleEndpoints'
import { Card } from '../../ui/Card'
import { LinkButton } from '../../ui/Button'
import { StickyNote } from '../../ui/icons'

/** Last month's locked commentary, to read before a meeting (COM-04). Nothing is copied: these are the blocks themselves. */
export function LockedCommentary() {
  const query = useQuery({ queryKey: ['commentary', ''], queryFn: ({ signal }) => getCommentary(undefined, signal) })
  const places = (query.data?.data.places ?? []).map((p) => ({ ...p, slots: p.slots.filter((s) => s.status === 'LOCKED') })).filter((p) => p.slots.length > 0)
  if (!query.data) return null
  return (
    <Card labelledBy="locked-h">
      <h2 id="locked-h">Locked commentary for last month</h2>
      {places.length === 0 && <p className="muted">Nothing is locked yet.</p>}
      <ul className="plain">
        {places.flatMap((p) => p.slots.map((s) => (
          <li key={`${p.placeId}|${s.subjectCode}`}>
            <strong>{p.name}, {s.subjectLabel.toLowerCase()}.</strong> {s.what}{s.doing ? ` Doing: ${s.doing}` : ''}
          </li>
        )))}
      </ul>
      <LinkButton icon={StickyNote} variant="secondary" to="/work/commentary">Open commentary</LinkButton>
    </Card>
  )
}
