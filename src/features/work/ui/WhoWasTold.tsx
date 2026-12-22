import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getCommSettings, getDeliveryActivity, muteSubject, unmuteSubject } from '../../../shared/api/inboxEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Bell, BellOff, Send } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { deliveryText } from '../logic/noticeSettings'
import { problemText } from '../logic/problemText'
import { QueryGate } from './WorkParts'

/** "Was this person told?" for one record (HUB-07), and muting it. Read only when asked for; never the message text. */
export function WhoWasTold({ subjectType, subjectId }: { subjectType: 'ACTION' | 'EXCEPTION'; subjectId: string }) {
  const [open, setOpen] = useState(false)
  return (
    <Card>
      <h3 className="chart__title">Notices</h3>
      <div className="work-actions">
        <Button icon={Send} variant="secondary" aria-expanded={open} onClick={() => setOpen(!open)}>Who was told</Button>
      </div>
      {open && <Told subjectType={subjectType} subjectId={subjectId} />}
    </Card>
  )
}

function Told({ subjectType, subjectId }: { subjectType: string; subjectId: string }) {
  const { owner } = useWorkspace()
  const activity = useQuery({ queryKey: queryKeys.work(owner, 'delivery', { id: subjectId }), queryFn: ({ signal }) => getDeliveryActivity(subjectType, subjectId, signal) })
  const settings = useQuery({ queryKey: queryKeys.work(owner, 'comm-settings'), queryFn: ({ signal }) => getCommSettings(signal) })
  const muted = !!settings.data?.data.mutes.some((m) => m.subjectId === subjectId)
  const toggle = useWorkMutation(() => (muted ? unmuteSubject(subjectType, subjectId) : muteSubject(subjectType, subjectId)))
  return (
    <>
      <QueryGate query={activity} label="who was told" />
      {activity.data && (activity.data.data.length === 0 ? <p className="muted">Nothing to show. You see the notices you raised; the map's managers see them all.</p> : (
        <ul>
          {activity.data.data.map((d, i) => <li key={i}><strong>{d.name}</strong>, {d.occurredAtUtc.slice(0, 10)}: {d.eventLabel}. {deliveryText(d)}</li>)}
        </ul>
      ))}
      {settings.data && (
        <div className="work-actions">
          <Button icon={muted ? Bell : BellOff} variant="secondary" disabled={toggle.isPending} onClick={() => toggle.mutate(undefined)}>{muted ? 'Unmute' : 'Mute notices about this'}</Button>
        </div>
      )}
      {toggle.isError && <Banner kind="danger" title="Not changed"><p>{problemText(toggle.error, 'the change')}</p></Banner>}
    </>
  )
}
