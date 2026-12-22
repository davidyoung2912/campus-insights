import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { declareIncident } from '../../../shared/api/incidentEndpoints'
import type { IncidentList } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { EMERGENCY_NOTE } from '../../../shared/coordination/ui/Incidents'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Siren, X } from '../../../shared/ui/icons'

export function DeclareIncidentDialog({ options: o, onClose, onDeclared }: { options: IncidentList; onClose: () => void; onDeclared: (id: string) => void }) {
  const client = useQueryClient()
  const [type, setType] = useState(o.types[0]?.code ?? '')
  const [severity, setSeverity] = useState('SERIOUS')
  const [title, setTitle] = useState('')
  const [chosen, setChosen] = useState<string[]>([])
  const declare = useMutation({
    mutationFn: () => declareIncident({ type, severity, title: title.trim(), propertyIds: chosen }),
    onSuccess: (r) => { void client.invalidateQueries({ queryKey: ['incidents'] }); onDeclared(r.data.summary.id) },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    declare.mutate()
  }
  return (
    <Dialog title="Declare an incident" subtext={EMERGENCY_NOTE} icon={Siren} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <SelectField label="What kind" value={type} options={o.types.map((t) => ({ value: t.code, label: t.label }))} onChange={setType} />
        <SelectField label="How serious" value={severity} options={o.severities.map((t) => ({ value: t.code, label: t.label }))} onChange={setSeverity} />
        <Field label="What is happening" value={title} maxLength={80} onChange={(e) => setTitle(e.target.value)} required />
        <fieldset className="stack">
          <legend>Properties affected</legend>
          {o.properties.map((p) => (
            <label className="check-row" key={p.id}>
              <input type="checkbox" checked={chosen.includes(p.id)} onChange={(e) => setChosen(e.target.checked ? [...chosen, p.id] : chosen.filter((x) => x !== p.id))} /> {p.name}
            </label>
          ))}
        </fieldset>
        {declare.isError && <Banner kind="danger" title="The incident was not declared"><p>{coordinationProblem(declare.error)}</p></Banner>}
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
          <Button icon={Siren} type="submit" disabled={declare.isPending || !title.trim() || chosen.length === 0}>{declare.isPending ? 'Declaring' : 'Declare'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
