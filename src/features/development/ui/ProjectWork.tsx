import { useState } from 'react'
import { usePageSubject } from '../../../shared/hooks/usePageSubject'
import type { StageGateData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useAddEvidence, useComparison, useDecideGate, useGates, useRequestGate } from '../hooks/useProjectWork'
import { evidenceProblems, gateStatusText, signedPercent, slipText } from '../logic/comparisonModel'
import { changeProblem } from '../logic/problem'
import { Send, Paperclip, Check, X } from '../../../shared/ui/icons'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { gateSteps, slipDots } from '../logic/pictures'

const money = (n: number, c: string) => new Intl.NumberFormat('en', { style: 'currency', currency: c, maximumFractionDigits: 0 }).format(n)

/** Underwriting against actual across projects, and stage gates for one project. The server decides which projects appear and what each person may do. */
export function ProjectWork() {
  const q = useComparison()
  const { selection } = useWorkspace()
  const rows = q.data?.data.rows ?? []
  const [picked, setPicked] = useState('')
  const id = picked || rows[0]?.projectId || ''
  const onAsk = useAskAboutMark('Projects against underwriting')
  usePageSubject('project', id || undefined, rows.find((r) => r.projectId === id)?.projectName)
  if (q.isSuccess && rows.length === 0) return null
  return (
    <>
      <section aria-labelledby="cmp-h" className="page__section">
        <h2 id="cmp-h">Underwriting against actual</h2>
        {q.isError && <p role="alert">The comparison could not be loaded.</p>}
        <Picture id="project-slip" data={slipDots(rows)} onAsk={onAsk} />
        {rows.length > 0 && (
          <ManagedTable
            tableId="development-comparison"
            exportSpec={{ page: 'development', widget: 'comparison', filters: selection ? dashboardQuery(selection) : {} }}
            title="Projects against underwriting"
            columns={[
              { key: 'project', label: 'Project', dataType: 'TEXT' },
              { key: 'currency', label: 'Currency', dataType: 'TEXT' },
              { key: 'budget', label: 'Budget', dataType: 'NUMBER' },
              { key: 'fac', label: 'Forecast at completion', dataType: 'NUMBER' },
              { key: 'variance', label: 'Cost variance', dataType: 'PERCENT' },
              { key: 'slip', label: 'Finish', dataType: 'NUMBER' },
              { key: 'noi', label: 'NOI change', dataType: 'PERCENT' },
            ]}
            rows={rows.map((r) => ({ id: r.projectId, project: r.projectName, currency: r.currencyCode, budget: r.approvedBudget, fac: r.forecastAtCompletion, variance: r.costVarianceRatio ?? null, slip: r.finishSlipDays ?? null, noi: r.noiChangeRatio ?? null }))}
            rowKey={(x) => String(x.id)}
            renderCell={(c, x) => {
              const r = rows.find((p) => p.projectId === x.id)
              if (!r) return undefined
              switch (c.key) {
                case 'project': return <>{r.projectName}<br /><span className="muted">{r.projectCode}{r.isComplete ? ', completed' : ''}</span></>
                case 'budget': return money(r.approvedBudget, r.currencyCode)
                case 'fac': return money(r.forecastAtCompletion, r.currencyCode)
                case 'variance': return signedPercent(r.costVarianceRatio)
                case 'slip': return <>{slipText(r.finishSlipDays)}{r.forecastFinish ? <><br /><span className="muted">{formatDate(r.forecastFinish)}</span></> : null}</>
                case 'noi': return <>{signedPercent(r.noiChangeRatio)}{r.noiMeasuredThrough ? <><br /><span className="muted">to {formatDate(r.noiMeasuredThrough)}</span></> : null}</>
                default: return undefined
              }
            }}
          />
        )}
        {q.data && <p className="muted">{q.data.data.basis}</p>}
      </section>
      {rows.length > 0 && (
        <section aria-labelledby="gates-h" className="page__section">
          <h2 id="gates-h">Stage gates</h2>
          <SelectField label="Project" value={id} options={rows.map((r) => ({ value: r.projectId, label: `${r.projectCode}, ${r.projectName}` }))} onChange={setPicked} />
          <Gates projectId={id} />
        </section>
      )}
    </>
  )
}

function Gates({ projectId }: { projectId: string }) {
  const q = useGates(projectId)
  const gates = q.data?.data.gates ?? []
  const onAsk = useAskAboutMark('Stage gates')
  return (
    <>
      <Picture id="project-gates" data={gateSteps(gates)} onAsk={onAsk} />
      {q.isError && <p role="alert">The stage gates could not be loaded.</p>}
      <ol className="plain">{gates.map((g) => <li key={g.gateCode}><Gate projectId={projectId} gate={g} /></li>)}</ol>
    </>
  )
}

function Gate({ projectId, gate }: { projectId: string; gate: StageGateData }) {
  const { user } = useWorkspace()
  const canApprove = user?.permissions.includes('REPORTS.APPROVE') ?? false
  const request = useRequestGate(projectId)
  const add = useAddEvidence(projectId)
  const decide = useDecideGate(projectId)
  const [f, setF] = useState({ title: '', reference: '' })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [note, setNote] = useState('')
  const failure = request.error ?? add.error ?? decide.error
  return (
    <Card labelledBy={`gate-${gate.gateCode}`}>
      <h3 id={`gate-${gate.gateCode}`}>{gate.gateName}: {gateStatusText(gate.statusCode)}</h3>
      {gate.requestedByName && <p className="muted">Requested by {gate.requestedByName}{gate.decidedByName ? `, decided by ${gate.decidedByName}` : ''}{gate.decisionNote ? `: ${gate.decisionNote}` : ''}.</p>}
      {gate.evidence.length > 0 && <ul className="plain">{gate.evidence.map((e) => <li key={e.referenceCode + e.title}>{e.title} <span className="muted">({e.referenceCode}, added by {e.addedByName})</span></li>)}</ul>}
      {gate.canRequest && <Button icon={Send} variant="secondary" disabled={request.isPending} onClick={() => request.mutate(gate.gateCode)}>Request {gate.gateName}</Button>}
      {gate.statusCode === 'PENDING' && (
        <form className="form-flow" noValidate onSubmit={(e) => { e.preventDefault(); const found = evidenceProblems(f); setErrors(found); if (Object.keys(found).length) return; add.mutate({ gateId: gate.gateId ?? '', title: f.title.trim(), referenceCode: f.reference.trim() }, { onSuccess: () => setF({ title: '', reference: '' }) }) }}>
          <Field label={`Evidence title for ${gate.gateName}`} maxLength={160} value={f.title} onChange={(e) => setF({ ...f, title: e.target.value })} {...(errors.title ? { error: errors.title } : {})} />
          <Field label={`Document reference for ${gate.gateName}`} maxLength={80} value={f.reference} onChange={(e) => setF({ ...f, reference: e.target.value })} {...(errors.reference ? { error: errors.reference } : {})} />
          <Button icon={Paperclip} type="submit" variant="secondary" disabled={add.isPending}>Attach evidence</Button>
        </form>
      )}
      {gate.statusCode === 'PENDING' && canApprove && gate.canDecide && (
        <div>
          <Field label={`Decision note for ${gate.gateName}`} maxLength={500} value={note} onChange={(e) => setNote(e.target.value)} />
          <div className="row">
            <Button icon={Check} disabled={decide.isPending} onClick={() => decide.mutate({ gateId: gate.gateId ?? '', approve: true, note: note.trim() || undefined })}>Approve {gate.gateName}</Button>
            <Button icon={X} variant="secondary" disabled={decide.isPending || !note.trim()} onClick={() => decide.mutate({ gateId: gate.gateId ?? '', approve: false, note: note.trim() })}>Reject {gate.gateName}</Button>
          </div>
        </div>
      )}
      {failure && <Banner kind="danger" title="That was not saved">{changeProblem(failure)}</Banner>}
    </Card>
  )
}
