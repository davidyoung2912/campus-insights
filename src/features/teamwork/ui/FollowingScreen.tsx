import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { queryKeys } from '../../../shared/api/queryKeys'
import { follow, listFollows, unfollow } from '../../../shared/api/teamworkEndpoints'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { Eye, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

const MEASURES = [
  { value: '', label: 'The property: occupancy and new exceptions' },
  { value: 'PHYSICAL_OCCUPANCY', label: 'Physical occupancy' },
  { value: 'LEASED_OCCUPANCY', label: 'Leased occupancy' },
  { value: 'OPEN_WORK_ORDERS', label: 'Open work orders' },
]
const measureLabel = (code?: string) => MEASURES.find((m) => m.value === code)?.label

/** What you follow. The app checks hourly and sends a notice only when something changed materially. */
export default function FollowingScreen() {
  const { owner, filters } = useWorkspace()
  const client = useQueryClient()
  const [propertyId, setPropertyId] = useState('')
  const [measure, setMeasure] = useState('')
  const list = useQuery({ queryKey: queryKeys.team(owner, 'follows'), queryFn: ({ signal }) => listFollows(signal) })
  const change = useMutation({ mutationFn: (run: () => Promise<unknown>) => run(), onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.team(owner) }) })
  const items = list.data?.data.items ?? []
  useReportRows(...LISTS.following, items)
  return (
    <>
      <PageHeader title="Following" subtext="Be told when something changes" icon={Eye} back />
      <div className="page">
        {(list.isError || change.isError) && <Banner kind="danger" title="Something went wrong"><p>{saveProblem(list.error ?? change.error)}</p></Banner>}
        <Card>
          {list.isSuccess && items.length === 0 && <p>You follow nothing yet. Add a property below, or follow an action from its page.</p>}
          <ul className="plain">
            {items.map((f) => (
              <li key={f.followId} className="work-actions">
                <span>
                  {f.actionId ? <Link to={`/work/actions/${f.actionId}`}>{f.title}</Link> : <Link to={`/me/team?propertyId=${f.propertyId ?? ''}`}>{f.title}</Link>}
                  {f.measureCode && <span className="muted"> {measureLabel(f.measureCode)}</span>}
                </span>
                <Button icon={X} variant="tertiary" disabled={change.isPending} onClick={() => change.mutate(() => unfollow(f.followId))}>Stop following {f.title}</Button>
              </li>
            ))}
          </ul>
        </Card>
        <Card labelledBy="follow-add-h">
          <h2 id="follow-add-h">Follow a property or a measure</h2>
          <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
          <SelectField label="What" value={measure} options={MEASURES} onChange={setMeasure} />
          <Button icon={Eye} disabled={!propertyId || change.isPending} onClick={() => change.mutate(() => follow(measure ? { kindCode: 'MEASURE', propertyId, measureCode: measure } : { kindCode: 'PROPERTY', propertyId }))}>Follow</Button>
        </Card>
      </div>
    </>
  )
}
