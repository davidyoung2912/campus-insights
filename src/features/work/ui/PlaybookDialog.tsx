import { useState } from 'react'
import { createAction } from '../../../shared/api/endpoints'
import type { Level } from '../../../shared/api/types'
import { newId } from '../../../shared/data/newId'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { ListChecks, ListPlus, X } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { playbookCode, playbookProblem, playbookRequests, type PlaybookDraft } from '../logic/playbook'
import { words } from '../logic/workRules'

const LEVELS: readonly Level[] = ['LOW', 'MEDIUM', 'HIGH', 'CRITICAL']

/** One piece of work applied to several properties, tracked together under one initiative code. */
export function PlaybookDialog({ onClose }: { onClose: () => void }) {
  const { filters } = useWorkspace()
  const properties = filters?.properties ?? []
  const [draft, setDraft] = useState<PlaybookDraft>({ title: '', description: '', priority: 'MEDIUM', dueDate: '', propertyIds: [] })
  const [problem, setProblem] = useState<string | null>(null)
  const [done, setDone] = useState<{ code: string; made: number; failed: string[] } | null>(null)
  // One code per open dialog, and one idempotency key per property, so pressing Create again cannot make a second set.
  const [code] = useState(() => playbookCode(new Date().toISOString().slice(0, 10), newId()))
  const run = useWorkMutation(async (d: PlaybookDraft) => {
    const failed: string[] = []
    let made = 0
    for (const request of playbookRequests(d, code)) {
      try {
        await createAction(request, `${code}-${request.propertyId ?? ''}`)
        made++
      } catch {
        failed.push(properties.find((p) => p.propertyId === request.propertyId)?.propertyName ?? 'a property')
      }
    }
    return { code: code, made, failed }
  })
  const set = (patch: Partial<PlaybookDraft>) => setDraft({ ...draft, ...patch })
  const toggle = (id: string) => set({ propertyIds: draft.propertyIds.includes(id) ? draft.propertyIds.filter((x) => x !== id) : [...draft.propertyIds, id] })
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found = playbookProblem(draft)
    setProblem(found)
    if (!found) run.mutate(draft, { onSuccess: setDone })
  }
  return (
    <Dialog title="Apply to several properties" subtext="One piece of work, tracked as one initiative" icon={ListChecks} onClose={onClose}>
      {done ? (
        <>
          <p>{done.made} actions created under <strong>{done.code}</strong>.</p>
          {done.failed.length > 0 && <p role="alert">Not created for: {done.failed.join(', ')}.</p>}
          <div className="dialog__actions"><Button icon={X} onClick={onClose}>Close</Button></div>
        </>
      ) : (
        <form onSubmit={submit} noValidate>
          {problem && <ErrorSummary title="Fix this before saving" errors={[problem]} />}
          <Field label="Title" value={draft.title} maxLength={180} onChange={(e) => set({ title: e.target.value })} required />
          <Field label="Details" value={draft.description} maxLength={1000} onChange={(e) => set({ description: e.target.value })} hint="Optional." />
          <SelectField label="Priority" value={draft.priority} options={LEVELS.map((l) => ({ value: l, label: words(l) }))} onChange={(v) => set({ priority: v as Level })} />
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
      )}
    </Dialog>
  )
}
