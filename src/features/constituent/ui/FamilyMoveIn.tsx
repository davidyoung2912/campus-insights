import { Link } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { FamilyChecklistItemData, FamilyNoticeData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Bell, CircleCheck, ListChecks, TriangleAlert } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { ARRIVAL_FLOW, ARRIVAL_FLOW_LINE, checklistRingPicture, checklistRowId, noticeRowId, noticeTimelinePicture } from '../domain/familyGuarantorPictures'
import { checklistSummary, emptyArrivalText, noticeSummary } from '../domain/familyMoveIn'
import { formatDay } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { useFamilyChecklistDone, useFamilyConnect, useFamilyMoveIn } from '../hooks/useFamilyMoveIn'
import { ConnectRelayView } from '../../../shared/connect/ConnectRelayView'

function useMoveInView() {
  const { me, app } = useConstituent()
  const relationshipId = me?.relationship.id
  return { appId: app.id, query: useFamilyMoveIn(relationshipId), done: useFamilyChecklistDone(relationshipId) }
}

function Loading({ query }: { query: ReturnType<typeof useFamilyMoveIn> }) {
  if (query.isPending) return <Skeleton height="8rem" />
  return (
    <Banner kind="warning" title="Move-in information could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
      <p>{isApiError(query.error) && query.error.code === 'forbidden' ? query.error.message : 'The server could not be reached. Nothing was changed.'}</p>
    </Banner>
  )
}

function NoticeItem({ n }: { n: FamilyNoticeData }) {
  const emergency = n.kind === 'EMERGENCY'
  return (
    <li id={noticeRowId(n.id)} className="family-task">
      <div>
        <strong>{emergency && <TriangleAlert className="btn__icon" aria-hidden="true" />} {n.title}</strong>
        <p>{n.body}</p>
      </div>
      <div className="family-task__when">
        <span className={`family-badge family-badge--${emergency ? 'bad' : 'neutral'}`}>{n.kindTitle}</span>
        <span>Posted {formatDay(n.postedUtc.slice(0, 10))}</span>
      </div>
    </li>
  )
}

/** Where to go, where to park and how to unload, from the property's own notices, and the appointment note. */
export function FamilyArrivalPage() {
  const { query } = useMoveInView()
  const ask = useHelpAboutPictures()
  if (!query.data) return <Loading query={query} />
  const d = query.data.data
  const empty = emptyArrivalText(d)
  return (
    <>
    {d.showArrival && <Picture id="family-arrival-flow" data={ARRIVAL_FLOW} points={[{ markId: 'arrive', text: ARRIVAL_FLOW_LINE }]} onAsk={ask} />}
    {!empty && <Picture id="family-arrival-notices" data={noticeTimelinePicture(d.arrival)} points={[]} onAsk={ask} />}
    <Card labelledBy="family-arrival-h">
      <h2 id="family-arrival-h">Arrival, parking and loading</h2>
      {d.propertyName && <p className="muted">Instructions from the property team at {d.propertyName}, as of {formatDay(d.asOfDate)}.</p>}
      {empty ? <p>{empty}</p> : <ul className="family-tasks">{d.arrival.map((n) => <NoticeItem key={n.id} n={n} />)}</ul>}
      <p className="muted">{d.appointmentNote}</p>
      <p className="muted">{d.contact}</p>
    </Card>
    </>
  )
}

function ChecklistRow({ item, busy, onDone }: { item: FamilyChecklistItemData; busy: boolean; onDone: () => void }) {
  const done = item.status === 'DONE'
  return (
    <li id={checklistRowId(item.code)} className="family-task">
      <div>
        <strong>{item.title}</strong>
        <p className="muted">{item.explanation}</p>
      </div>
      <div className="family-task__when">
        <span className={`family-badge family-badge--${done ? 'good' : 'neutral'}`}>{done ? 'Done' : 'To do'}</span>
        {done && item.doneAtUtc && <span>Done {formatDay(item.doneAtUtc.slice(0, 10))}</span>}
        {item.canComplete && <Button icon={CircleCheck} disabled={busy} onClick={onDone}>Mark done</Button>}
      </div>
    </li>
  )
}

/** The guarantor's own move-in items. Only a guarantor may tick one; nobody ticks it for them. */
export function FamilyChecklistPage() {
  const { query, done } = useMoveInView()
  const ask = useHelpAboutPictures()
  if (!query.data) return <Loading query={query} />
  const d = query.data.data
  const message = done.isError ? (isApiError(done.error) ? done.error.message : 'That did not work and nothing was changed. Try again.') : ''
  return (
    <>
    {d.showChecklist && <Picture id="family-checklist" data={checklistRingPicture(d.checklist)} points={[]} onAsk={ask} />}
    <Card labelledBy="family-checklist-h">
      <h2 id="family-checklist-h">Your move-in checklist</h2>
      {!d.showChecklist ? <p>The checklist is not part of your relationship.</p> : (
        <>
          <p role="status">{checklistSummary(d.checklist)}</p>
          {message && <Banner kind="warning" title="That did not work"><p>{message}</p></Banner>}
          {d.checklist.length > 0 && (
            <ul className="family-tasks">{d.checklist.map((i) => <ChecklistRow key={i.code} item={i} busy={done.isPending} onDone={() => done.mutate(i.code)} />)}</ul>
          )}
          <p className="muted">{d.contact}</p>
        </>
      )}
    </Card>
    </>
  )
}

/** The property's service and emergency notices, kept apart from marketing, with a link to the person's own notification choices. */
export function FamilyNoticesPage() {
  const { query, appId } = useMoveInView()
  const { me } = useConstituent()
  const connect = useFamilyConnect(me?.relationship.id)
  const ask = useHelpAboutPictures()
  if (!query.data) return <Loading query={query} />
  const d = query.data.data
  return (
    <>
    {connect.data && <ConnectRelayView data={connect.data} idPrefix="fam-connect" />}
    <Picture id="family-notices" data={noticeTimelinePicture(d.notices)} points={[]} onAsk={ask} />
    <Card labelledBy="family-notices-h">
      <h2 id="family-notices-h">Building notices</h2>
      <p role="status">{noticeSummary(d.notices)}</p>
      {d.notices.length > 0 && <ul className="family-tasks">{d.notices.map((n) => <NoticeItem key={n.id} n={n} />)}</ul>}
      <p className="muted">Notices come from the property team. An offer or advertisement is never shown here.</p>
      <p><Link className="btn btn--secondary" to={`/${appId}/me`}><Bell className="btn__icon" aria-hidden="true" /> Choose how you hear about them</Link></p>
    </Card>
    </>
  )
}
