import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { acceptPlan, getPlanners, proposePlan } from '../../../shared/api/insightEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { PlanData, PlannerData, PlanRequest } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { useReportRows, useReportTicked } from '../../../shared/tools/useReportRows'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, Lightbulb, Workflow } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { planPicture } from '../logic/pictures'

/** Planners that propose (industry expansion V6c): each says its goal and what it could not satisfy; a person unticks lines and accepts. Nothing applies itself. */
export default function PlannerScreen() {
  const { owner } = useWorkspace()
  const list = useQuery({ queryKey: queryKeys.work(owner, 'planners'), queryFn: ({ signal }) => getPlanners(signal) })
  const planners = list.data?.data.planners ?? []
  const recent = list.data?.data.recent ?? []
  const [code, setCode] = useState('')
  const chosen = planners.find((p) => p.plannerCode === code) ?? planners[0]
  return (
    <>
      <PageHeader title="Planners" subtext="A proposed schedule or choice that a person edits and accepts" back icon={Workflow} />
      <div className="page">
        {list.isPending && <p role="status">Loading the planners</p>}
        {list.isError && <p role="alert">The planners could not be loaded.</p>}
        {list.data && !chosen && <p role="status">No planner is available to your role.</p>}
        {chosen && (
          <>
            <SelectField label="Planner" value={chosen.plannerCode} options={planners.map((p) => ({ value: p.plannerCode, label: p.title }))} onChange={setCode} />
            <Planner key={chosen.plannerCode} planner={chosen} />
          </>
        )}
        {recent.length > 0 && (
          <Card>
            <h2>Accepted plans</h2>
            <ul className="plain">
              {recent.map((r) => <li key={r.planId}>{r.title}{r.propertyName ? `, ${r.propertyName}` : ''} <span className="muted">{r.lines} lines, {r.byName}, {formatDate(r.businessDate)}</span></li>)}
            </ul>
          </Card>
        )}
      </div>
    </>
  )
}

function Planner({ planner }: { planner: PlannerData }) {
  const { owner, filters, selection } = useWorkspace()
  const client = useQueryClient()
  const [propertyId, setPropertyId] = useState(selection?.propertyId ?? '')
  const [values, setValues] = useState<Record<string, string>>(() => Object.fromEntries(planner.inputs.map((i) => [i.name, String(i.value)])))
  const [dropped, setDropped] = useState<ReadonlySet<string>>(new Set())
  const onAsk = useAskAboutMark('Planners')
  const body = (): PlanRequest => ({ propertyId: propertyId || null, values })

  const accept = useMutation({
    mutationFn: (request: { body: PlanRequest; keys: string[] }) => acceptPlan(planner.plannerCode, { ...request.body, keys: request.keys }),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.work(owner) }),
  })
  // The request is kept with the proposal, so what is accepted is what was asked for.
  const propose = useMutation({
    mutationFn: async (request: PlanRequest) => ({ request, data: (await proposePlan(planner.plannerCode, request)).data }),
    onSuccess: () => { setDropped(new Set()); accept.reset() },
  })
  const submit = (e: FormEvent) => { e.preventDefault(); propose.mutate(body()) }
  const data: PlanData | undefined = propose.data?.data
  const keys = data?.proposal.lines.map((l) => l.key).filter((k) => !dropped.has(k)) ?? []
  // The drawer's list tools: ticked lines are the tally, and what could not be satisfied is a list of its own.
  const lineColumns = (data?.proposal.columns ?? []).map((label, i) => ({ key: String(i), label, dataType: 'TEXT' as const }))
  const ticked = (data?.proposal.lines ?? []).filter((l) => !dropped.has(l.key)).map((l) => Object.fromEntries(l.cells.map((cell, i) => [String(i), cell])))
  useReportTicked(data ? 'Plan lines' : null, lineColumns, ticked)
  useReportRows('Could not be satisfied', [{ key: 'label', label: 'What', dataType: 'TEXT' }, { key: 'reason', label: 'Why', dataType: 'TEXT' }], (data?.proposal.unmet ?? []).map((u) => ({ label: u.label, reason: u.reason })))
  const toggle = (key: string) => setDropped((now) => { const next = new Set(now); if (!next.delete(key)) next.add(key); return next })

  return (
    <>
      <Card>
        <p>{planner.description} <span className="muted">Owner: {planner.owner}</span></p>
        <form className="form-flow" onSubmit={submit} noValidate>
          <SelectField label="Property" value={propertyId} emptyLabel={planner.needsProperty ? 'Choose a property' : 'All your properties'}
            options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
          {planner.inputs.map((i) => (
            <Field key={i.name} label={i.label} type="number" min={i.min} max={i.max} value={values[i.name] ?? ''} onChange={(e) => setValues({ ...values, [i.name]: e.target.value })} />
          ))}
          <Button icon={Lightbulb} type="submit" disabled={propose.isPending || (planner.needsProperty && !propertyId)}>Propose</Button>
        </form>
        {propose.isError && <Banner kind="warning" title="No proposal"><p>{saveProblem(propose.error)}</p></Banner>}
      </Card>
      {data && <Picture id="planner-proposal" data={planPicture(data.proposal, dropped)} onAsk={onAsk} />}
      {data && (
        <Card>
          <h2>{data.proposal.goal}</h2>
          <ul className="item__meta">{data.proposal.constraints.map((c) => <li key={c} className="badge badge--neutral">{c}</li>)}</ul>
          {data.proposal.unmet.length > 0 && (
            <Banner kind="warning" title={`Could not be satisfied: ${data.proposal.unmet.length}`}>
              <ul>{data.proposal.unmet.slice(0, 12).map((u, i) => <li key={i}>{u.label}: {u.reason}</li>)}</ul>
            </Banner>
          )}
          {data.proposal.lines.length === 0 ? <p>Nothing to propose.</p> : (
            <ul className="plain">
              {data.proposal.lines.map((line) => (
                <li key={line.key}>
                  <label className="plan-line">
                    <input type="checkbox" checked={!dropped.has(line.key)} onChange={() => toggle(line.key)} disabled={!data.canAccept} />
                    <span className="item__meta">
                      {line.cells.map((cell, i) => <span key={i}><span className="muted">{data.proposal.columns[i]}:</span> {cell}</span>)}
                    </span>
                  </label>
                </li>
              ))}
            </ul>
          )}
          <p className="muted">{data.canAccept ? data.note : 'You can read this proposal but not accept it.'}</p>
          {data.canAccept && data.proposal.lines.length > 0 && !accept.data && (
            <Button icon={Check} disabled={keys.length === 0 || accept.isPending} onClick={() => propose.data && accept.mutate({ body: propose.data.request, keys })}>Accept {keys.length} Lines</Button>
          )}
          {accept.isError && <Banner kind="warning" title="The plan was not saved"><p>{saveProblem(accept.error)}</p></Banner>}
          {accept.data && (
            <div role="status">
              <p>Saved {accept.data.data.saved} lines{accept.data.data.raised > 0 ? `, and ${accept.data.data.raised} records were raised` : ''}.</p>
              {accept.data.data.messages.length > 0 && <ul>{accept.data.data.messages.map((m) => <li key={m}>{m}</li>)}</ul>}
            </div>
          )}
        </Card>
      )}
    </>
  )
}
