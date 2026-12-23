import { useState } from 'react'
import { getTeamHandoffOptions, sendTeamHandoff, type TeamApp } from '../../../shared/api/inboxEndpoints'
import type { Inbox } from '../../../shared/api/types'
import { HandoffDialog } from '../../../shared/handoffs/HandoffDialog'
import { inAppRoute } from '../../../shared/handoffs/handoff'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, CalendarCheck, Bell, Flag, Megaphone, RotateCcw, Send, Siren, Telescope } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { inboxLanesPicture, inboxRowId } from '../domain/teamPictures'
import { useTeamInbox } from '../hooks/useTeamInbox'
import { Visual } from './Visual'

const LANES: readonly { field: keyof Inbox; label: string }[] = [
  { field: 'needsMe', label: 'Needs me' },
  { field: 'waiting', label: 'Waiting on others' },
  { field: 'comingUp', label: 'Coming up' },
  { field: 'info', label: 'Finished or returned' },
]

/** One inbox on a Living or Leasing team member's Home: only this app's records and what they passed to another team (MYW-09, RSP-08). */
export default function TeamInbox({ app, explore }: { app: TeamApp; explore?: boolean }) {
  const { key, query, refresh } = useTeamInbox(app)
  const [passing, setPassing] = useState(false)
  const data = query.data?.data
  const lanes = data ? LANES.filter((l) => data[l.field].length > 0) : []
  return (
    <Card labelledBy="cs-inbox-h">
      <h2 id="cs-inbox-h">Inbox</h2>
      <div className="work-actions">
        {explore && <LinkButton icon={Telescope} variant="secondary" to={app === 'living' ? '/living/team/explore' : '/leasing/team/explore'}>Explore your data</LinkButton>}
        {app === 'living' && <LinkButton icon={CalendarCheck} variant="secondary" to="/living/team/day">The day</LinkButton>}
        {app === 'living' && <LinkButton icon={Siren} variant="secondary" to="/living/team/incidents">Incidents</LinkButton>}
        {app === 'living' && <LinkButton icon={Bell} variant="secondary" to="/living/team/notices">Resident notices</LinkButton>}
        <LinkButton icon={Megaphone} variant="secondary" to={app === 'living' ? '/living/team/announcements' : '/leasing/team/announcements'}>Announcements</LinkButton>
        <LinkButton icon={Flag} variant="secondary" to={app === 'living' ? '/living/team/heads-ups' : '/leasing/team/heads-ups'}>Heads-ups</LinkButton>
      </div>
      {query.isPending && <PageLoading label="Loading your inbox" />}
      {query.isError && (
        <Banner kind="warning" title="Your inbox could not load" action={<Button icon={RotateCcw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
          <p>Nothing was changed.</p>
        </Banner>
      )}
      {data && lanes.length === 0 && <p className="muted">Nothing needs you, and you are not waiting on anyone.</p>}
      {data && <Visual id={`team-inbox-${app}`} data={inboxLanesPicture(data)} />}
      {data && lanes.map((lane) => (
        <section className="item-list" key={lane.field} aria-label={lane.label}>
          <h3>{lane.label} ({data[lane.field].length})</h3>
          <ul>
            {data[lane.field].map((row) => {
              const route = inAppRoute(row.route)
              return (
                <li className="item" key={`${row.sourceCode}:${row.rowId}`} id={inboxRowId(row.sourceCode, String(row.rowId))}>
                  <p className="item__title">{row.title}</p>
                  <p className="item__meta"><span>{row.reason}</span>{row.place && <span className="muted">{row.place}</span>}</p>
                  {row.actions.includes('OPEN') && route && <div className="work-actions"><LinkButton icon={ArrowRight} variant="secondary" to={route} aria-label={`Open: ${row.title}`}>Open</LinkButton></div>}
                </li>
              )
            })}
          </ul>
        </section>
      ))}
      <p className="row"><Button icon={Send} variant="secondary" onClick={() => setPassing(true)}>Pass to a team</Button></p>
      {passing && <HandoffDialog queryKey={[...key, 'options']} load={(signal) => getTeamHandoffOptions(app, signal)} send={(body) => sendTeamHandoff(app, body)} onSent={refresh} onClose={() => setPassing(false)} />}
    </Card>
  )
}
