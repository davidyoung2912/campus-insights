import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { createAutomation, dismissAutomationDraft, dryRunAutomation, getAutomations, switchAutomation, useAutomationDraft as createFromDraft } from '../../../shared/api/automationEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { AutomationList, AutomationRequest } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, FlaskConical, Power, PowerOff, Save, Workflow, X, Telescope } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { automationMap, dryRunMap, fireHistory } from '../logic/pictures'

/** The automation builder (industry expansion V7d): when something happens, draft an action and tell a role. A second person switches it on; a person uses each draft. */
export default function AutomationsScreen() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const navigate = useNavigate()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'automations'), queryFn: ({ signal }) => getAutomations(signal) })
  const change = useMutation({ mutationFn: (work: () => Promise<unknown>) => work(), onSettled: () => client.invalidateQueries({ queryKey: queryKeys.work(owner) }) })
  const data = query.data?.data
  const onAsk = useAskAboutMark('Automations')
  return (
    <>
      <PageHeader title="Automations" subtext="When this happens, draft that and tell them" back icon={Workflow} />
      <div className="page">
        {query.isPending && <p role="status">Loading the automations</p>}
        {query.isError && <p role="alert">The automations could not be loaded.</p>}
        {change.isError && <Banner kind="warning" title="Not done"><p>{saveProblem(change.error)}</p></Banner>}
        {data && data.drafts.length > 0 && (
          <Card>
            <h2>Drafted for you to decide</h2>
            <ul className="plain">
              {data.drafts.map((d) => (
                <li key={d.id}>
                  <strong>{d.actionTitle}</strong>, {d.propertyName} <span className="muted">{d.sourceText}. From {d.automationTitle}.</span>
                  {d.checklist.length > 0 && <ul>{d.checklist.map((c) => <li key={c}>{c}</li>)}</ul>}
                  <div className="work-actions">
                    <Button icon={Check} disabled={change.isPending} onClick={() => change.mutate(async () => { const r = await createFromDraft(d.id); void navigate(`/actions/${r.data.actionId}`) })}>Create the Action</Button>
                    <Button icon={X} variant="secondary" disabled={change.isPending} onClick={() => change.mutate(() => dismissAutomationDraft(d.id))}>Set Aside</Button>
                  </div>
                </li>
              ))}
            </ul>
          </Card>
        )}
        {data && <Picture id="automation-map" data={automationMap(data.items)} onAsk={onAsk} />}
        {data && <Picture id="automation-history" data={fireHistory(data.history)} onAsk={onAsk} />}
        {data && (
          <Card>
            <h2>Automations</h2>
            {data.items.length === 0 && <p className="muted">None yet.</p>}
            <ul className="plain">
              {data.items.map((a) => (
                <li key={a.id}>
                  <div className="item-row">
                    <span><strong>{a.title}</strong> <span className={`badge ${a.state === 'ON' ? 'badge--good' : 'badge--neutral'}`}>{a.state === 'ON' ? 'On' : a.state === 'OFF' ? 'Off' : 'Not yet on'}</span></span>
                    {a.canSwitchOn && <Button icon={Power} disabled={change.isPending} onClick={() => change.mutate(() => switchAutomation(a.id, true))}>Switch On</Button>}
                    {a.canSwitchOff && <Button icon={PowerOff} variant="secondary" disabled={change.isPending} onClick={() => change.mutate(() => switchAutomation(a.id, false))}>Switch Off</Button>}
                  </div>
                  <p className="muted">When {a.triggerLabel.toLowerCase()}: draft "{a.actionTitle}" and tell the {a.notifyRoleLabel}. By {a.createdByName}{a.switchedByName ? `, switched by ${a.switchedByName}` : ''}.</p>
                  {a.analysisAddress && <LinkButton icon={Telescope} variant="secondary" to={`/datascope?${a.analysisAddress}`}>Open the analysis</LinkButton>}
                </li>
              ))}
            </ul>
          </Card>
        )}
        {data?.canManage && <Compose data={data} />}
      </div>
    </>
  )
}

function Compose({ data }: { data: AutomationList }) {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const [title, setTitle] = useState('')
  const [trigger, setTrigger] = useState('')
  const [actionTitle, setActionTitle] = useState('')
  const [steps, setSteps] = useState('')
  const [role, setRole] = useState('')
  const body = (): AutomationRequest => {
    const [triggerKind, triggerCode] = trigger.split(':')
    return { title, triggerKind, triggerCode, actionTitle, checklist: steps.split('\n'), notifyRole: role }
  }
  const test = useMutation({ mutationFn: () => dryRunAutomation(body()) })
  const save = useMutation({
    mutationFn: () => createAutomation(body()),
    onSuccess: () => { setTitle(''); setActionTitle(''); setSteps(''); test.reset(); return client.invalidateQueries({ queryKey: queryKeys.work(owner) }) },
  })
  const ready = !!title.trim() && !!trigger && !!actionTitle.trim() && !!role
  const submit = (e: FormEvent) => { e.preventDefault(); save.mutate() }
  const result = test.data?.data
  return (
    <Card>
      <h2>Compose one</h2>
      <form className="form-flow" onSubmit={submit} noValidate>
        <Field label="Name" maxLength={120} value={title} onChange={(e) => setTitle(e.target.value)} />
        <SelectField label="When" value={trigger} emptyLabel="Choose…" options={data.triggers.map((t) => ({ value: `${t.kind}:${t.code}`, label: t.label }))} onChange={(v) => { setTrigger(v); test.reset() }} />
        <Field label="Draft this action" maxLength={160} value={actionTitle} onChange={(e) => setActionTitle(e.target.value)} />
        <label className="field__label" htmlFor="automation-steps">Checklist, one step a line (optional)</label>
        <textarea id="automation-steps" className="field__input" rows={3} value={steps} onChange={(e) => setSteps(e.target.value)} />
        <SelectField label="Tell" value={role} emptyLabel="Choose…" options={data.roles.map((r) => ({ value: r.code, label: r.label }))} onChange={setRole} />
        <div className="button-row">
          <Button icon={FlaskConical} type="button" variant="secondary" disabled={!ready || test.isPending} onClick={() => test.mutate()}>Dry Run</Button>
          <Button icon={Save} type="submit" disabled={!ready || save.isPending}>Save</Button>
        </div>
      </form>
      {result && <Picture id="automation-dry-run" data={dryRunMap(result, data.triggers.find((t) => `${t.kind}:${t.code}` === trigger)?.label ?? 'When', actionTitle, data.roles.find((r) => r.code === role)?.label ?? 'Tell')} />}
      {result && (
        <div role="status">
          <p>In the last {result.days} days it would have fired {result.times} times across {result.properties} properties.</p>
          {result.examples.length > 0 && <ul>{result.examples.map((x, i) => <li key={i}>{x}</li>)}</ul>}
        </div>
      )}
      {(test.isError || save.isError) && <Banner kind="warning" title="Not done"><p>{saveProblem(test.error ?? save.error)}</p></Banner>}
      {save.isSuccess && <p role="status">Saved. Another person switches it on.</p>}
    </Card>
  )
}
