import { useRef, useState } from 'react'
import { createException } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { ExceptionCreateRequest, ExceptionDetail, Level } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { OctagonAlert, X, TriangleAlert } from '../../../shared/ui/icons'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { EXCEPTION_TYPES, words } from '../logic/workRules'
import { problemText } from '../logic/problemText'
import { newId } from '../../../shared/data/newId'

const LEVELS: readonly Level[] = ['LOW', 'MEDIUM', 'HIGH', 'CRITICAL']

/** Raise an exception by hand: what kind, how serious, where, and what was found. The kind comes from a fixed list the API also enforces. */
export function NewExceptionDialog({ onClose, onCreated }: { onClose: () => void; onCreated: (e: ExceptionDetail) => void }) {
  const { filters, selection } = useWorkspace()
  const properties = filters?.properties ?? []
  const [type, setType] = useState<string>('OTHER')
  const [severity, setSeverity] = useState<Level>('MEDIUM')
  const [propertyId, setPropertyId] = useState(selection?.propertyId ?? '')
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  // One key per open dialog, so pressing Raise again after a lost response returns the first exception instead of a second.
  const idempotencyKey = useRef(newId())
  const create = useWorkMutation((body: ExceptionCreateRequest) => createException(body, idempotencyKey.current))

  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found: Record<string, string> = {}
    if (!title.trim()) found.title = 'Enter a title.'
    if (!propertyId) found.propertyId = 'Choose a property.'
    setErrors(found)
    if (Object.keys(found).length) return
    create.mutate(
      { exceptionTypeCode: type, severityCode: severity, propertyId, title: title.trim(), description: description.trim() || undefined },
      { onSuccess: (r) => onCreated(r.data) },
    )
  }

  const serverFields = create.error && isApiError(create.error) ? Object.values(create.error.fieldErrors ?? {}).flat() : []
  return (
    <Dialog title="Raise an exception" subtext="Record something that needs attention at a property" icon={OctagonAlert} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        {Object.keys(errors).length > 0 && <ErrorSummary title="Fix these before saving" errors={Object.values(errors)} />}
        <Field label="Title" value={title} maxLength={180} onChange={(e) => setTitle(e.target.value)} error={errors.title} required />
        <SelectField label="Kind" value={type} options={EXCEPTION_TYPES.map((t) => ({ value: t, label: words(t) }))} onChange={setType} />
        <SelectField label="Severity" value={severity} options={LEVELS.map((l) => ({ value: l, label: words(l) }))} onChange={(v) => setSeverity(v as Level)} />
        <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" options={properties.map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
        {errors.propertyId && <p className="field__error">{errors.propertyId}</p>}
        <div className="field">
          <div className="field__top"><label htmlFor="new-exception-desc">What was found</label></div>
          <textarea id="new-exception-desc" className="field__input" rows={3} maxLength={1000} value={description} onChange={(e) => setDescription(e.target.value)} />
        </div>
        {create.isError && (
          <Banner kind="danger" title="The exception was not raised">
            <p>{problemText(create.error, 'raising the exception')}</p>
            {serverFields.length > 0 && <ul>{serverFields.map((m) => <li key={m}>{m}</li>)}</ul>}
          </Banner>
        )}
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
          <Button icon={TriangleAlert} type="submit" disabled={create.isPending}>{create.isPending ? 'Saving' : 'Raise exception'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
