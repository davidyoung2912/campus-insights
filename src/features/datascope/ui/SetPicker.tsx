import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { SelectField } from '../../../shared/ui/Field'
import { Trash2 } from '../../../shared/ui/icons'
import { appliedSet, applySet } from '../logic/sets'
import type { Analysis } from '../logic/spec'
import { useSets } from './useSets'

/** Filters the analysis to a saved set, and deletes the one in force. Nothing is shown until a set has been saved. */
export function SetPicker({ a, change }: { a: Analysis; change: (next: Analysis) => void }) {
  const { sets, remove } = useSets()
  if (sets.length === 0) return null
  const current = appliedSet(a, sets)
  const pick = (id: string) => {
    const set = sets.find((s) => s.setId === id)
    change(set ? applySet(a, set) : { ...a, filters: a.filters.filter((f) => f.dimension !== 'PROPERTY') })
  }
  return (
    <>
      <SelectField label="Property set" value={current?.setId ?? ''} emptyLabel="None" options={sets.map((s) => ({ value: s.setId, label: `${s.name} (${s.properties.length})` }))} onChange={pick} />
      {current && <div className="work-actions"><Button icon={Trash2} variant="secondary" disabled={remove.isPending} onClick={() => remove.mutate(current.setId)}>Delete this set</Button></div>}
      {remove.isError && <Banner kind="danger" title="The set was not deleted"><p>{saveProblem(remove.error)}</p></Banner>}
    </>
  )
}
