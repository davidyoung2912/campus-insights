import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { addCycleTemplateStep, changeCycleTemplateStep, listCycles, startCycle } from '../../../shared/api/cycleEndpoints'
import type { CycleList, CycleTemplateData } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ExternalLink, ListPlus, PencilRuler, Play, RefreshCw, Save, StickyNote, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { periodChoices } from '../logic/cycles'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { cycleGauges } from '../logic/pictures'

/** Recurring company work (collaboration C7): what is running, and the templates behind it. */
export default function CyclesScreen() {
  const query = useQuery({ queryKey: ['cycles'], queryFn: ({ signal }) => listCycles(signal) })
  const [starting, setStarting] = useState(false)
  const onAsk = useAskAboutMark('Cycles')
  const data = query.data?.data
  useReportRows(...LISTS.cycles, data?.items ?? [])
  return (
    <>
      <PageHeader title="Cycles" subtext="Month close, turn season and other recurring work" icon={RefreshCw} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading cycles" />}
        {query.isError && <Banner kind="warning" title="Cycles could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {data && (
          <>
            <Card labelledBy="cycles-h">
              <h2 id="cycles-h">Running and past</h2>
              <div className="work-actions">
                {data.canManage && <Button icon={Play} onClick={() => setStarting(true)}>Start a cycle</Button>}
                <LinkButton icon={StickyNote} variant="secondary" to="/work/commentary">Commentary</LinkButton>
              </div>
              {data.items.length === 0 && <p className="muted">No cycle has been started.</p>}
              <Picture id="cycles" data={cycleGauges(data.items)} onAsk={onAsk} />
              <section className="item-list" aria-label="Cycles">
                <ul>
                  {data.items.map((c) => (
                    <li key={c.id} className="item">
                      <p className="item__title">{c.label}, {c.periodLabel}</p>
                      <p className="item__meta">
                        <span className={`badge ${c.complete ? 'badge--good' : 'badge--info'}`}>{c.complete ? 'Complete' : 'Running'}</span>
                        <span>{c.done} of {c.total} steps done</span>
                        {c.late > 0 && <span className="badge badge--warn">{c.late} late</span>}
                      </p>
                      <div className="work-actions"><LinkButton icon={ExternalLink} variant="tertiary" to={`/work/cycles/${c.id}`}>Open</LinkButton></div>
                    </li>
                  ))}
                </ul>
              </section>
            </Card>
            {data.canManage && <Templates data={data} />}
            {starting && <StartDialog templates={data.templates} onClose={() => setStarting(false)} />}
          </>
        )}
      </div>
    </>
  )
}

function StartDialog({ templates, onClose }: { templates: CycleTemplateData[]; onClose: () => void }) {
  const navigate = useNavigate()
  const client = useQueryClient()
  const [code, setCode] = useState(templates[0]?.code ?? '')
  const [period, setPeriod] = useState('')
  const [today] = useState(() => new Date().toISOString().slice(0, 10))
  // The server holds the business date; the choices only need to be near it, and the server checks the one picked.
  const choices = periodChoices(templates.find((t) => t.code === code)?.rhythm ?? 'MONTHLY', today)
  const start = useMutation({
    mutationFn: () => startCycle(code, period),
    onSuccess: (r) => {
      void client.invalidateQueries({ queryKey: ['cycles'] })
      void navigate(`/work/cycles/${r.data.cycle.id}`)
    },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    start.mutate()
  }
  return (
    <Dialog title="Start a cycle" subtext="Owners come from the responsibility map" icon={Play} onClose={onClose}>
      <form className="form-flow" onSubmit={submit} noValidate>
        <SelectField label="Cycle" value={code} options={templates.map((t) => ({ value: t.code, label: t.label }))} onChange={(v) => { setCode(v); setPeriod('') }} />
        <SelectField label="Period" value={period} emptyLabel="Choose a period" options={choices} onChange={setPeriod} />
        {start.isError && <p role="alert" className="field__error">{coordinationProblem(start.error)}</p>}
        <div className="button-row">
          <Button icon={Play} type="submit" disabled={!period || start.isPending}>Start</Button>
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}

function Templates({ data }: { data: CycleList }) {
  const client = useQueryClient()
  const [code, setCode] = useState(data.templates[0]?.code ?? '')
  const [days, setDays] = useState<Record<string, string>>({})
  const [adding, setAdding] = useState({ title: '', duty: 'GENERAL', day: '0', after: '' })
  const template = data.templates.find((t) => t.code === code)
  const done = (r: { data: CycleList }) => client.setQueryData(['cycles'], r)
  const change = useMutation({ mutationFn: (v: { step: string; day: number }) => changeCycleTemplateStep(code, v.step, v.day), onSuccess: done })
  const add = useMutation({
    mutationFn: () => addCycleTemplateStep(code, { title: adding.title.trim(), dutyCode: adding.duty, dueDay: Number(adding.day), perProperty: true, after: adding.after ? [adding.after] : [] }),
    onSuccess: (r) => { done(r); setAdding({ ...adding, title: '' }) },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    add.mutate()
  }
  const from = template?.fromStart ? 'start' : 'end'
  return (
    <Card labelledBy="templates-h">
      <h2 id="templates-h">Templates</h2>
      <p className="muted">A change applies to cycles started after it. A running cycle keeps its own copy.</p>
      <SelectField label="Template" value={code} options={data.templates.map((t) => ({ value: t.code, label: t.label }))} onChange={(v) => { setCode(v); setDays({}) }} />
      <section className="item-list" aria-label="Template steps">
        <ul>
          {template?.steps.map((s) => {
            const value = days[s.code] ?? String(s.dueDay)
            return (
              <li key={s.code} className="item">
                <p className="item__title">{s.title}</p>
                <p className="item__meta">
                  <span>{s.ownerLabel}</span>
                  <span>{s.perProperty ? 'Each property' : 'Once'}</span>
                  {s.completesItself && <span className="badge badge--info">Completes from records</span>}
                  {s.added && <span className="badge">Added</span>}
                </p>
                <Field label={`${s.title}: due, in days from the period ${from}`} type="number" value={value} onChange={(e) => setDays({ ...days, [s.code]: e.target.value })} />
                {value !== String(s.dueDay) && value !== '' && (
                  <Button icon={Save} variant="secondary" disabled={change.isPending} onClick={() => change.mutate({ step: s.code, day: Number(value) })}>Save day</Button>
                )}
              </li>
            )
          })}
        </ul>
      </section>
      {change.isError && <p role="alert" className="field__error">{coordinationProblem(change.error)}</p>}
      <form className="form-flow" onSubmit={submit} noValidate>
        <h3><PencilRuler className="btn__icon" aria-hidden="true" /> Add a step</h3>
        <Field label="What is to be done" maxLength={100} value={adding.title} onChange={(e) => setAdding({ ...adding, title: e.target.value })} />
        <SelectField label="Who does it" value={adding.duty} options={data.duties.map((d) => ({ value: d.code, label: d.label }))} onChange={(v) => setAdding({ ...adding, duty: v })} />
        <Field label={`Due, in days from the period ${from}`} type="number" value={adding.day} onChange={(e) => setAdding({ ...adding, day: e.target.value })} />
        <SelectField label="After" value={adding.after} emptyLabel="Nothing" options={(template?.steps ?? []).map((s) => ({ value: s.code, label: s.title }))} onChange={(v) => setAdding({ ...adding, after: v })} />
        <Button icon={ListPlus} type="submit" disabled={add.isPending || adding.title.trim().length < 3}>Add step</Button>
        {add.isError && <p role="alert" className="field__error">{coordinationProblem(add.error)}</p>}
      </form>
    </Card>
  )
}
