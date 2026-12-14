import { useId, useState } from 'react'
import { titleCase } from '../../ui/titleCase'
import { ArrowDown, Pin, ArrowUp, EyeOff, Funnel, Layers, ListOrdered, RotateCcw, SlidersHorizontal, type LucideIcon } from '../../ui/icons'
import { describeFilters, isDefaultFilters, ORDER_LABEL, type FilterCapabilities, type OrderChoice, type ViewFilters } from '../logic/viewFilters'

const ORDER_ICONS: Record<OrderChoice, LucideIcon> = { desc: ArrowDown, asc: ArrowUp, label: ListOrdered }

/** The filter controls for one chart: only what `filterCapabilities` says is honest for its data. Choosing the active order or Top N again clears it. */
export function ChartFilterBar({ title, caps, filters, onChange, notes, remember }: { remember?: { on: boolean; set: (on: boolean) => void }; title: string; caps: FilterCapabilities; filters: ViewFilters; onChange: (next: ViewFilters) => void; notes: readonly string[] }) {
  const id = useId()
  const [open, setOpen] = useState(false)
  const active = describeFilters(filters)
  const set = (patch: Partial<ViewFilters>) => {
    const next: ViewFilters = { ...filters, ...patch }
    if (!next.top) delete next.rest
    for (const k of Object.keys(next) as (keyof ViewFilters)[]) if (next[k] === undefined || next[k] === false) delete next[k]
    onChange(next)
  }
  return (
    <div className="chart__filters">
      <div className="chart__views">
        <button type="button" className="chip" aria-expanded={open} aria-controls={id} onClick={() => setOpen(!open)}>
          <SlidersHorizontal aria-hidden="true" focusable="false" className="btn__icon" />Filters{active && <span className="muted">: {active}</span>}
        </button>
      </div>
      {open && (
        <div id={id} className="chart__views" role="group" aria-label={`Filters for ${title}`}>
          {caps.orders.map((o) => {
            const Icon = ORDER_ICONS[o]
            return <button key={o} type="button" className="chip" aria-pressed={filters.order === o} onClick={() => set({ order: filters.order === o ? undefined : o })}><Icon aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(ORDER_LABEL[o])}</button>
          })}
          {caps.top.map((n) => <button key={n} type="button" className="chip" aria-pressed={filters.top === n} onClick={() => set({ top: filters.top === n ? undefined : n })}><Funnel aria-hidden="true" focusable="false" className="btn__icon" />Top {n}</button>)}
          {caps.rest && filters.top !== undefined && <button type="button" className="chip" aria-pressed={filters.rest === true} onClick={() => set({ rest: !filters.rest })}><Layers aria-hidden="true" focusable="false" className="btn__icon" />Rest as Other</button>}
          {caps.hideEmpty && <button type="button" className="chip" aria-pressed={filters.hideEmpty === true} onClick={() => set({ hideEmpty: !filters.hideEmpty })}><EyeOff aria-hidden="true" focusable="false" className="btn__icon" />Hide Empty</button>}
          {remember && (!isDefaultFilters(filters) || remember.on) && <button type="button" className="chip" aria-pressed={remember.on} onClick={() => remember.set(!remember.on)}><Pin aria-hidden="true" focusable="false" className="btn__icon" />Remember for This Chart</button>}
          <button type="button" className="chip" disabled={isDefaultFilters(filters)} onClick={() => onChange({})}><RotateCcw aria-hidden="true" focusable="false" className="btn__icon" />Reset Filters</button>
        </div>
      )}
      <p className="muted" role="status">{notes.join(' ')}</p>
    </div>
  )
}
