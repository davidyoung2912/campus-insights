import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useId, useState, type FormEvent } from 'react'
import * as api from '../../../shared/api/incidentEndpoints'
import type { IncidentDetail } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { incidentState, lines, severityTone } from '../../../shared/coordination/logic/incidents'
import { ThreadPanel } from '../../../shared/threads/ui/ThreadPanel'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, CircleStop, ListPlus, Save, Send, ShieldCheck, UserPlus } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { checkGauge, incidentLogRiver } from '../logic/pictures'

type Run = (call: () => Promise<{ data: IncidentDetail }>, after?: () => void) => void
interface Part { d: IncidentDetail; id: string; run: Run; busy: boolean }

const when = (iso: string) => new Date(iso).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' })

function Area({ label, value, max, onChange }: { label: string; value: string; max: number; onChange: (v: string) => void }) {
  const id = useId()
  return (
    <label className="field" htmlFor={id}>
      <span>{label}</span>
      <textarea id={id} className="field__input" rows={2} maxLength={max} value={value} onChange={(e) => onChange(e.target.value)} />
    </label>
  )
}

function Roles({ d, id, run, busy }: Part) {
  const [to, setTo] = useState<Record<string, string>>({})
  return (
    <Card labelledBy="in-roles">
      <h2 id="in-roles">Who has which role</h2>
      <ul className="item-list">
        {d.roles.map((r) => (
          <li className="item" key={r.code}>
            <p className="item__title">{r.label}: {r.holder}</p>
            {r.offeredTo && <p className="item__meta"><span>Offered to {r.offeredTo}</span></p>}
            {r.canAccept && <div className="work-actions"><Button icon={Check} disabled={busy} onClick={() => run(() => api.acceptIncidentRole(id, r.code))}>Take this role</Button></div>}
            {r.canOffer && d.people.length > 0 && (
              <div className="form-flow">
                <SelectField label={`Hand ${r.label.toLowerCase()} to`} value={to[r.code] ?? ''} emptyLabel="Choose a person" options={d.people.map((p) => ({ value: p.id, label: p.name }))} onChange={(v) => setTo({ ...to, [r.code]: v })} />
                <Button icon={UserPlus} variant="secondary" disabled={busy || !to[r.code]} onClick={() => run(() => api.offerIncidentRole(id, r.code, to[r.code]!), () => setTo({ ...to, [r.code]: '' }))}>Offer</Button>
              </div>
            )}
          </li>
        ))}
      </ul>
    </Card>
  )
}

function Tasks({ d, id, run, busy }: Part) {
  const [title, setTitle] = useState('')
  const [role, setRole] = useState('OPERATIONS')
  const add = (e: FormEvent) => {
    e.preventDefault()
    run(() => api.addIncidentTask(id, role, title.trim()), () => setTitle(''))
  }
  return (
    <Card labelledBy="in-tasks">
      <h2 id="in-tasks">Tasks</h2>
      <ul className="item-list">
        {d.tasks.map((t) => (
          <li className="item" key={t.id}>
            <label className="check-row">
              <input type="checkbox" checked={t.done} disabled={busy} onChange={(e) => { const done = e.target.checked; run(() => api.tickIncidentTask(id, t.id, done)) }} /> {t.title}
            </label>
            <p className="item__meta">
              <span>{d.roles.find((r) => r.code === t.role)?.label ?? t.role}</span>
              {t.phase === 'AFTER' && <span className="badge badge--info">Follow-up</span>}
              {t.due && <span>Due {t.due}</span>}
              {t.doneBy && <span>Done by {t.doneBy}</span>}
            </p>
          </li>
        ))}
      </ul>
      {d.canWrite && d.summary.state === 'OPEN' && (
        <form className="form-flow" onSubmit={add} noValidate>
          <Field label="New task" value={title} maxLength={120} onChange={(e) => setTitle(e.target.value)} />
          <SelectField label="For" value={role} options={d.roles.map((r) => ({ value: r.code, label: r.label }))} onChange={setRole} />
          <Button icon={ListPlus} type="submit" variant="secondary" disabled={busy || !title.trim()}>Add task</Button>
        </form>
      )}
    </Card>
  )
}

function Reports({ d, id, run, busy }: Part) {
  const [now, setNow] = useState({ happening: '', doing: '', next: '' })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    run(() => api.reportIncident(id, now), () => setNow({ happening: '', doing: '', next: '' }))
  }
  return (
    <Card labelledBy="in-reports">
      <h2 id="in-reports">Situation reports</h2>
      {d.reportDueAtUtc && <p className="muted">Next one due {when(d.reportDueAtUtc)}{d.summary.reportLate ? ' (late)' : ''}.</p>}
      {d.canReport && (
        <form className="stack" onSubmit={submit} noValidate>
          <Area label="What is happening" value={now.happening} max={400} onChange={(v) => setNow({ ...now, happening: v })} />
          <Area label="What we are doing" value={now.doing} max={400} onChange={(v) => setNow({ ...now, doing: v })} />
          <Area label="What happens next" value={now.next} max={400} onChange={(v) => setNow({ ...now, next: v })} />
          <div className="button-row"><Button icon={Send} type="submit" disabled={busy || !now.happening.trim() || !now.doing.trim() || !now.next.trim()}>Send report</Button></div>
        </form>
      )}
      {d.reports.length === 0 && <p className="muted">None yet.</p>}
      <ul className="item-list">
        {d.reports.map((r) => (
          <li className="item" key={r.number}>
            <p className="item__title">Report {r.number}</p>
            <p>{r.happening}</p>
            <p>{r.doing}</p>
            <p>{r.next}</p>
            <p className="item__meta"><span>{r.by}</span><span>{when(r.atUtc)}</span></p>
          </li>
        ))}
      </ul>
    </Card>
  )
}

function StatusCard({ d, id, run, busy }: Part) {
  const [text, setText] = useState(d.status.text ?? '')
  return (
    <Card labelledBy="in-status">
      <h2 id="in-status">Status line</h2>
      <p className="muted">Shown to staff and, once approved, to residents at the affected properties. Plain words, no names.</p>
      {d.status.text && <p>{d.status.text} <span className={`badge badge--${d.status.state === 'APPROVED' ? 'good' : 'watch'}`}>{d.status.state === 'APPROVED' ? 'Approved' : 'Waiting for approval'}</span></p>}
      {d.status.canWrite && (
        <>
          <Area label="Status line" value={text} max={160} onChange={setText} />
          <div className="button-row"><Button icon={Save} variant="secondary" disabled={busy || !text.trim()} onClick={() => run(() => api.writeIncidentStatus(id, text.trim()))}>Save for approval</Button></div>
        </>
      )}
      {d.status.canApprove && <div className="button-row"><Button icon={Check} disabled={busy} onClick={() => run(() => api.approveIncidentStatus(id))}>Approve the line</Button></div>}
    </Card>
  )
}

function Review({ d, id, run, busy }: Part) {
  const [form, setForm] = useState({ wentWell: '', toChange: '', playbook: '', followUps: '' })
  if (d.review) {
    return (
      <Card labelledBy="in-review">
        <h2 id="in-review">After-action review</h2>
        <p><strong>Went well:</strong> {d.review.wentWell}</p>
        <p><strong>To change:</strong> {d.review.toChange}</p>
        {d.review.playbook && <p><strong>Playbook change proposed:</strong> {d.review.playbook}</p>}
        <p className="item__meta"><span>{d.review.by}</span><span>{when(d.review.atUtc)}</span></p>
      </Card>
    )
  }
  if (d.summary.state !== 'STOOD_DOWN' || !d.canManage) return null
  return (
    <Card labelledBy="in-review">
      <h2 id="in-review">After-action review</h2>
      <Area label="What went well" value={form.wentWell} max={600} onChange={(v) => setForm({ ...form, wentWell: v })} />
      <Area label="What to change" value={form.toChange} max={600} onChange={(v) => setForm({ ...form, toChange: v })} />
      <Area label="Change to the playbook (optional)" value={form.playbook} max={600} onChange={(v) => setForm({ ...form, playbook: v })} />
      <Area label="Follow-ups, one to a line" value={form.followUps} max={1200} onChange={(v) => setForm({ ...form, followUps: v })} />
      <div className="button-row">
        <Button icon={Check} disabled={busy || !form.wentWell.trim() || !form.toChange.trim()} onClick={() => run(() => api.reviewIncident(id, { ...form, followUps: lines(form.followUps) }))}>Record and close</Button>
      </div>
    </Card>
  )
}

/** One incident: status, roles, tasks, reports, the check, the log and its conversation (INC-01..07). */
export function IncidentView({ incidentId }: { incidentId: string }) {
  const client = useQueryClient()
  const key = ['incident', incidentId] as const
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => api.getIncident(incidentId, signal) })
  const [note, setNote] = useState('')
  const onAsk = useAskAboutMark('Incident')
  const act = useMutation({
    mutationFn: (call: () => Promise<{ data: IncidentDetail }>) => call(),
    onSuccess: (r) => {
      client.setQueryData(key, r)
      void client.invalidateQueries({ queryKey: ['incidents'] })
      void client.invalidateQueries({ queryKey: ['incident-status'] })
    },
  })
  if (query.isPending) return <PageLoading label="Loading the incident" />
  if (query.isError) return <Banner kind="warning" title="The incident could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>
  const d = query.data.data
  const s = d.summary
  const run: Run = (call, after) => act.mutate(call, { onSuccess: () => after?.() })
  const part: Part = { d, id: incidentId, run, busy: act.isPending }
  const open = s.state === 'OPEN'
  return (
    <>
      <h2>{s.title}</h2>
      <p className="item__meta">
        <span className={`badge badge--${severityTone(s.severity)}`}>{s.severity.toLowerCase()}</span>
        <span className="badge badge--info">{incidentState(s.state)}</span>
        <span>{s.reference}</span>
        <span>{s.properties.join(', ')}</span>
        <span>Declared {when(s.declaredAtUtc)}</span>
      </p>
      {act.isError && <Banner kind="danger" title="That did not go through"><p>{coordinationProblem(act.error)}</p></Banner>}
      {d.check.mineWaiting && <div className="button-row"><Button icon={ShieldCheck} disabled={act.isPending} onClick={() => run(() => api.answerIncidentCheck(incidentId))}>I am reachable and safe</Button></div>}
      <Picture id="incident-check" data={checkGauge(d.check)} onAsk={onAsk} />
      <p className="muted">{d.check.answered} of {d.check.asked} have said they are reachable and safe.{d.check.waiting.length > 0 ? ` Waiting for ${d.check.waiting.join(', ')}.` : ''}</p>
      {open && d.canManage && (
        <div className="form-flow">
          <SelectField label="Severity" value={s.severity} options={[{ value: 'CRITICAL', label: 'Critical' }, { value: 'SERIOUS', label: 'Serious' }, { value: 'MINOR', label: 'Minor' }]} onChange={(v) => run(() => api.setIncidentSeverity(incidentId, v))} />
          <Button icon={CircleStop} variant="secondary" disabled={act.isPending} onClick={() => run(() => api.standDownIncident(incidentId))}>Stand down</Button>
        </div>
      )}
      <Review {...part} />
      <StatusCard {...part} />
      <Tasks {...part} />
      <Reports {...part} />
      <Roles {...part} />
      <ThreadPanel subjectType="INCIDENT" subjectId={incidentId} />
      <Picture id="incident-log" data={incidentLogRiver(d.log)} onAsk={onAsk} />
      <Card labelledBy="in-log">
        <h2 id="in-log">Log</h2>
        {open && d.canWrite && (
          <form className="form-flow" noValidate onSubmit={(e) => { e.preventDefault(); run(() => api.logIncident(incidentId, note.trim()), () => setNote('')) }}>
            <Field label="Add to the log" value={note} maxLength={300} onChange={(e) => setNote(e.target.value)} />
            <Button icon={Save} type="submit" variant="secondary" disabled={act.isPending || !note.trim()}>Add</Button>
          </form>
        )}
        <ul className="item-list">
          {d.log.map((l, i) => (
            <li className="item" key={`${l.atUtc}-${i}`}>
              <p>{l.text}</p>
              <p className="item__meta"><span>{l.by ?? 'Campus One'}</span><span>{when(l.atUtc)}</span></p>
            </li>
          ))}
        </ul>
      </Card>
    </>
  )
}
