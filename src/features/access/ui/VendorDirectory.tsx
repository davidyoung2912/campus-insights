import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Ban, Play } from '../../../shared/ui/icons'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { useSetVendorStatus, useVendorDirectory } from '../hooks/useVendorDirectory'
import { changeProblem } from '../logic/problem'
import { vendorAction, vendorSummary, type VendorState } from '../logic/vendorDirectory'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { documentRail } from '../logic/pictures'

/**
 * The Campus Crew directory for access administrators (CRW1): every company and worker with the state worked out from dates, and Suspend or Reinstate. A suspension blocks new work only; each
 * change is audited on the server. Workers are shown by first name and role, never by contact details.
 */
export function VendorDirectory() {
  const q = useVendorDirectory(true)
  const change = useSetVendorStatus()
  const vendors = q.data?.data.vendors ?? []
  const onAsk = useAskAboutMark('Campus Crew companies')
  const workers = vendors.flatMap((v) => v.workers.map((w) => ({ ...w, company: v.name })))
  const button = (id: string, worker: boolean, state: VendorState, name: string) => {
    const act = vendorAction(state)
    return (
      <Button icon={act.next === 'ACTIVE' ? Play : Ban} variant="secondary" disabled={change.isPending} title={act.effect} onClick={() => change.mutate({ id, worker, status: act.next })}>
        {act.label} {name}
      </Button>
    )
  }
  return (
    <section aria-labelledby="crew-dir-h" className="page__section">
      <h3 id="crew-dir-h">Campus Crew companies</h3>
      <p className="muted">Each state follows the document and clearance dates, except a suspension, which you set. A suspended or expired company or worker cannot take new work.</p>
      {q.isError && <p role="alert">The directory could not be loaded.</p>}
      {q.isSuccess && vendors.length === 0 && <p>No Campus Crew companies yet.</p>}
      <Picture id="access-documents" data={documentRail({ vendors })} onAsk={onAsk} />
      {vendors.length > 0 && (
        <ManagedTable
          sensitive
          tableId="access-crew-companies"
          title="Companies"
          headingLevel={3}
          columns={[
            { key: 'name', label: 'Company', dataType: 'TEXT' },
            { key: 'state', label: 'State', dataType: 'TEXT' },
            { key: 'categories', label: 'Work', dataType: 'TEXT' },
            { key: 'summary', label: 'Summary', dataType: 'TEXT' },
          ]}
          rows={vendors.map((v) => ({ id: v.id, name: v.name, state: v.stateLabel, categories: v.categories.join(', '), summary: vendorSummary(v) }))}
          rowKey={(r) => String(r.id)}
          rowActions={{ label: 'Action', render: (row) => { const v = vendors.find((x) => x.id === row.id); return v ? button(v.id, false, v.state, v.name) : null } }}
        />
      )}
      {workers.length > 0 && (
        <ManagedTable
          sensitive
          tableId="access-crew-workers"
          title="Workers"
          headingLevel={3}
          columns={[
            { key: 'name', label: 'Worker', dataType: 'TEXT' },
            { key: 'company', label: 'Company', dataType: 'TEXT' },
            { key: 'role', label: 'Role', dataType: 'TEXT' },
            { key: 'state', label: 'State', dataType: 'TEXT' },
            { key: 'block', label: 'Why not assignable', dataType: 'TEXT' },
          ]}
          rows={workers.map((w) => ({ id: w.id, name: w.givenName, company: w.company, role: w.roleName, state: w.stateLabel, block: w.blockReason ?? '' }))}
          rowKey={(r) => String(r.id)}
          rowActions={{ label: 'Action', render: (row) => { const w = workers.find((x) => x.id === row.id); return w ? button(w.id, true, w.state, w.givenName) : null } }}
        />
      )}
      {change.isError && <Banner kind="danger" title="That was not changed">{changeProblem(change.error)}</Banner>}
    </section>
  )
}
