import { useEffect, useRef, useState, type DragEvent } from 'react'
import type { DataScopeLimits } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ArrowDown, ArrowLeftRight, ArrowUp, CalendarDays, ChevronDown, CircleHelp, Columns2, Funnel, List, X } from '../../../shared/ui/icons'
import { matches } from '../logic/fields'
import { quickPeriods } from '../logic/periods'
import { governanceLine } from '../logic/saved'
import { formatDate } from '../../../shared/widgets/logic/format'
import { fieldLabel } from '../logic/result'
import { canPlace, place, removeField, setFilter, shift, toggleMeasure, type Analysis, type Zone } from '../logic/spec'
import { KeepRows } from './KeepRows'
import type { Dataset } from '../logic/types'

const GROUPS = [['WHERE', 'Where'], ['WHEN', 'When'], ['WHAT', 'What'], ['WHO', 'Who does it']] as const
const BASIS: Readonly<Record<string, string>> = { OPENED: 'Date opened', COMPLETED: 'Date completed', MONTH: 'Accounting month', INQUIRY: 'First inquiry', EVENT: 'Event date', STARTED: 'Start date', READY: 'Date ready', MOVE_OUT: 'Move-out date', SIGNED: 'Date signed', START: 'Lease start', ACTIVITY: 'Activity date', SNAPSHOT: 'Snapshot date', BASELINE: 'Baseline date', WEEK: 'Week', INCIDENT: 'Incident date', DUE: 'Due date' }
const DRAG = 'text/x-datascope-field'

interface ShelfProps {
  d: Dataset
  a: Analysis
  limits: DataScopeLimits
  /** The period the answer covers, to show in the date boxes before one is chosen. */
  period?: { from: string; to: string }
  /** The date the quick periods count back from. */
  asOf?: string
  change: (next: Analysis, replace?: boolean) => void
  onFilter: (dimension: string) => void
}

/** Rows, columns, figures, filters and the fields to choose from. Every move has a button; dragging is an extra. */
export function Shelf({ d, a, limits, period, asOf, change, onFilter }: ShelfProps) {
  const [find, setFind] = useState('')
  const figures = d.measures.filter((m) => matches(find, m.label))
  const found = d.dimensions.filter((x) => matches(find, x.label, x.synonyms))
  const [open, setOpen] = useState<string | null>(null)
  // A move takes away the button that made it, so focus follows the field to where it now is.
  const root = useRef<HTMLDivElement>(null)
  const moved = useRef<string | null>(null)
  const focusField = (code: string) => root.current?.querySelector<HTMLElement>(`[data-field="${code}"]`)?.focus()
  const act = (next: Analysis, code: string) => { moved.current = code; setOpen(null); change(next) }
  const shape = `${a.rows.join()}/${a.columns.join()}`
  useEffect(() => {
    if (!moved.current) return
    focusField(moved.current)
    moved.current = null
  }, [shape])
  // The filter dialog gives focus back to what was focused when it opened, so that has to be a button that stays.
  const filter = (code: string) => { focusField(code); setOpen(null); onFilter(code) }
  const toggle = (id: string) => setOpen(open === id ? null : id)
  // Escape closes an open chip menu first; inside the phone's sheet it must not close the sheet with it, so it is caught on the way down.
  useEffect(() => {
    if (!open) return
    const close = (e: KeyboardEvent) => { if (e.key === 'Escape') { e.stopPropagation(); e.preventDefault(); setOpen(null) } }
    // On the window, so it runs before a dialog's own listener on the document.
    window.addEventListener('keydown', close, true)
    return () => window.removeEventListener('keydown', close, true)
  }, [open])
  const drop = (zone: Zone) => ({
    onDragOver: (e: DragEvent) => { if (e.dataTransfer.types.includes(DRAG)) e.preventDefault() },
    onDrop: (e: DragEvent) => { const code = e.dataTransfer.getData(DRAG); if (code) { e.preventDefault(); act(place(a, code, zone, limits), code) } },
  })
  const drag = (code: string) => ({ draggable: true, onDragStart: (e: DragEvent) => e.dataTransfer.setData(DRAG, code) })

  const zone = (z: Zone, title: string, max: number) => (
    <section className="ds-zone" aria-label={title} {...drop(z)}>
      <h3>{title} <span className="muted">{a[z].length} of {max}</span></h3>
      {a[z].length === 0 && <p className="muted">None. Add a field below.</p>}
      <ul className="plain ds-chips">
        {a[z].map((code, i) => {
          const id = `${z}:${code}`
          const label = fieldLabel(d, code)
          const other: Zone = z === 'rows' ? 'columns' : 'rows'
          return (
            <li key={code}>
              <button type="button" className="chip" data-field={code} aria-expanded={open === id} onClick={() => toggle(id)} {...drag(code)}>
                <ChevronDown aria-hidden="true" focusable="false" className="btn__icon" />{label}
              </button>
              {open === id && (
                <div className="ds-menu" role="group" aria-label={`Change ${label}`}>
                  <Button icon={ArrowLeftRight} variant="secondary" disabled={!canPlace(a, code, other, limits)} onClick={() => act(place(a, code, other, limits), code)}>Move to {other}</Button>
                  <Button icon={ArrowUp} variant="secondary" disabled={i === 0} onClick={() => act(shift(a, code, -1), code)}>Earlier</Button>
                  <Button icon={ArrowDown} variant="secondary" disabled={i === a[z].length - 1} onClick={() => act(shift(a, code, 1), code)}>Later</Button>
                  <Button icon={Funnel} variant="secondary" onClick={() => filter(code)}>Filter</Button>
                  <Button icon={X} variant="secondary" onClick={() => act(removeField(a, code), code)}>Remove</Button>
                </div>
              )}
            </li>
          )
        })}
      </ul>
    </section>
  )

  return (
    <div ref={root} className="ds-shelf">
      {zone('rows', 'Rows', limits.maxRowDimensions)}
      {zone('columns', 'Columns', limits.maxColumnDimensions)}

      <div>
        <Field label="Find a field or figure" type="search" value={find} onChange={(e) => setFind(e.target.value)} />
        {find.trim() && <p className="muted" role="status">{found.length} {found.length === 1 ? 'field' : 'fields'} and {figures.length} {figures.length === 1 ? 'figure' : 'figures'} match.</p>}
      </div>

      <fieldset className="ds-zone check-list">
        <legend>Figures</legend>
        {figures.map((m) => {
          const on = a.measures.includes(m.code)
          return (
            <label key={m.code} title={m.formula}>
              <input type="checkbox" checked={on} disabled={(on && a.measures.length === 1) || (!on && a.measures.length >= limits.maxMeasures)} onChange={() => change(toggleMeasure(a, m.code, limits))} /> {m.label}
            </label>
          )
        })}
        {figures.some((m) => m.formula) && (
          <details className="ds-defs">
            <summary><CircleHelp aria-hidden="true" focusable="false" className="btn__icon" />What these figures mean</summary>
            <dl>
              {figures.filter((m) => m.formula).map((m) => <div key={m.code}><dt>{m.label}</dt><dd>{m.formula}</dd>
                {m.governance && <dd className="muted">{governanceLine(m.governance, formatDate)}</dd>}
                {m.governance?.limitations.map((l) => <dd key={l} className="muted">{l}</dd>)}
              </div>)}
            </dl>
          </details>
        )}
      </fieldset>

      <section className="ds-zone" aria-label="Filters">
        <h3>Filters</h3>
        {a.filters.length === 0 && <p className="muted">None. Choose a field below to filter by it.</p>}
        <ul className="plain ds-chips">
          {a.filters.map((f) => (
            <li key={f.dimension}>
              <button type="button" className="chip" onClick={() => onFilter(f.dimension)}><Funnel aria-hidden="true" focusable="false" className="btn__icon" />{fieldLabel(d, f.dimension)}: {f.values.length} {f.exclude ? 'left out' : 'chosen'}</button>
              <button type="button" className="chip" aria-label={`Clear the ${fieldLabel(d, f.dimension)} filter`} onClick={() => change(setFilter(a, f.dimension, []))}><X aria-hidden="true" focusable="false" className="btn__icon" />Clear</button>
            </li>
          ))}
        </ul>
      </section>

      <KeepRows d={d} a={a} change={change} />

      <section className="ds-zone" aria-label="Fields">
        <h3>Fields</h3>
        {GROUPS.map(([group, title]) => {
          const fields = found.filter((x) => x.group === group)
          return fields.length > 0 && (
            <div key={group}>
              <h4>{title}</h4>
              <ul className="plain ds-chips">
                {fields.map((x) => {
                  const id = `field:${x.code}`
                  return (
                    <li key={x.code}>
                      <button type="button" className="chip" data-field={x.code} aria-expanded={open === id} onClick={() => toggle(id)} {...drag(x.code)}>
                        <ChevronDown aria-hidden="true" focusable="false" className="btn__icon" />{x.label}
                      </button>
                      {open === id && (
                        <div className="ds-menu" role="group" aria-label={`Use ${x.label}`}>
                          <Button icon={List} variant="secondary" disabled={!canPlace(a, x.code, 'rows', limits)} onClick={() => act(place(a, x.code, 'rows', limits), x.code)}>Add to rows</Button>
                          <Button icon={Columns2} variant="secondary" disabled={!canPlace(a, x.code, 'columns', limits)} onClick={() => act(place(a, x.code, 'columns', limits), x.code)}>Add to columns</Button>
                          <Button icon={Funnel} variant="secondary" onClick={() => filter(x.code)}>Filter</Button>
                        </div>
                      )}
                    </li>
                  )
                })}
              </ul>
            </div>
          )
        })}
      </section>

      <section className="ds-zone" aria-label="Sort">
        <h3>Sort</h3>
        <SelectField label="Order rows by" value={a.sort ? `${a.sort.measure}:${a.sort.direction}` : ''} emptyLabel="Usual order"
          options={d.measures.filter((m) => a.measures.includes(m.code)).flatMap((m) => [{ value: `${m.code}:DESC`, label: `${m.label}, largest first` }, { value: `${m.code}:ASC`, label: `${m.label}, smallest first` }])}
          onChange={(v) => { const [measure, direction] = v.split(':'); change({ ...a, sort: measure ? { measure, direction: direction === 'ASC' ? 'ASC' : 'DESC' } : undefined }) }} />
      </section>

      <section className="ds-zone" aria-label="Period">
        <h3>Period</h3>
        {d.bases.length > 1 && <SelectField label="Measured by" value={a.basis ?? d.defaultBasis} options={d.bases.map((b) => ({ value: b, label: BASIS[b] ?? b }))} onChange={(basis) => change({ ...a, basis: basis === d.defaultBasis ? undefined : basis })} />}
        {asOf && (
          <div className="ds-quick" role="group" aria-label="Quick periods">
            {quickPeriods(d.monthGrain, asOf).map((q) => (
              <button key={q.id} type="button" className="chip" aria-pressed={a.from === q.from && a.to === q.to} onClick={() => change({ ...a, from: q.from, to: q.to })}>
                <CalendarDays aria-hidden="true" focusable="false" className="btn__icon" />{q.label}
              </button>
            ))}
            <p className="muted">These set the dates below, which then stay as they are.</p>
          </div>
        )}
        <Field label="From" type="date" value={a.from ?? period?.from ?? ''} onChange={(e) => change({ ...a, from: e.target.value || undefined }, true)} />
        <Field label="To" type="date" value={a.to ?? period?.to ?? ''} onChange={(e) => change({ ...a, to: e.target.value || undefined }, true)} />
      </section>
    </div>
  )
}
