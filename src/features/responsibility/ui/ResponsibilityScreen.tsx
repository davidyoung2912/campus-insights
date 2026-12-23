import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getResponsibilities, listResponsibilityPeople, setResponsibility } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ResponsibilityOverview } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { RefreshCw, Users } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { groupGaps, nameList, rowsFor } from '../logic/coverage'
import { CollaborationHealthCard } from './CollaborationHealthCard'
import { WorkMeasuresCard } from './WorkMeasuresCard'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { gapTiles } from '../logic/pictures'

type Scope = ResponsibilityOverview['scopes'][number]
type Row = ReturnType<typeof rowsFor>[number]

const KIND: Readonly<Record<string, string>> = { ORGANIZATION: 'Organization', REGION: 'Region', PROPERTY: 'Property' }

/** Who answers for each duty at a place, and the duties with nobody, or nobody behind them. */
export default function ResponsibilityScreen() {
  const { owner, user } = useWorkspace()
  const key = queryKeys.work(owner, 'responsibilities')
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getResponsibilities(signal) })
  const [picked, setPicked] = useState('')
  const onAsk = useAskAboutMark('Responsibilities')
  const [editing, setEditing] = useState<Row | null>(null)
  const data = query.data?.data
  const scope = data?.scopes.find((s) => s.scopeId === picked) ?? data?.scopes[0]
  return (
    <>
      <PageHeader title="Responsibilities" subtext="Who answers for what, and where nobody does" back icon={Users} />
      <div className="page">
        {query.isPending && <PageLoading label="Loading responsibilities" />}
        {query.isError && (
          <Banner kind="danger" title="This could not be loaded" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
            <p>{saveProblem(query.error)}</p>
          </Banner>
        )}
        {data && scope && (
          <>
            <Card>
              <SelectField label="Place" value={scope.scopeId} options={data.scopes.map((s) => ({ value: s.scopeId, label: `${KIND[s.scopeTypeCode] ?? s.scopeTypeCode}: ${s.name}` }))} onChange={setPicked} />
              <p className="muted">A property with no name of its own for a duty uses the region, then the organization.</p>
              <section className="item-list">
                <ul>
                  {rowsFor(data, scope.scopeId).map((r) => (
                    <li className="item item-row" key={r.dutyCode}>
                      <div>
                        <p className="item__title">{r.label}</p>
                        <p className="item__meta">
                          {r.assignment ? <span>{r.assignment.primaryName}</span> : <span className="muted">Nobody named here</span>}
                          {r.assignment?.backupName && <span className="muted">Backup: {r.assignment.backupName}</span>}
                        </p>
                      </div>
                      {scope.canManage && <Button icon={Users} variant="secondary" aria-label={`Change who handles ${r.label}`} onClick={() => setEditing(r)}>Change</Button>}
                    </li>
                  ))}
                </ul>
              </section>
            </Card>
            <Card>
              <h2 className="chart__title">Gaps</h2>
              <Picture id="duty-gaps" data={gapTiles(data)} onAsk={onAsk} />
              {data.gaps.length === 0 ? <p>Every duty has someone, and someone behind them.</p> : (
                <ul>
                  {groupGaps(data).map((d) => (
                    <li key={d.dutyCode}>
                      <strong>{d.label}.</strong>
                      {d.nobody.length > 0 && <> Nobody at {nameList(d.nobody)}.</>}
                      {d.noBackup.length > 0 && <> No backup at {nameList(d.noBackup)}.</>}
                    </li>
                  ))}
                </ul>
              )}
            </Card>
          </>
        )}
        {user?.permissions.includes('RESPONSIBILITY.MANAGE') && <WorkMeasuresCard />}
        {user?.permissions.includes('RESPONSIBILITY.MANAGE') && <CollaborationHealthCard />}
        {editing && scope && <EditDialog scope={scope} row={editing} queryKey={key} onClose={() => setEditing(null)} />}
      </div>
    </>
  )
}

function EditDialog({ scope, row, queryKey, onClose }: { scope: Scope; row: Row; queryKey: readonly unknown[]; onClose: () => void }) {
  const { owner } = useWorkspace()
  const qc = useQueryClient()
  const people = useQuery({ queryKey: queryKeys.work(owner, 'responsibility-people', { scopeId: scope.scopeId }), queryFn: ({ signal }) => listResponsibilityPeople(scope.scopeTypeCode, scope.scopeId, signal) })
  const [primary, setPrimary] = useState(row.assignment?.primaryUserId ?? '')
  const [backup, setBackup] = useState(row.assignment?.backupUserId ?? '')
  const save = useMutation({
    mutationFn: () => setResponsibility({ scopeTypeCode: scope.scopeTypeCode, scopeId: scope.scopeId, dutyCode: row.dutyCode, primaryUserId: primary || undefined, backupUserId: (primary && backup) || undefined }),
    onSuccess: () => qc.invalidateQueries({ queryKey }),
  })
  const options = (people.data?.data ?? []).map((p) => ({ value: p.userId, label: p.displayName }))
  const same = primary !== '' && primary === backup
  return (
    <Dialog title={`${row.label}: ${scope.name}`} subtext="Only people who can already see the whole place can be named" icon={Users} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (!same) save.mutate(undefined, { onSuccess: onClose }) }}>
        <SelectField label="Person" value={primary} emptyLabel="Nobody" options={options} onChange={setPrimary} />
        <SelectField label="Backup" value={backup} emptyLabel="Nobody" options={options} onChange={setBackup} disabled={!primary} />
        <Button icon={Users} type="submit" disabled={save.isPending || same}>Save</Button>
      </form>
      {same && <p className="field__error" role="alert">The backup is a different person.</p>}
      {(people.isError || save.isError) && <Banner kind="danger" title="Not saved"><p>{saveProblem(people.error ?? save.error)}</p></Banner>}
    </Dialog>
  )
}
