import { useRef, useState } from 'react'
import { createAction, watchActionOutcome } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { ActionCreateRequest, ActionItem, Level } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { ListChecks, X, ListPlus } from '../../../shared/ui/icons'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAssignees, useWorkMutation } from '../hooks/useWork'
import { isInitiativeCode, isValidDueDate, parseAmount, words } from '../logic/workRules'
import { problemText } from '../logic/problemText'
import { newId } from '../../../shared/data/newId'

const LEVELS: readonly Level[] = ['LOW', 'MEDIUM', 'HIGH', 'CRITICAL']
/** The select's value for "me" and for "nobody"; every other value is a user's public id. */
const ME = 'me'
const NOBODY = 'nobody'
const todayIso = () => new Date().toISOString().slice(0, 10)

interface Props {
  onClose: () => void
  onCreated: (a: ActionItem) => void
  /** Pre-fills from an exception: the property is fixed and the action links to it. */
  fromException?: { exceptionId: string; propertyId?: string; title: string }
  /** A drafted title (from Winston's suggestion). The person reviews and saves; nothing is created until they do. */
  draftTitle?: string
  /** Text and a due date that come with a recommended step. Also only a draft; the due date is used only if it is not in the past. */
  draftDetails?: string
  draftDue?: string
  /** The measure this step re-measures. When present the person can leave the watch on; the server reads the baseline itself. */
  watch?: { metricCode: string; playbookCode?: string }
}

/** Create an action. The title, priority and property are required; the owner can be you, nobody, or anyone who can see the property. */
export function NewActionDialog({ onClose, onCreated, fromException, draftTitle, draftDetails, draftDue, watch }: Props) {
  const { filters, selection, user } = useWorkspace()
  const properties = filters?.properties ?? []
  const [title, setTitle] = useState(fromException ? `Follow up: ${fromException.title}`.slice(0, 200) : (draftTitle ?? '').slice(0, 200))
  const [description, setDescription] = useState((draftDetails ?? '').slice(0, 2000))
  const [priority, setPriority] = useState<Level>('MEDIUM')
  const [dueDate, setDueDate] = useState(draftDue && isValidDueDate(draftDue, todayIso()) ? draftDue : '')
  const [propertyId, setPropertyId] = useState(fromException?.propertyId ?? selection?.propertyId ?? '')
  const [assignee, setAssignee] = useState<string>(ME)
  const [initiative, setInitiative] = useState('')
  const [planGoal, setPlanGoal] = useState('')
  const [expected, setExpected] = useState('')
  const [watching, setWatching] = useState(true)
  const assignees = useAssignees(propertyId)
  // One key per open dialog: pressing Create again after a lost response returns the first action instead of making a second.
  const idempotencyKey = useRef(newId())
  const [errors, setErrors] = useState<Record<string, string>>({})
  const create = useWorkMutation((body: ActionCreateRequest) => createAction(body, idempotencyKey.current))

  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found: Record<string, string> = {}
    if (!title.trim()) found.title = 'Enter a title.'
    if (!propertyId) found.propertyId = 'Choose a property.'
    if (!isValidDueDate(dueDate, todayIso())) found.dueDate = 'Use a date that is today or later.'
    if (!isInitiativeCode(initiative)) found.initiative = 'Use letters, digits, hyphens or underscores.'
    const amount = parseAmount(expected)
    if (!amount.ok) found.expected = 'Enter a number such as 12500, or leave it blank.'
    setErrors(found)
    if (Object.keys(found).length || !amount.ok) return
    create.mutate(
      { initiativeCode: initiative.trim() || undefined, planGoal: planGoal.trim() || undefined, expectedOutcomeAmount: amount.value, title: title.trim(), description: description.trim() || undefined, priorityCode: priority, dueDate: dueDate || undefined, propertyId, exceptionId: fromException?.exceptionId, assignedToUserId: assignee === ME ? user?.userId : assignee === NOBODY ? undefined : assignee },
      {
        onSuccess: async (r) => {
          // The watch is a second, separate write. If it fails the action still exists and its page says it is not being watched.
          if (watch && watching) await watchActionOutcome(r.data.actionId, watch).catch(() => undefined)
          onCreated(r.data)
        },
      },
    )
  }

  const serverFields = create.error && isApiError(create.error) ? Object.values(create.error.fieldErrors ?? {}).flat() : []
  return (
    <Dialog title="New action" subtext="Give a piece of follow-up work an owner and a due date" icon={ListChecks} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        {Object.keys(errors).length > 0 && <ErrorSummary title="Fix these before saving" errors={Object.values(errors)} />}
        <Field label="Title" hint="Say what will be done, for example: Call the vendor about the turn backlog." value={title} maxLength={200} onChange={(e) => setTitle(e.target.value)} error={errors.title} required />
        <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" disabled={!!fromException?.propertyId} options={properties.map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={(v) => { setPropertyId(v); setAssignee(ME) }} />
        {errors.propertyId && <p className="field__error">{errors.propertyId}</p>}
        <SelectField label="Priority" value={priority} options={LEVELS.map((l) => ({ value: l, label: words(l) }))} onChange={(v) => setPriority(v as Level)} />
        <Field label="Due date" type="date" min={todayIso()} value={dueDate} onChange={(e) => setDueDate(e.target.value)} error={errors.dueDate} hint="Optional." />
        <div className="field">
          <div className="field__top"><label htmlFor="new-action-desc">Details</label></div>
          <p id="new-action-desc-hint" className="field__hint">Optional. What was seen, and what done looks like.</p>
          <textarea id="new-action-desc" aria-describedby="new-action-desc-hint" className="field__input" rows={3} maxLength={2000} value={description} onChange={(e) => setDescription(e.target.value)} />
        </div>
        <Field label="Initiative code" hint="Optional. Links the action to a business-plan initiative." value={initiative} maxLength={60} onChange={(e) => setInitiative(e.target.value)} error={errors.initiative} />
        <Field label="Plan goal" hint="Optional." value={planGoal} maxLength={200} onChange={(e) => setPlanGoal(e.target.value)} />
        <Field label="Expected financial outcome" hint="Optional, in the property's currency." value={expected} onChange={(e) => setExpected(e.target.value)} error={errors.expected} />
        <SelectField
          label="Owner"
          value={assignee}
          options={[
            { value: ME, label: 'Me' },
            { value: NOBODY, label: 'Not assigned' },
            ...(assignees.data?.data ?? []).filter((p) => p.userId !== user?.userId).map((p) => ({ value: p.userId, label: p.displayName })),
          ]}
          onChange={setAssignee}
        />
        {watch && (
          <label className="field__check">
            <input type="checkbox" checked={watching} onChange={(e) => setWatching(e.target.checked)} /> Re-measure {watch.metricCode} when the review period ends and record whether the gap closed
          </label>
        )}
        {create.isError && (
          <Banner kind="danger" title="The action was not created">
            <p>{problemText(create.error, 'creating the action')}</p>
            {serverFields.length > 0 && <ul>{serverFields.map((m) => <li key={m}>{m}</li>)}</ul>}
          </Banner>
        )}
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
          <Button icon={ListPlus} type="submit" disabled={create.isPending}>{create.isPending ? 'Saving' : 'Create action'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
