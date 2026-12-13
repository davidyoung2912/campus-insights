import { useContext, useId, useState, type DragEvent, type MouseEvent } from 'react'
import { Link } from 'react-router'
import { ArrowDown, ArrowUp, Download, Search, SlidersHorizontal, RotateCcw, Funnel, Pin } from '../../ui/icons'
import { saveBlob } from '../../ui/download'
import { downloadTable } from '../../api/endpoints'
import { isApiError } from '../../api/errors'
import { TableExportContext } from './ExportContext'
import { useWorkspace } from '../../workspace/useWorkspace'
import { exportFileName, exportFilters } from '../logic/exportModel'
import { useTableView } from '../hooks/useTableView'
import { exportViewJson, applyColumnFilters, canFilter, describeColumnFilters, distinctValues, filterKind, hasViewChoices, isActive, limitRows, ROW_CHOICES, withColumnFilter, DEFAULT_VIEW } from '../logic/tableFilters'
import { alignOf, cellText, toCards, type ColumnInput, type Row } from '../logic/table'
import { applyLayout, filterRows, fullOrder, isDefaultLayout, moveColumn, moveColumnTo, nextSorts, sortRowsMulti, sortState, toggleColumn, DEFAULT_LAYOUT } from '../logic/tableLayout'
import type { Sort } from '../logic/table'
import { safeRoute } from '../logic/widgetModel'
import type { DataTableData } from '../../api/types'

/**
 * A table at tablet width and up, a stack of cards on a phone (both are in the page; CSS shows one). Sort buttons live in the headers (Shift adds a further sort).
 * The Columns panel reorders and hides columns (buttons for keyboard use, drag on the headers for a pointer); the arrangement is remembered on this device. Export asks the
 * server for the dashboard's table as CSV (the server checks permission and scope; nothing is built in the browser), so it holds the table as the dashboard defines it, not this arrangement.
 */
export function DataTable({ table, headingLevel = 3, exportKey }: { table: DataTableData; headingLevel?: 2 | 3; exportKey?: string }) {
  const id = useId()
  const source = useContext(TableExportContext)
  const { user } = useWorkspace()
  const canExport = user?.permissions.includes('REPORTS.EXPORT') ?? false
  const [busy, setBusy] = useState(false)
  const all: ColumnInput[] = table.columns.map((c) => ({ key: c.key, label: c.label, dataType: c.dataType, align: c.align, sortable: c.sortable }))
  const [view, setView, { canKeep }] = useTableView(table.title, all)
  const layout = view
  const sorts = view.sorts
  const setLayout = (l: { order: readonly string[]; hidden: readonly string[] }) => setView({ ...view, order: l.order, hidden: l.hidden })
  const setSorts = (s: Sort[]) => setView({ ...view, sorts: s })
  const [panel, setPanel] = useState(false)
  const [fpanel, setFpanel] = useState(false)
  const [query, setQuery] = useState('')
  const [dragKey, setDragKey] = useState<string | null>(null)
  const [message, setMessage] = useState('')
  const cols = applyLayout(all, layout)
  const matched = sortRowsMulti(applyColumnFilters(filterRows(table.rows as Row[], cols, query), all, view.filters), cols, sorts)
  const { shown: rows, hidden: hiddenRows } = limitRows(matched, view.rows)
  const cards = toCards(rows, cols)
  const filterable = all.filter((c) => canFilter(table.rows as Row[], c))
  const activeCount = all.filter((c) => isActive(view.filters[c.key])).length
  const filtersText = describeColumnFilters(view.filters, all)
  const route = safeRoute(table.route)
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  const order = fullOrder(all, layout)
  const label = (key: string) => all.find((c) => c.key === key)?.label ?? key

  const move = (key: string, delta: number) => {
    setLayout(moveColumn(all, layout, key, delta))
    const to = Math.min(order.length, Math.max(1, order.indexOf(key) + 1 + delta))
    setMessage(`${label(key)} is now column ${to} of ${order.length}.`)
  }
  const viewJson = exportViewJson(view, cols.map((c) => c.key), all.map((c) => c.key))
  const exportCsv = async (withView = false) => {
    if (!source || !exportKey) return
    setBusy(true)
    setMessage('')
    try {
      saveBlob(await downloadTable(source.page, exportKey, exportFilters(source.filters), 'CSV', undefined, withView ? (viewJson ?? undefined) : undefined), exportFileName(source.page, exportKey, source.asOf))
      setMessage(withView && query.trim() ? 'Download started. The text search is not included in the file.' : 'Download started.')
    } catch (e) {
      setMessage(isApiError(e) && e.code === 'forbidden' ? 'Your role cannot export this table.' : 'The export could not be made. Try again.')
    } finally {
      setBusy(false)
    }
  }
  const onSort = (e: MouseEvent, key: string) => setSorts(nextSorts(sorts, key, e.shiftKey))
  const onDrop = (e: DragEvent, targetKey: string) => {
    e.preventDefault()
    if (dragKey) setLayout(moveColumnTo(all, layout, dragKey, targetKey))
    setDragKey(null)
  }

  return (
    <section className="data-table" aria-labelledby={`${id}-t`}>
      <Heading id={`${id}-t`} className="chart__title">{table.title}</Heading>
      <div className="data-table__tools">
        <label className="data-table__filter">
          <Search aria-hidden="true" />
          <input type="search" aria-label={`Filter rows in ${table.title}`} value={query} placeholder="Filter rows" onChange={(e) => setQuery(e.target.value)} />
        </label>
        <button type="button" className="chip" aria-expanded={panel} aria-controls={`${id}-cols`} onClick={() => setPanel((o) => !o)}>
          <SlidersHorizontal aria-hidden="true" /> Columns
        </button>
        {filterable.length > 0 && (
          <button type="button" className="chip" aria-expanded={fpanel} aria-controls={`${id}-flt`} onClick={() => setFpanel((o) => !o)}>
            <Funnel aria-hidden="true" className="btn__icon" /> Filters{activeCount > 0 ? ` (${activeCount})` : ''}
          </button>
        )}
        {source && exportKey && canExport && (
          <button type="button" className="chip" onClick={() => void exportCsv()} disabled={busy}>
            <Download aria-hidden="true" /> Export CSV
          </button>
        )}
        {source && exportKey && canExport && viewJson && (
          <button type="button" className="chip" onClick={() => void exportCsv(true)} disabled={busy}>
            <Download aria-hidden="true" /> Export this view
          </button>
        )}
      </div>
      {fpanel && (
        <div id={`${id}-flt`} className="data-table__panel data-table__filters" role="group" aria-label={`Filters for ${table.title}`}>
          {filterable.map((c) => {
            const f = view.filters[c.key]
            const kind = filterKind(c)
            const setF = (n: Parameters<typeof withColumnFilter>[2]) => setView({ ...view, filters: withColumnFilter(view.filters, c.key, n) })
            if (kind === 'values') {
              const picked = f?.kind === 'values' ? f.values : []
              return (
                <fieldset key={c.key}>
                  <legend>{c.label}</legend>
                  {distinctValues(table.rows as Row[], c).map((v) => (
                    <label key={v}>
                      <input type="checkbox" checked={picked.includes(v)} onChange={() => setF({ kind: 'values', values: picked.includes(v) ? picked.filter((x) => x !== v) : [...picked, v] })} />
                      {v}
                    </label>
                  ))}
                </fieldset>
              )
            }
            if (kind === 'range') {
              const r = f?.kind === 'range' ? f : { kind: 'range' as const }
              const parse = (s: string) => (s.trim() === '' || !Number.isFinite(Number(s)) ? undefined : Number(s))
              return (
                <fieldset key={c.key}>
                  <legend>{c.label}</legend>
                  <label>From <input type="number" inputMode="decimal" aria-label={`${c.label} from`} value={r.min ?? ''} onChange={(e) => setF({ ...r, min: parse(e.target.value) })} /></label>
                  <label>To <input type="number" inputMode="decimal" aria-label={`${c.label} to`} value={r.max ?? ''} onChange={(e) => setF({ ...r, max: parse(e.target.value) })} /></label>
                </fieldset>
              )
            }
            const d = f?.kind === 'dates' ? f : { kind: 'dates' as const }
            return (
              <fieldset key={c.key}>
                <legend>{c.label}</legend>
                <label>From <input type="date" aria-label={`${c.label} from`} value={d.from ?? ''} onChange={(e) => setF({ ...d, from: e.target.value || undefined })} /></label>
                <label>To <input type="date" aria-label={`${c.label} to`} value={d.to ?? ''} onChange={(e) => setF({ ...d, to: e.target.value || undefined })} /></label>
              </fieldset>
            )
          })}
          <div className="data-table__rows" role="group" aria-label="Rows shown">
            <span>Rows shown</span>
            {[...ROW_CHOICES, null].map((n) => (
              <button key={n ?? 'all'} type="button" className="chip" aria-pressed={view.rows === n} onClick={() => setView({ ...view, rows: n })}>
                <SlidersHorizontal aria-hidden="true" className="btn__icon" /> {n ?? 'All'}
              </button>
            ))}
          </div>
          {canKeep && (
            <button type="button" className="chip" aria-pressed={view.keep} onClick={() => { setView({ ...view, keep: !view.keep }); setMessage(view.keep ? 'This view will not be remembered.' : 'This view is remembered for you.') }}>
              <Pin aria-hidden="true" className="btn__icon" /> Remember this view
            </button>
          )}
          <button type="button" className="chip" disabled={!hasViewChoices(view) && !query} onClick={() => { setView({ ...DEFAULT_VIEW, order: view.order, hidden: view.hidden, keep: view.keep }); setQuery(''); setMessage('Filters reset.') }}>
            <RotateCcw aria-hidden="true" focusable="false" className="btn__icon" /> Reset filters
          </button>
        </div>
      )}
      {panel && (
        <div id={`${id}-cols`} className="data-table__panel" role="group" aria-label={`Columns of ${table.title}`}>
          <ul>
            {order.map((key, i) => (
              <li key={key}>
                <label>
                  <input type="checkbox" checked={!layout.hidden.includes(key)} onChange={() => setLayout(toggleColumn(all, layout, key))} />
                  {label(key)}
                </label>
                <button type="button" className="icon-btn" aria-label={`Move ${label(key)} up`} disabled={i === 0} onClick={() => move(key, -1)}><ArrowUp aria-hidden="true" /></button>
                <button type="button" className="icon-btn" aria-label={`Move ${label(key)} down`} disabled={i === order.length - 1} onClick={() => move(key, 1)}><ArrowDown aria-hidden="true" /></button>
              </li>
            ))}
          </ul>
          <button type="button" className="chip" disabled={isDefaultLayout(layout)} onClick={() => { setLayout(DEFAULT_LAYOUT); setMessage('Columns reset.') }}><RotateCcw aria-hidden="true" focusable="false" className="btn__icon" />Reset columns</button>
        </div>
      )}
      <p className="visually-hidden" role="status">{message}</p>
      {(filtersText || hiddenRows > 0) && <p className="muted data-table__hint" role="status">{filtersText ? `Filtered: ${filtersText}. ` : ''}Showing {rows.length} of {table.rows.length} rows.</p>}
      {sorts.length > 0 && <p className="muted data-table__hint">Sorted by {sorts.map((s) => `${label(s.key)} ${s.dir === 'asc' ? 'ascending' : 'descending'}`).join(', then ')}.</p>}
      {/* A wide table scrolls sideways, so the region is focusable for keyboard users. */}
      {/* oxlint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
      <div className="table-wrap data-table__wide" tabIndex={0} role="region" aria-labelledby={`${id}-t`}>
        <table className="table">
          <thead>
            <tr>
              {cols.map((c) => {
                const st = sortState(sorts, c.key)
                return (
                  <th
                    key={c.key}
                    scope="col"
                    aria-sort={c.sortable ? st.aria : undefined}
                    className={`align-${alignOf(c)}${dragKey === c.key ? ' is-dragging' : ''}`}
                    draggable={cols.length > 1}
                    onDragStart={() => setDragKey(c.key)}
                    onDragOver={(e) => { if (dragKey) e.preventDefault() }}
                    onDrop={(e) => onDrop(e, c.key)}
                    onDragEnd={() => setDragKey(null)}
                  >
                    {c.sortable ? (
                      <button type="button" className="table__sort" onClick={(e) => onSort(e, c.key)}>
                        {c.label}
                        {st.aria !== 'none' && (st.aria === 'ascending' ? <ArrowUp aria-hidden="true" /> : <ArrowDown aria-hidden="true" />)}
                        {st.place && <sup aria-hidden="true">{st.place}</sup>}
                      </button>
                    ) : c.label}
                  </th>
                )
              })}
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => (
              <tr key={i}>
                {cols.map((c, ci) => (ci === 0 ? <th key={c.key} scope="row">{cellText(c, r)}</th> : <td key={c.key} className={`align-${alignOf(c)}`}>{cellText(c, r)}</td>))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <ul className="data-table__cards">
        {cards.map((c, i) => (
          <li key={i} className="table-card">
            <p className="table-card__title">{c.title}</p>
            <dl>{c.lines.map((l) => <div key={l.label}><dt>{l.label}</dt><dd>{l.text}</dd></div>)}</dl>
          </li>
        ))}
      </ul>
      {rows.length === 0 && <p className="muted">{query || filtersText ? 'No rows match this filter.' : 'No rows.'}</p>}
      {typeof table.totalRows === 'number' && table.totalRows > table.rows.length && (
        <p className="muted">Showing {table.rows.length} of {table.totalRows} rows. Export and sorting cover the rows shown.{route && <> <Link to={route}>See all</Link></>}</p>
      )}
    </section>
  )
}
