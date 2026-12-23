import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { createAutomation, dryRunAutomation, getAutomations } from '../../../shared/api/automationEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { AutomationRequest } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Eye, FlaskConical, Save, Workflow } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { limitFrom, toWatch, type Measure } from '../logic/followUp'
import type { Analysis } from '../logic/spec'

/** "Watch this" (DS9): drafts an automation on a figure of this analysis. It drafts and tells only, and another person switches it on. */
export function WatchDialog({ a, measures, address, onClose }: { a: Analysis; measures: Measure[]; address: string; onClose: () => void }) {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const automations = useQuery({ queryKey: queryKeys.work(owner, 'automations'), queryFn: ({ signal }) => getAutomations(signal) })
  const [code, setCode] = useState(measures[0]?.code ?? '')
  const [direction, setDirection] = useState<'ABOVE' | 'BELOW'>(measures[0]?.better === 'HIGHER' ? 'BELOW' : 'ABOVE')
  const [limit, setLimit] = useState('')
  const [actionTitle, setActionTitle] = useState('')
  const [steps, setSteps] = useState('')
  const [role, setRole] = useState('')
  const measure = measures.find((m) => m.code === code)
  const threshold = measure ? limitFrom(measure.unit, limit) : undefined
  const name = measure ? `${measure.label} ${direction === 'ABOVE' ? 'above' : 'below'} ${limit.trim()}${measure.unit === 'PERCENT' && !limit.includes('%') ? '%' : ''}` : ''
  const body = (): AutomationRequest => ({
    title: name, actionTitle, checklist: steps.split('\n'), notifyRole: role,
    watch: toWatch(a, code, direction, threshold ?? 0, address),
  })
  const test = useMutation({ mutationFn: () => dryRunAutomation(body()) })
  const save = useMutation({ mutationFn: () => createAutomation(body()), onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.work(owner) }) })
  const ready = threshold !== undefined && !!actionTitle.trim() && !!role
  const changed = () => { test.reset(); save.reset() }
  const result = test.data?.data
  return (
    <Dialog title="Watch this" subtext="Checks each property over the latest whole month. It drafts an action and tells a role; another person switches it on." icon={Eye} onClose={onClose}>
      <form className="form-flow" onSubmit={(e: FormEvent) => { e.preventDefault(); if (ready) save.mutate() }} noValidate>
        <SelectField label="Figure" value={code} options={measures.map((m) => ({ value: m.code, label: m.label }))} onChange={(v) => { setCode(v); changed() }} />
        <SelectField label="Tell me when it is" value={direction} options={[{ value: 'ABOVE', label: 'Above' }, { value: 'BELOW', label: 'Below' }]} onChange={(v) => { setDirection(v as 'ABOVE' | 'BELOW'); changed() }} />
        <Field label="Limit" inputMode="decimal" hint={measure?.unit === 'PERCENT' ? 'In percent, for example 92.' : 'A number.'} value={limit} onChange={(e) => { setLimit(e.target.value); changed() }}
          error={limit.trim() && threshold === undefined ? 'Enter a number.' : undefined} />
        <Field label="Draft this action" maxLength={160} value={actionTitle} onChange={(e) => { setActionTitle(e.target.value); changed() }} />
        <label className="field__label" htmlFor="watch-steps">Checklist, one step a line (optional)</label>
        <textarea id="watch-steps" className="field__input" rows={3} value={steps} onChange={(e) => setSteps(e.target.value)} />
        <SelectField label="Tell" value={role} emptyLabel="Choose…" options={(automations.data?.data.roles ?? []).map((r) => ({ value: r.code, label: r.label }))} onChange={(v) => { setRole(v); changed() }} />
        <p className="muted">The filters on screen apply; filters on time do not. Only people who may see the figure see what it drafts.</p>
        <div className="work-actions">
          <Button icon={FlaskConical} variant="secondary" disabled={!ready || test.isPending} onClick={() => test.mutate()}>Dry Run</Button>
          <Button icon={Save} type="submit" disabled={!ready || save.isPending || save.isSuccess}>Save the watch</Button>
        </div>
      </form>
      {result && (
        <div role="status">
          <p>Over the last three whole months it would have drafted {result.times} times across {result.properties} properties.</p>
          {result.examples.length > 0 && <ul>{result.examples.map((x) => <li key={x}>{x}</li>)}</ul>}
        </div>
      )}
      {(test.isError || save.isError) && <Banner kind="warning" title="Not done"><p>{saveProblem(test.error ?? save.error)}</p></Banner>}
      {save.isSuccess && (
        <>
          <p role="status">Saved. Another person switches it on.</p>
          <LinkButton icon={Workflow} variant="secondary" to="/work/automations">Automations</LinkButton>
        </>
      )}
    </Dialog>
  )
}
