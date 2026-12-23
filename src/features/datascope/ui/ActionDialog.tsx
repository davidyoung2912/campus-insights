import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useRef, useState, type FormEvent } from 'react'
import { createAction } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ActionItem, Level } from '../../../shared/api/types'
import { newId } from '../../../shared/data/newId'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ListChecks, ListPlus } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

const PRIORITIES: readonly { value: Level; label: string }[] = [
  { value: 'LOW', label: 'Low' }, { value: 'MEDIUM', label: 'Medium' }, { value: 'HIGH', label: 'High' }, { value: 'CRITICAL', label: 'Critical' },
]

/** "Create action" from a result (DS9). The action is the person's own, at one property, and links back to the analysis. */
export function ActionDialog({ draft, analysisAddress, onCreated, onClose }: {
  draft: { title: string; details: string; propertyId?: string }; analysisAddress: string; onCreated: (a: ActionItem) => void; onClose: () => void
}) {
  const { owner, filters, selection, user } = useWorkspace()
  const client = useQueryClient()
  const [title, setTitle] = useState(draft.title)
  const [details, setDetails] = useState(draft.details)
  const [propertyId, setPropertyId] = useState(draft.propertyId ?? selection?.propertyId ?? '')
  const [priority, setPriority] = useState<Level>('MEDIUM')
  const [dueDate, setDueDate] = useState('')
  // One key per open dialog: pressing Create again after a lost response returns the first action instead of making a second.
  const key = useRef(newId())
  const create = useMutation({
    mutationFn: () => createAction({ title: title.trim(), description: details.trim() || undefined, priorityCode: priority, dueDate: dueDate || undefined, propertyId, assignedToUserId: user?.userId, analysisAddress }, key.current),
    onSuccess: (r) => { void client.invalidateQueries({ queryKey: queryKeys.work(owner) }); onCreated(r.data) },
  })
  const ready = !!title.trim() && !!propertyId
  return (
    <Dialog title="New action" subtext="It links back to this analysis. Each reader opens it under their own access." icon={ListChecks} onClose={onClose}>
      <form className="form-flow" onSubmit={(e: FormEvent) => { e.preventDefault(); if (ready) create.mutate() }} noValidate>
        <Field label="Title" value={title} maxLength={180} required onChange={(e) => setTitle(e.target.value)} />
        <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
        <label className="field__label" htmlFor="ds-action-details">Details</label>
        <textarea id="ds-action-details" className="field__input" rows={4} maxLength={1000} value={details} onChange={(e) => setDetails(e.target.value)} />
        <SelectField label="Priority" value={priority} options={PRIORITIES.map((p) => ({ ...p }))} onChange={(v) => setPriority(v as Level)} />
        <Field label="Due date" type="date" hint="Optional. Today or later." value={dueDate} onChange={(e) => setDueDate(e.target.value)} />
        {create.isError && <Banner kind="danger" title="The action was not created"><p>{saveProblem(create.error)}</p></Banner>}
        <div className="work-actions"><Button icon={ListPlus} type="submit" disabled={!ready || create.isPending}>Create action</Button></div>
      </form>
    </Dialog>
  )
}
