import { useId, useState } from 'react'
import type { DataScopeSaved } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Save } from '../../../shared/ui/icons'
import { TEAM_ROLES } from '../../../domain/teamRoles'
import { MAX_DESCRIPTION, MAX_INTENDED_USE, MAX_NAME, MAX_NOTES, requestOf, visibilityChoices } from '../logic/saved'
import { useSaved } from './useSaved'

function LongText({ label, value, max, rows, onChange }: { label: string; value: string; max: number; rows: number; onChange: (v: string) => void }) {
  const id = useId()
  return (
    <div className="field">
      <div className="field__top"><label htmlFor={id}>{label}</label></div>
      <textarea id={id} className="field__input" rows={rows} maxLength={max} value={value} onChange={(e) => onChange(e.target.value)} />
    </div>
  )
}

/** Keeps the arrangement on screen, never its figures. `existing` changes the name, the words kept with it or who can open it. */
export function SaveDialog({ address, suggested, existing, saved, onClose }: {
  address: string; suggested: string; existing?: DataScopeSaved; saved: (id: string) => void; onClose: () => void
}) {
  const { canPublish, save, change } = useSaved()
  const [name, setName] = useState(existing?.name ?? suggested.slice(0, MAX_NAME))
  const [visibility, setVisibility] = useState<string>(existing?.visibility ?? 'PERSONAL')
  const [team, setTeam] = useState(existing?.teamRoleCode ?? '')
  const [description, setDescription] = useState(existing?.description ?? '')
  const [intendedUse, setIntendedUse] = useState(existing?.intendedUse ?? '')
  const [notes, setNotes] = useState(existing?.notes ?? '')
  const ready = name.trim() !== '' && (visibility !== 'TEAM' || team !== '')
  const failed = save.error ?? change.error
  const submit = () => {
    const request = {
      ...(existing ? requestOf(existing) : { kind: 'ANALYSIS' as const, address }),
      name: name.trim(), visibility: visibility as DataScopeSaved['visibility'], teamRoleCode: visibility === 'TEAM' ? team : null,
      description: description.trim() || null, intendedUse: intendedUse.trim() || null, notes: notes.trim() || null,
    }
    const done = { onSuccess: (r: { data: DataScopeSaved }) => { saved(r.data.analysisId); onClose() } }
    if (existing) change.mutate({ id: existing.analysisId, request }, done)
    else save.mutate(request, done)
  }
  return (
    <Dialog title={existing ? 'Details and sharing' : 'Save this analysis'} subtext="It keeps the arrangement, not the figures. Each reader sees their own access." icon={Save} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (ready) submit() }}>
        <Field label="Name" value={name} maxLength={MAX_NAME} required onChange={(e) => setName(e.target.value)} />
        <SelectField label="Who can open it" value={visibility} options={visibilityChoices(canPublish)} onChange={setVisibility} />
        {visibility === 'TEAM' && <SelectField label="Team" value={team} emptyLabel="Choose a team" options={TEAM_ROLES} onChange={setTeam} />}
        <LongText label="Description (optional)" value={description} max={MAX_DESCRIPTION} rows={2} onChange={setDescription} />
        <LongText label="Intended use (optional)" value={intendedUse} max={MAX_INTENDED_USE} rows={2} onChange={setIntendedUse} />
        <LongText label="Notes for readers (optional)" value={notes} max={MAX_NOTES} rows={3} onChange={setNotes} />
        {failed && <Banner kind="danger" title="It was not saved"><p>{saveProblem(failed)}</p></Banner>}
        <div className="work-actions"><Button icon={Save} type="submit" disabled={!ready || save.isPending || change.isPending}>Save</Button></div>
      </form>
    </Dialog>
  )
}
