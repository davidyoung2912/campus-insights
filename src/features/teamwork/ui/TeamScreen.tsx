import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { listActions, listAnnotations } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { listDecisions } from '../../../shared/api/teamworkEndpoints'
import type { ActionItem } from '../../../shared/api/types'
import { FollowButton } from '../../../shared/follow/FollowButton'
import { NotesPanel } from '../../../shared/notes/ui/NotesPanel'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { Users } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { teamSummary } from '../logic/teamModel'
import { DecisionRows } from './DecisionList'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { ownerLanes } from '../logic/pictures'

const Actions = ({ items, empty, place }: { items: readonly ActionItem[]; empty: string; place: (id?: string) => string }) =>
  items.length === 0 ? <p className="muted">{empty}</p> : (
    <ul className="plain">
      {items.slice(0, 10).map((a) => (
        <li key={a.actionId}>
          <Link to={`/work/actions/${a.actionId}`}>{a.title}</Link>
          <span className="muted"> {place(a.propertyId)}{a.assignedToName ? ` · ${a.assignedToName}` : ' · not assigned'}{a.dueDate ? ` · due ${formatDate(a.dueDate)}` : ''}</span>
        </li>
      ))}
    </ul>
  )

/** A property's, or a region's, open work, notes and recent decisions, for everyone with that access. */
export default function TeamScreen() {
  const { owner, filters } = useWorkspace()
  const [params] = useSearchParams()
  const [propertyId, setPropertyId] = useState(params.get('propertyId') ?? '')
  const [regionId, setRegionId] = useState('')
  const onAsk = useAskAboutMark('Team page')
  const [today] = useState(() => new Date().toISOString().slice(0, 10))
  const properties = filters?.properties ?? []
  const place = (id?: string) => properties.find((p) => p.propertyId === id)?.propertyName ?? ''
  const inRegion = new Set(properties.filter((p) => !regionId || p.regionId === regionId).map((p) => p.propertyId))
  const actions = useQuery({ queryKey: queryKeys.work(owner, 'team', { propertyId }), queryFn: ({ signal }) => listActions({ propertyId: propertyId || undefined, pageSize: 100 }, signal) })
  const decisions = useQuery({ queryKey: queryKeys.team(owner, 'decisions', { propertyId }), queryFn: ({ signal }) => listDecisions(propertyId || undefined, signal) })
  const notes = useQuery({ queryKey: queryKeys.team(owner, 'notes', { propertyId }), queryFn: ({ signal }) => listAnnotations({}, signal), enabled: !propertyId })
  const shown = (actions.data?.data.items ?? []).filter((a) => propertyId || !regionId || (a.propertyId && inRegion.has(a.propertyId)))
  const summary = teamSummary(shown, today)
  const lanes = ownerLanes(shown)
  const names = new Set(properties.filter((p) => inRegion.has(p.propertyId)).map((p) => p.propertyName))
  return (
    <>
      <PageHeader title="Team page" subtext="Open work, notes and recent decisions" icon={Users} back />
      <div className="page">
        <SelectField label="Region" value={regionId} emptyLabel="All regions" options={(filters?.regions ?? []).map((r) => ({ value: r.regionId, label: r.regionName }))} onChange={(v) => { setRegionId(v); setPropertyId('') }} />
        <SelectField label="Property" value={propertyId} emptyLabel="All properties" options={properties.filter((p) => inRegion.has(p.propertyId)).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
        {propertyId && <FollowButton target={{ kindCode: 'PROPERTY', propertyId }} label="this property" />}
        <Picture id="team-work" data={lanes} onAsk={onAsk} />
        <Card labelledBy="team-over-h"><h2 id="team-over-h">Overdue ({summary.overdue.length})</h2><Actions place={place} items={summary.overdue} empty="Nothing is overdue." /></Card>
        <Card labelledBy="team-open-h"><h2 id="team-open-h">Open actions ({summary.open.length})</h2><Actions place={place} items={summary.open} empty="No open actions." /></Card>
        <Card labelledBy="team-done-h"><h2 id="team-done-h">Completed this week</h2><Actions place={place} items={summary.doneLately} empty="Nothing completed this week." /></Card>
        <Card labelledBy="team-dec-h">
          <h2 id="team-dec-h">Recent decisions</h2>
          <DecisionRows items={(decisions.data?.data.items ?? []).filter((d) => !regionId || propertyId || (d.propertyName && names.has(d.propertyName))).slice(0, 8)} />
        </Card>
        {propertyId ? <NotesPanel anchor={{ propertyId }} focusId={params.get('note')} /> : (
          <Card labelledBy="team-notes-h">
            <h2 id="team-notes-h">Recent notes</h2>
            <ul className="plain">
              {(notes.data?.data.items ?? []).filter((n) => !regionId || (n.propertyId && inRegion.has(n.propertyId))).slice(0, 8).map((n) => (
                <li key={n.annotationId}>{n.body} <span className="muted">{n.authorName}{n.propertyName ? ` · ${n.propertyName}` : ''}</span></li>
              ))}
            </ul>
          </Card>
        )}
      </div>
    </>
  )
}
