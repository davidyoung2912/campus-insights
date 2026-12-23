import { useReportFigures } from '../../../shared/tools/useReportFigures'
import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getDashboard, listActions } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { listDecisions } from '../../../shared/api/teamworkEndpoints'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { CalendarCheck, Printer, Users } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { WidgetBoard } from '../../../shared/widgets/ui/WidgetBoard'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { teamSummary } from '../logic/teamModel'
import { weekPicture } from '../logic/weekPicture'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { DecisionRows } from './DecisionList'

/** The regional weekly review on one page: where the properties stand, what is overdue, what got done and what was decided. */
export default function WeeklyScreen() {
  const { owner, filters } = useWorkspace()
  const [regionId, setRegionId] = useState('')
  const onAsk = useAskAboutMark('The week in order')
  const [now] = useState(() => Date.now())
  const query: Record<string, string> = regionId ? { regionId } : {}
  const dashboard = useQuery({ queryKey: queryKeys.analytics(owner, 'weekly', query), queryFn: ({ signal }) => getDashboard('regional', query, signal) })
  const actions = useQuery({ queryKey: queryKeys.work(owner, 'weekly'), queryFn: ({ signal }) => listActions({ pageSize: 100 }, signal) })
  const decisions = useQuery({ queryKey: queryKeys.team(owner, 'decisions', { propertyId: '' }), queryFn: ({ signal }) => listDecisions(undefined, signal) })
  useReportFigures(dashboard.data)
  const inRegion = new Set((filters?.properties ?? []).filter((p) => !regionId || p.regionId === regionId).map((p) => p.propertyId))
  const summary = teamSummary((actions.data?.data.items ?? []).filter((a) => !regionId || (a.propertyId && inRegion.has(a.propertyId))), new Date(now).toISOString().slice(0, 10))
  const weekAgo = new Date(now - 7 * 86_400_000).toISOString().slice(0, 10)
  const d = dashboard.data
  const place = (id?: string) => filters?.properties.find((p) => p.propertyId === id)?.propertyName ?? ''
  return (
    <>
      <PageHeader title="Weekly review" subtext="The week on one page" icon={CalendarCheck} back />
      <div className="page">
        <SelectField label="Region" value={regionId} emptyLabel="All your regions" options={(filters?.regions ?? []).map((r) => ({ value: r.regionId, label: r.regionName }))} onChange={setRegionId} />
        <div className="work-actions no-print">
          <Button icon={Printer} variant="secondary" onClick={() => window.print()}>Print</Button>
          <LinkButton to="/me/team" variant="secondary" icon={Users}>Team page</LinkButton>
        </div>
        {dashboard.isPending && <PageLoading label="Loading the week" />}
        {dashboard.isError && <Banner kind="warning" title="Regional figures are not available to you"><p>The actions and decisions below still are.</p></Banner>}
        {d && <WidgetBoard cells={d.data.widgets.slice(0, 4).map((w) => ({ id: w.key, widget: w, asOfUtc: d.meta.asOfUtc, now }))} />}
        <Picture id="weekly-timeline" data={weekPicture(summary.overdue.slice(0, 8), summary.doneLately.slice(0, 8), (decisions.data?.data.items ?? []).filter((x) => x.decidedDate >= weekAgo), d?.meta.asOfUtc)} onAsk={onAsk} />
        <Card labelledBy="wk-over-h">
          <h2 id="wk-over-h">Overdue ({summary.overdue.length}) and completed ({summary.doneLately.length})</h2>
          <ul className="plain">
            {summary.overdue.slice(0, 8).map((a) => <li key={a.actionId}>Overdue: {a.title} <span className="muted">{place(a.propertyId)}</span></li>)}
            {summary.doneLately.slice(0, 8).map((a) => <li key={a.actionId}>Completed: {a.title} <span className="muted">{place(a.propertyId)}</span></li>)}
          </ul>
        </Card>
        <Card labelledBy="wk-dec-h">
          <h2 id="wk-dec-h">Decided this week</h2>
          <DecisionRows items={(decisions.data?.data.items ?? []).filter((x) => x.decidedDate >= weekAgo)} />
        </Card>
      </div>
    </>
  )
}
