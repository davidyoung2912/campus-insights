import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { queryDataScope } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field } from '../../../shared/ui/Field'
import { Check, Funnel, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { fieldLabel, rowId, rowLabel } from '../logic/result'
import { setFilter, toSpec, type Analysis } from '../logic/spec'
import type { Dataset } from '../logic/types'

/** Chooses the members of one field to keep. The members are what the data holds in the period, under the other filters and the person's own access. */
export function FilterDialog({ d, a, dimension, apply, onClose, run = queryDataScope }: { d: Dataset; a: Analysis; dimension: string; apply: (next: Analysis) => void; onClose: () => void
  /** A team app reads the members through its own route. */
  run?: typeof queryDataScope }) {
  const { owner } = useWorkspace()
  const spec = toSpec({ ...a, rows: [dimension], columns: [], measures: d.measures.slice(0, 1).map((m) => m.code), filters: a.filters.filter((f) => f.dimension !== dimension), sort: undefined, keep: undefined })
  const members = useQuery({ queryKey: queryKeys.team(owner, 'datascope-members', JSON.stringify(spec)), queryFn: ({ signal }) => run(spec, signal) })
  const [chosen, setChosen] = useState<readonly string[]>(a.filters.find((f) => f.dimension === dimension)?.values ?? [])
  const [leaveOut, setLeaveOut] = useState(a.filters.find((f) => f.dimension === dimension)?.exclude ?? false)
  const [find, setFind] = useState('')
  const label = fieldLabel(d, dimension)
  const rows = (members.data?.data.rows ?? []).filter((r) => !r.isOther && rowLabel(r).toLowerCase().includes(find.trim().toLowerCase()))
  const toggle = (key: string) => setChosen(chosen.includes(key) ? chosen.filter((k) => k !== key) : [...chosen, key])
  return (
    <Dialog title={`Filter by ${label}`} subtext="Keep only what is ticked, or leave it out. Nothing ticked keeps everything." icon={Funnel} onClose={onClose}>
      {members.isPending && <Skeleton height="8rem" />}
      {members.isError && <Banner kind="danger" title="The list could not be loaded"><p>{saveProblem(members.error)}</p></Banner>}
      {members.data && (
        <>
          <fieldset className="check-list">
            <legend>What happens to the ticked ones</legend>
            <label><input type="radio" name="ds-filter-mode" checked={!leaveOut} onChange={() => setLeaveOut(false)} /> Keep only these</label>
            <label><input type="radio" name="ds-filter-mode" checked={leaveOut} onChange={() => setLeaveOut(true)} /> Leave these out</label>
          </fieldset>
          <Field label={`Find a ${label.toLowerCase()}`} type="search" value={find} onChange={(e) => setFind(e.target.value)} />
          <fieldset className="check-list ds-members">
            <legend className="visually-hidden">{label}</legend>
            {rows.map((r) => <label key={rowId(r)}><input type="checkbox" checked={chosen.includes(r.path[0]!.key)} onChange={() => toggle(r.path[0]!.key)} /> {rowLabel(r)}</label>)}
            {rows.length === 0 && <p className="muted">Nothing matches.</p>}
          </fieldset>
          <div className="work-actions">
            <Button icon={Check} onClick={() => apply(setFilter(a, dimension, chosen, leaveOut))}>Apply filter</Button>
            <Button icon={X} variant="secondary" onClick={() => apply(setFilter(a, dimension, []))}>Keep everything</Button>
          </div>
        </>
      )}
    </Dialog>
  )
}
