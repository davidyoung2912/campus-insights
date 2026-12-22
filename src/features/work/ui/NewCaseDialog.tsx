import { useQuery } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { createCase, getCaseOptions } from '../../../shared/api/caseEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CaseCreateRequest, CaseDetail } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FolderOpen, X } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { problemText } from '../logic/problemText'

/** Where the case starts from: a record, whose property comes with it, or nothing. */
export interface CaseSource { type: 'EXCEPTION' | 'FINDING' | 'ACTION' | 'REVIEW'; id: string; title: string }

export function NewCaseDialog({ source, initialTitle, onClose, onCreated }: { source?: CaseSource; initialTitle?: string; onClose: () => void; onCreated: (c: CaseDetail) => void }) {
  const { owner, selection } = useWorkspace()
  const options = useQuery({ queryKey: queryKeys.work(owner, 'case-options'), queryFn: ({ signal }) => getCaseOptions(signal) })
  const [templateCode, setTemplate] = useState('')
  const [title, setTitle] = useState((source?.title ?? initialTitle ?? '').slice(0, 160))
  const [propertyId, setProperty] = useState(selection?.propertyId ?? '')
  // The teams a template suggests start ticked; the person decides before anything is created.
  const [duties, setDuties] = useState<string[]>([])
  const create = useWorkMutation((body: CaseCreateRequest) => createCase(body))
  const o = options.data?.data

  const pickTemplate = (code: string) => {
    setTemplate(code)
    const t = o?.templates.find((x) => x.code === code)
    setDuties(t?.duties ?? [])
    if (t && !source) setTitle(t.title)
  }
  const submit = (e: FormEvent) => {
    e.preventDefault()
    create.mutate(
      { title: title.trim(), templateCode: templateCode || undefined, sourceType: source?.type ?? 'SCRATCH', sourceId: source?.id, propertyId: source ? undefined : propertyId || undefined, dutyCodes: duties },
      { onSuccess: (r) => onCreated(r.data) },
    )
  }

  return (
    <Dialog title="Open a case" subtext="For a problem that needs more than one role" icon={FolderOpen} onClose={onClose}>
      {options.isPending && <PageLoading label="Loading" />}
      <form onSubmit={submit} noValidate>
        <SelectField label="Start from a template" value={templateCode} emptyLabel="No template" options={(o?.templates ?? []).map((t) => ({ value: t.code, label: t.label }))} onChange={pickTemplate} />
        <Field label="Title" value={title} maxLength={160} onChange={(e) => setTitle(e.target.value)} required />
        {!source && <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" options={(o?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.name }))} onChange={setProperty} />}
        <fieldset className="field">
          <legend>Bring in the person named for</legend>
          <div className="button-row">
            {(o?.duties ?? []).filter((d) => d.code !== 'GENERAL').map((d) => (
              <label key={d.code} className="check-row">
                <input type="checkbox" checked={duties.includes(d.code)} onChange={(e) => setDuties(e.target.checked ? [...duties, d.code] : duties.filter((x) => x !== d.code))} /> {d.label}
              </label>
            ))}
          </div>
        </fieldset>
        {create.isError && <Banner kind="danger" title="The case was not opened"><p>{problemText(create.error, 'opening the case')}</p></Banner>}
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
          <Button icon={FolderOpen} type="submit" disabled={create.isPending || !title.trim() || (!source && !propertyId)}>{create.isPending ? 'Saving' : 'Open case'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
