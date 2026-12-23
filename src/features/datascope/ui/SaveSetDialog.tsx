import { useState } from 'react'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field } from '../../../shared/ui/Field'
import { Layers, Save } from '../../../shared/ui/icons'
import { MIN_IN_SET } from '../logic/sets'
import { useSets } from './useSets'

/** Names some of the properties on screen, to filter any other analysis by. A set holds properties only, never people. */
export function SaveSetDialog({ properties, onClose }: { properties: readonly { id: string; label: string }[]; onClose: () => void }) {
  const { save } = useSets()
  const [name, setName] = useState('')
  const [chosen, setChosen] = useState<ReadonlySet<string>>(new Set())
  const toggle = (id: string) => setChosen((was) => { const next = new Set(was); if (!next.delete(id)) next.add(id); return next })
  return (
    <Dialog title="Save a property set" subtext="Choose properties to look at together." icon={Layers} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); save.mutate({ name, propertyIds: [...chosen] }, { onSuccess: onClose }) }}>
        <Field label="Name" value={name} maxLength={80} required onChange={(e) => setName(e.target.value)} />
        <fieldset className="ds-checks">
          <legend>Properties</legend>
          {properties.map((p) => (
            <label key={p.id}><input type="checkbox" checked={chosen.has(p.id)} onChange={() => toggle(p.id)} /> {p.label}</label>
          ))}
        </fieldset>
        {save.isError && <Banner kind="danger" title="The set was not saved"><p>{saveProblem(save.error)}</p></Banner>}
        <div className="work-actions"><Button icon={Save} type="submit" disabled={chosen.size < MIN_IN_SET || !name.trim() || save.isPending}>Save the set</Button></div>
      </form>
    </Dialog>
  )
}
