import { Link } from 'react-router'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { Bell } from '../../../shared/ui/icons'
import { waitingLine } from '../domain/touchpointView'
import { useTouchpointSummary } from '../hooks/useTouchpoints'
import { TouchpointRow } from './TouchpointRow'

/** Home's "Needs you": the few things that wait on the resident, soonest first, with a way to the full list. Counts and order come from the server. */
export function NeedsYou() {
  const summary = useTouchpointSummary()
  if (!summary.data) return null
  const { needsYou, top } = summary.data
  return (
    <Card labelledBy="lv-needs-h">
      <h2 id="lv-needs-h">Needs you</h2>
      {needsYou === 0 ? (
        <div className="living-hello"><Companion pose="thumbs-up" size={80} /><p>{waitingLine(0)} Enjoy the day.</p></div>
      ) : (
        <>
          <p role="status">{waitingLine(needsYou)}</p>
          <ul className="living-updates">{top.map((i) => <TouchpointRow key={i.id} item={i} />)}</ul>
        </>
      )}
      <p className="row">
        <LinkButton icon={Bell} to={needsYou > 0 ? '/living/updates' : '/living/updates?view=all'} variant="secondary">{needsYou > 3 ? `See all ${needsYou}` : 'All updates'}</LinkButton>
        {needsYou > 0 && <Link to="/living/updates?view=all" className="muted">Including finished ones</Link>}
      </p>
    </Card>
  )
}
