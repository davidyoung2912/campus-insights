import { useContext, useId, useState, type DragEvent, type MouseEvent } from 'react'
import { Link } from 'react-router'
import { ArrowDown, ArrowUp, Download, Search, SlidersHorizontal, RotateCcw } from '../../ui/icons'
import { saveBlob } from '../../ui/download'
import { downloadTable } from '../../api/endpoints'
import { isApiError } from '../../api/errors'
import { TableExportContext } from './ExportContext'
import { useWorkspace } from '../../workspace/useWorkspace'
import { exportFileName, exportFilters } from '../logic/exportModel'
import { useTableLayout } from '../hooks/useTableLayout'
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
  const [sorts, setSorts] = useState<Sort[]>([])
  const [layout, setLayout] = useTableLayout(table.title)
  const [panel, setPanel] = useState(false)
  const [query, setQuery] = useState('')
  const [dragKey, setDragKey] = useState<string | null>(null)
  const [message, setMessage] = useState('')
  const all: ColumnInput[] = table.columns.map((c) => ({ key: c.key, label: c.label, dataType: c.dataType, align: c.align, sortable: c.sortable }))
  const cols = applyLayout(all, layout)
  const rows = sortRowsMulti(filterRows(table.rows as Row[], cols, query), cols, sorts)
  const cards = toCards(rows, cols)
  const route = safeRoute(table.route)
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  const order = fullOrder(all, layout)
  const label = (key: string) => all.find((c) => c.key === key)?.label ?? key

  const move = (key: string, delta: number) => {
    setLayout(moveColumn(all, layout, key, delta))
    const to = Math.min(order.length, Math.max(1, order.indexOf(key) + 1 + delta))
    setMessage(`${label(key)} is now column ${to} of ${order.length}.`)
  }
  const exportCsv = async () => {
    if (!source || !exportKey) return
    setBusy(true)
    setMessage('')
    try {
      saveBlob(await downloadTable(source.page, exportKey, exportFilters(source.filters), 'CSV'), exportFileName(source.page, exportKey, source.asOf))
      setMessage('Download started.')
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
        {source && exportKey && canExport && (
          <button type="button" className="chip" onClick={() => void exportCsv()} disabled={busy}>
            <Download aria-hidden="true" /> Export CSV
          </button>
        )}
      </div>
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
      {rows.length === 0 && <p className="muted">{query ? 'No rows match this filter.' : 'No rows.'}</p>}
      {typeof table.totalRows === 'number' && table.totalRows > table.rows.length && (
        <p className="muted">Showing {table.rows.length} of {table.totalRows} rows. Export and sorting cover the rows shown.{route && <> <Link to={route}>See all</Link></>}</p>
      )}
    </section>
  )
}
