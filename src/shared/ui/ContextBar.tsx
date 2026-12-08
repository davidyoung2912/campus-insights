import { useState } from 'react'
import { useWorkspace } from '../workspace/useWorkspace'
import { COMPARISONS, contextItems, contextSummary, freshnessLabel, propertyOptions, regionOptions, termTypeOptions, yearOptions, reconcile, type ContextSelection } from '../context/contextModel'
import { Button } from './Button'
import { Dialog } from './Dialog'
import { SelectField } from './Field'
import { SlidersHorizontal, RotateCcw, Check, X } from './icons'
import { Skeleton } from './Skeleton'

/**
 * The context bar under the top bar: scope, term, comparison and freshness. From tablet width the choices show as a row with a Change button;
 * on a phone it collapses to one chip that opens the same sheet.
 */
export function ContextBar() {
  const { filters, filtersMeta, selection, status, refetch, usesContext } = useWorkspace()
  const [open, setOpen] = useState(false)

  if (!usesContext) return null
  if (status.filters === 'error') {
    return (
      <div className="context-bar" role="status">
        <span>The filters could not load.</span>
        <Button icon={RotateCcw} variant="tertiary" onClick={refetch}>Try again</Button>
      </div>
    )
  }
  if (!filters || !selection) return <div className="context-bar" role="status"><span className="visually-hidden">Loading filters</span><Skeleton height="2rem" width="16rem" /></div>

  return (
    <div className="context-bar">
      <ul className="context-bar__items" aria-label="Current view">
        {contextItems(selection, filters).map((i) => (
          <li key={i.key} className="context-bar__item"><span className="context-bar__label">{i.label}</span> <strong>{i.value}</strong></li>
        ))}
      </ul>
      <button type="button" className="context-bar__chip" aria-haspopup="dialog" onClick={() => setOpen(true)}>
        <SlidersHorizontal aria-hidden="true" />
        <span className="context-bar__summary">{contextSummary(selection, filters)}</span>
        <span className="context-bar__change">Change view</span>
      </button>
      <span className="context-bar__fresh">{freshnessLabel(filtersMeta?.dataStatus ?? 'CURRENT', filtersMeta?.asOfUtc ?? filtersMeta?.generatedAtUtc)}</span>
      {open && <ContextSheet onClose={() => setOpen(false)} />}
    </div>
  )
}

/** The editor for the selection. Changes apply when "Apply" is pressed; Close leaves the view as it was. */
function ContextSheet({ onClose }: { onClose: () => void }) {
  const { filters, selection, setSelection } = useWorkspace()
  const [draft, setDraft] = useState<ContextSelection | null>(selection)
  if (!filters || !draft) return null
  const set = (patch: Partial<ContextSelection>) => setDraft(reconcile({ ...draft, ...patch }, filters))
  return (
    <Dialog title="Change view" subtext="Choose the region, property, term and comparison you are looking at" icon={SlidersHorizontal} onClose={onClose}>
      <form onSubmit={(e) => { e.preventDefault(); setSelection(draft); onClose() }}>
        <SelectField label="Region" value={draft.regionId ?? ''} emptyLabel="All regions" options={regionOptions(filters)} onChange={(v) => set({ regionId: v || undefined, propertyId: undefined })} />
        <SelectField label="Property" value={draft.propertyId ?? ''} emptyLabel="All properties" options={propertyOptions(filters, draft.regionId)} onChange={(v) => set({ propertyId: v || undefined })} />
        <SelectField label="Academic year" value={draft.academicYearId ?? ''} options={yearOptions(filters)} onChange={(v) => set({ academicYearId: v })} />
        <SelectField label="Term" value={draft.termType} options={termTypeOptions(filters, draft.academicYearId)} onChange={(v) => set({ termType: v })} />
        <SelectField label="Comparison" value={draft.comparison} options={COMPARISONS} onChange={(v) => set({ comparison: v === 'NONE' ? 'NONE' : 'PRIOR_YEAR' })} />
        <div className="button-row">
          <Button icon={Check} type="submit">Apply</Button>
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}
