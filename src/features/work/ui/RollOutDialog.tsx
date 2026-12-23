import { useState, type FormEvent } from 'react'
import { createRollOut } from '../../../shared/api/knowledgeEndpoints'
import type { Level } from '../../../shared/api/types'
import { newId } from '../../../shared/data/newId'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { ListChecks, ListPlus, X } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { problemText } from '../logic/problemText'
import { rollOutProblem, type RollOutDraft } from '../logic/rollOut'
import { words } from '../logic/workRules'

const LEVELS: readonly Level[] = ['LOW', 'MEDIUM', 'HIGH', 'CRITICAL']

/** One piece of work applied to several properties: the server makes one action each, all or none. */
export function RollOutDialog({ onClose, onCreated }: { onClose: () => void; onCreated: (rollOutId: string) => void }) {
  const { filters } = useWorkspace()
  const properties = filters?.properties ?? []
  const [draft, setDraft] = useState<RollOutDraft>({ title: '', description: '', priority: 'MEDIUM', dueDate: '', propertyIds: [] })
  const [problem, setProblem] = useState<string | null>(null)
  // One key per open dialog, so pressing Create again cannot make a second set.
  const [key] = useState(newId)
  const run = useWorkMutation((d: RollOutDraft) => createRollOut({ title: d.title.trim(), description: d.description.trim() || undefined, priorityCode: d.priority, dueDate: d.dueDate || undefined, propertyIds: [...d.propertyIds] }, key))
  const set = (patch: Partial<RollOutDraft>) => setDraft({ ...draft, ...patch })
  const toggle = (id: string) => set({ propertyIds: draft.propertyIds.includes(id) ? draft.propertyIds.filter((x) => x !== id) : [...draft.propertyIds, id] })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    const found = rollOutProblem(draft)
    setProblem(found)
    if (!found) run.mutate(draft, { onSuccess: (r) => onCreated(r.data.summary.id) })
  }
  return (
    <Dialog title="Apply to several properties" subtext="One action each, tracked in one grid" icon={ListChecks} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        {problem && <ErrorSummary title="Fix this before saving" errors={[problem]} />}
        {run.isError && <ErrorSummary title="Nothing was created" errors={[problemText(run.error, 'the roll-out')]} />}
        <Field label="Title" value={draft.title} maxLength={180} onChange={(e) => set({ title: e.target.value })} required />
        <Field label="Details" value={draft.description} maxLength={1000} onChange={(e) => set({ description: e.target.value })} hint="Optional." />
        <SelectField label="Priority" value={draft.priority} options={LEVELS.map((l) => ({ value: l, label: words(l) }))} onChange={(v) => set({ priority: v })} />
        <Field label="Due date" type="date" value={draft.dueDate} onChange={(e) => set({ dueDate: e.target.value })} hint="Optional." />
        <fieldset className="check-list">
          <legend>Properties</legend>
          {properties.map((p) => (
            <label key={p.propertyId}>
              <input type="checkbox" checked={draft.propertyIds.includes(p.propertyId)} onChange={() => toggle(p.propertyId)} /> {p.propertyName}
            </label>
          ))}
        </fieldset>
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
          <Button icon={ListPlus} type="submit" disabled={run.isPending}>{run.isPending ? 'Saving' : 'Create actions'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
