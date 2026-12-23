import { useSearchParams } from 'react-router'
import { titleCase } from '../../../shared/ui/titleCase'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { AlarmClock, Bell, BellOff, CheckCheck, List, RotateCcw } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { kindOf, KINDS, viewOf, VIEWS, waitingLine, type UpdatesView } from '../domain/touchpointView'
import { useTouchpointList } from '../hooks/useTouchpoints'
import { TouchpointRow } from './TouchpointRow'
import { KIND_ICONS } from './touchpointIcons'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { duePoints, updatesBarsPicture, updatesRailPicture } from '../domain/residentPictures'
import { useLiving } from '../hooks/livingContext'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { UPDATE_COLUMNS, updateRows } from '../domain/toolRows'

const VIEW_ICONS = { 'needs-you': AlarmClock, all: List, done: CheckCheck } as const

const EMPTY: Readonly<Record<UpdatesView, string>> = {
  'needs-you': 'You are all caught up. Nothing is waiting on you.',
  all: 'Nothing has been sent to you yet.',
  done: 'Nothing you have finished is listed here yet.',
}

/**
 * Updates: everything the building has said to the resident or asked of them, with what waits on them first. The filter lives in the address (`?view=` and `?kind=`), so a
 * link from Home or the bell lands on the right list. Every figure and rule comes from the server.
 */
export default function LivingUpdates() {
  const [params, setParams] = useSearchParams()
  const view = viewOf(params.get('view'))
  const kind = kindOf(params.get('kind'))
  const list = useTouchpointList(kind, view)
  const { me } = useLiving()
  const ask = useHelpAboutPictures()
  const rail = list.data && me ? updatesRailPicture(list.data.items, me.today) : null
  useReportRows('Updates', UPDATE_COLUMNS, updateRows(list.data?.items ?? []))
  const set = (next: { view?: UpdatesView; kind?: string }) => {
    const p = new URLSearchParams(params)
    const v = next.view ?? view
    const k = next.kind ?? kind
    if (v === 'needs-you') p.delete('view'); else p.set('view', v)
    if (k) p.set('kind', k); else p.delete('kind')
    setParams(p, { replace: true })
  }
  const counts = list.data?.counts
  const count = (v: UpdatesView) => (!counts ? '' : ` (${v === 'needs-you' ? counts.needsYou : v === 'done' ? counts.done : counts.all})`)

  return (
    <>
      <PageHeader title="Updates" subtext="Notices, requests and things to confirm" icon={Bell} />
      <div className="page">
        {counts && <p role="status" aria-live="polite" className="muted">{waitingLine(counts.needsYou)}</p>}
        <nav aria-label="Show" className="subnav">
          {VIEWS.map((v) => {
            const Icon = VIEW_ICONS[v.value]
            return <button key={v.value} type="button" className="chip" aria-pressed={view === v.value} onClick={() => set({ view: v.value })}><Icon aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(v.label)}{count(v.value)}</button>
          })}
        </nav>
        <nav aria-label="Kind" className="subnav">
          {KINDS.map((k) => {
            const Icon = KIND_ICONS[k.value] ?? List
            return <button key={k.value || 'any'} type="button" className="chip" aria-pressed={kind === k.value} onClick={() => set({ kind: k.value })}><Icon aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(k.label)}</button>
          })}
        </nav>
        {list.status === 'pending' && <PageLoading label="Loading your updates" />}
        {list.status === 'error' && (
          <Banner kind="warning" title="Your updates could not load" action={<Button icon={RotateCcw} variant="secondary" onClick={() => void list.refetch()}>Try again</Button>}>
            <p>Nothing was changed.</p>
          </Banner>
        )}
        {list.data && list.data.items.length === 0 && (
          <Card>
            <div className="living-hello">
              <Companion pose="thumbs-up" size={96} />
              <p>{EMPTY[view]}</p>
            </div>
          </Card>
        )}
        {list.data && <Picture id="living-updates-counts" data={updatesBarsPicture(list.data.counts)} points={[]} onAsk={ask} />}
        {rail && <Picture id="living-updates-due" data={rail} points={duePoints(rail)} onAsk={ask} />}
        {list.data && list.data.items.length > 0 && <ul className="living-updates">{list.data.items.map((i) => <TouchpointRow key={i.id} item={i} />)}</ul>}
        <p className="row"><LinkButton icon={BellOff} to="/living/me/notifications" variant="secondary">How you are told</LinkButton></p>
      </div>
    </>
  )
}
