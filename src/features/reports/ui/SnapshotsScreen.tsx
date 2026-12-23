import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { decideSnapshot, getSnapshot, listSnapshots } from '../../../shared/api/expansionEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Ban, Check, Eye, Images } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { snapshotRail } from '../logic/pictures'

/** Frozen tables: figures exactly as they were on the day, approved by a second person and never changed. */
export default function SnapshotsScreen() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const onAsk = useAskAboutMark('Snapshots')
  const list = useQuery({ queryKey: queryKeys.reports(owner, 'snapshots'), queryFn: ({ signal }) => listSnapshots(signal) })
  const decide = useMutation({ mutationFn: (v: { id: string; decision: 'approve' | 'discard' }) => decideSnapshot(v.id, v.decision), onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.reports(owner) }) })
  const [openId, setOpenId] = useState<string | null>(null)
  return (
    <>
      <PageHeader title="Snapshots" subtext="Figures kept as they were on the day" icon={Images} back />
      <div className="page">
        {list.isPending && <PageLoading label="Loading snapshots" />}
        {(list.isError || decide.isError) && <Banner kind="danger" title="Something went wrong"><p>{saveProblem(list.error ?? decide.error)}</p></Banner>}
        {list.isSuccess && list.data.data.items.length === 0 && <Card><p>None yet. On a dashboard, open “Download or save a table” and keep a snapshot.</p></Card>}
        {list.data && <Picture id="snapshots" data={snapshotRail(list.data.data.items)} onAsk={onAsk} />}
        {list.data?.data.items.map((s) => (
          <Card key={s.snapshotId}>
            <h2>{s.title}</h2>
            <p><span className={`badge badge--${s.statusCode === 'APPROVED' ? 'good' : 'watch'}`}>{s.statusCode === 'APPROVED' ? 'Approved' : 'Waiting for approval'}</span> As of {s.asOfDate}</p>
            <p className="item__meta">Kept by {s.createdByName}{s.approvedByName ? ` · approved by ${s.approvedByName}` : ''}</p>
            <div className="work-actions">
              <Button icon={Eye} variant="secondary" aria-expanded={openId === s.snapshotId} onClick={() => setOpenId(openId === s.snapshotId ? null : s.snapshotId)}>{openId === s.snapshotId ? 'Hide figures' : 'Show figures'}</Button>
              {s.canApprove && <Button icon={Check} disabled={decide.isPending} onClick={() => decide.mutate({ id: s.snapshotId, decision: 'approve' })}>Approve</Button>}
              {s.canDiscard && <Button icon={Ban} variant="secondary" disabled={decide.isPending} onClick={() => decide.mutate({ id: s.snapshotId, decision: 'discard' })}>Discard</Button>}
            </div>
            {openId === s.snapshotId && <Figures id={s.snapshotId} />}
          </Card>
        ))}
      </div>
    </>
  )
}

function Figures({ id }: { id: string }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.reports(owner, 'snapshot', { id }), queryFn: ({ signal }) => getSnapshot(id, signal) })
  if (query.isPending) return <p role="status">Loading…</p>
  if (query.isError) return <Banner kind="warning" title="Not available"><p>{saveProblem(query.error)}</p></Banner>
  const d = query.data.data
  return (
    <>
      <ManagedTable
        tableId={`snapshot-${id}`}
        title="Figures as kept"
        columns={d.columns.map((c, j) => ({ key: `c${j}`, label: c, dataType: 'TEXT' as const }))}
        rows={d.rows.map((r) => Object.fromEntries(r.map((v, j) => [`c${j}`, v])))}
      />
      <ul className="muted">{d.notes.map((n) => <li key={n}>{n}</li>)}</ul>
    </>
  )
}
