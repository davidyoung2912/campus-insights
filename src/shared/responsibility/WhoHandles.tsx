import { useState } from 'react'
import { Link } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { getWhoHandles } from '../api/endpoints'
import { queryKeys } from '../api/queryKeys'
import { saveProblem } from '../property/saveProblem'
import { ShareDialog } from '../share/ShareButton'
import { Banner } from '../ui/Banner'
import { Button } from '../ui/Button'
import { Dialog } from '../ui/Dialog'
import { Send, Users } from '../ui/icons'
import { useWorkspace } from '../workspace/useWorkspace'

/** Who answers for each duty at a property. "Ask" sends the person a link to where you are; it never sends figures. */
export function WhoHandlesButton({ propertyId, askRoute, dutyCode }: { propertyId: string; askRoute?: string; dutyCode?: string }) {
  const [open, setOpen] = useState(false)
  const [asking, setAsking] = useState<string | null>(null)
  return (
    <>
      <Button icon={Users} variant="secondary" onClick={() => setOpen(true)}>Who handles this</Button>
      {open && asking === null && <WhoDialog propertyId={propertyId} dutyCode={dutyCode} onAsk={askRoute ? setAsking : undefined} onClose={() => setOpen(false)} />}
      {asking !== null && askRoute && <ShareDialog route={askRoute} to={asking} onClose={() => { setAsking(null); setOpen(false) }} />}
    </>
  )
}

function WhoDialog({ propertyId, dutyCode, onAsk, onClose }: { propertyId: string; dutyCode?: string; onAsk?: (userId: string) => void; onClose: () => void }) {
  const { owner } = useWorkspace()
  const who = useQuery({ queryKey: queryKeys.work(owner, 'who-handles', { propertyId }), queryFn: ({ signal }) => getWhoHandles(propertyId, signal) })
  // The duty this page is about comes first.
  const rows = [...(who.data?.data ?? [])].sort((a, b) => Number(b.dutyCode === dutyCode) - Number(a.dutyCode === dutyCode))
  return (
    <Dialog title="Who handles this" subtext="The person answering for each duty here, and who stands in" icon={Users} onClose={onClose}>
      {who.isError && <Banner kind="danger" title="Could not load"><p>{saveProblem(who.error)}</p></Banner>}
      {who.isPending && <p className="muted">Loading…</p>}
      <section className="item-list">
        <ul>
          {rows.map((r) => (
            <li className="item item-row" key={r.dutyCode}>
              <div>
                <p className="item__title">{r.label}</p>
                <p className="item__meta">
                  {r.primary ? <span>{r.primary.displayName}</span> : <span className="badge badge--watch">Nobody named</span>}
                  {r.backup && <span className="muted">Backup: {r.backup.displayName}</span>}
                </p>
              </div>
              {onAsk && r.primary && <Button icon={Send} variant="secondary" aria-label={`Ask ${r.primary.displayName} about ${r.label}`} onClick={() => onAsk(r.primary!.userId)}>Ask</Button>}
            </li>
          ))}
        </ul>
      </section>
      <p><Link className="btn btn--secondary btn--small" to="/me/responsibilities" onClick={onClose}><Users aria-hidden="true" focusable="false" className="btn__icon" />See The Whole Map</Link></p>
    </Dialog>
  )
}
