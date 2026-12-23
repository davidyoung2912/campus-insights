import { useState } from 'react'
import type { DataScopeSaved } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Save } from '../../../shared/ui/icons'
import { MAX_NAME, visibilityChoices } from '../logic/saved'
import { useSaved } from './useSaved'

/** Keeps the arrangement on screen, never its figures. `existing` changes the name or who can open it. */
export function SaveDialog({ address, suggested, existing, saved, onClose }: {
  address: string; suggested: string; existing?: DataScopeSaved; saved: (id: string) => void; onClose: () => void
}) {
  const { canPublish, save, change } = useSaved()
  const [name, setName] = useState(existing?.name ?? suggested.slice(0, MAX_NAME))
  const [visibility, setVisibility] = useState<string>(existing?.visibility ?? 'PERSONAL')
  const failed = save.error ?? change.error
  const submit = () => {
    const request = {
      name: name.trim(), visibility: visibility as DataScopeSaved['visibility'],
      kind: existing?.kind ?? 'ANALYSIS' as const, address: existing ? existing.address : address, steps: existing?.kind === 'STORY' ? existing.steps : undefined,
    }
    const done = { onSuccess: (r: { data: DataScopeSaved }) => { saved(r.data.analysisId); onClose() } }
    if (existing) change.mutate({ id: existing.analysisId, request }, done)
    else save.mutate(request, done)
  }
  return (
    <Dialog title={existing ? 'Name and sharing' : 'Save this analysis'} subtext="It keeps the arrangement, not the figures. Each reader sees their own access." icon={Save} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (name.trim()) submit() }}>
        <Field label="Name" value={name} maxLength={MAX_NAME} required onChange={(e) => setName(e.target.value)} />
        <SelectField label="Who can open it" value={visibility} options={visibilityChoices(canPublish)} onChange={setVisibility} />
        {failed && <Banner kind="danger" title="It was not saved"><p>{saveProblem(failed)}</p></Banner>}
        <div className="work-actions"><Button icon={Save} type="submit" disabled={!name.trim() || save.isPending || change.isPending}>Save</Button></div>
      </form>
    </Dialog>
  )
}
