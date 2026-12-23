import { use, useContext, useEffect, useId, useRef, useState, type DragEvent, type MouseEvent, type ReactNode } from 'react'
import { Link, useLocation } from 'react-router'
import { ArrowDown, ArrowUp, Check, Compass, Copy, Download, FolderOpen, Lightbulb, Search, SlidersHorizontal, RotateCcw, Funnel, Pin, PinOff, Trash2, ChevronDown, ChevronUp } from '../../ui/icons'
import { AskWinstonButton } from '../../winston/AskWinstonButton'
import { AskWinstonContext } from '../../winston/askContext'
import { rowQuestion } from '../../winston/askQuestions'
import { saveBlob } from '../../ui/download'
import { downloadTable } from '../../api/endpoints'
import { isApiError } from '../../api/errors'
import { TableExportContext } from './ExportContext'
import { useWorkspace } from '../../workspace/useWorkspace'
import { exportFileName, exportFilters } from '../logic/exportModel'
import { useTableView } from '../hooks/useTableView'
import { exportViewJson, applyColumnFilters, canFilter, describeColumnFilters, distinctValues, filterKind, hasViewChoices, isActive, limitRows, ROW_CHOICES, withColumnFilter, DEFAULT_VIEW, NAME_MAX } from '../logic/tableFilters'
import { alignOf, cellText, toCards, type ColumnInput, type Row } from '../logic/table'
import { propertyIdFromRoute } from '../logic/chart'
import { sortChoices, tableCopyText } from '../logic/tableCopy'
import { applyNamed, removeNamed, saveNamed, setOpening } from '../logic/tableNamed'
import { hasTotals, totalCells } from '../logic/tableTotals'
import { registerTable, touchTables, type TableHandle } from '../logic/tableBridge'
import { statusTone } from '../logic/statusTone'
import { CircleHelp } from '../../ui/icons'
import { tableInsights, tableSteps, type TableInsight } from '../logic/tableInsight'
import { buildTableHandoff, chartContext, questionFor } from '../logic/winstonHandoff'
import { useReportRows } from '../../tools/useReportRows'
import { applyLayout, filterRows, fullOrder, isDefaultLayout, moveColumn, moveColumnTo, nextSorts, sortRowsMulti, sortState, toggleColumn, DEFAULT_LAYOUT } from '../logic/tableLayout'
import type { Sort } from '../logic/table'
import { safeRoute } from '../logic/widgetModel'

/** A trailing cell per row (buttons, a menu). It stays out of sort, filter, copy and the totals; the row key keeps it with its own row when the order changes. */
export interface RowActions { label: string; render: (row: Row) => ReactNode }

export interface ManagedTableProps {
  /** Stable key for the remembered view (the widget key for a dashboard table). Falls back to the title. */
  tableId?: string
  title: string
  headingLevel?: 2 | 3
  columns: readonly ColumnInput[]
  rows: readonly Row[]
  /** Identity of a row for React; default is the row's place in the data. */
  rowKey?: (row: Row, index: number) => string
  /** Custom content for a cell (a badge, a link); the text form still drives sort, filter, copy and the phone card. Return undefined for the plain text. */
  renderCell?: (col: ColumnInput, row: Row) => ReactNode | undefined
  rowActions?: RowActions
  /** Totals declared by the server for the columns named in `additive`; a ratio column is never listed there. */
  totals?: Row
  additive?: readonly string[]
  /** Rows the server holds, when more than were sent. */
  totalRows?: number
  seeAllRoute?: string
  /** The dashboard widget key: lets the table be exported through the server and asked about with Winston. */
  exportKey?: string
  /** A screen table that is not a dashboard widget but has a server export entry (forecast, kpi, ops, development/comparison, partnerships/commitments). Export only; Winston is unaffected. */
  exportSpec?: { page: string; widget: string; filters?: Record<string, string> }
  /** People, access or operations data: no Copy as table, no export and nothing sent to Winston. */
  sensitive?: boolean
  /** A register or admin table that no Winston tool reads: Ask Winston still opens, but only the table's title travels (no row names, no observation), so Winston explains and does not analyse. */
  guideOnly?: boolean
  /** Show this many rows until the person asks for the rest. Sorting and filtering still act on every row. */
  initialRows?: number
}

/**
 * The one table engine. A table at tablet width and up, a stack of cards on a phone (both are in the page; CSS shows one). Sort buttons live in the headers (Shift adds a further sort).
 * The Columns panel reorders and hides columns (buttons for keyboard use, drag on the headers for a pointer); the arrangement is remembered. Export asks the
 * server for the dashboard's table as CSV (the server checks permission and scope; nothing is built in the browser), so it holds the table as the dashboard defines it, not this arrangement.
 * `DataTable` adapts a server table to it; a hand-built table describes its columns and rows once and keeps its own cell content through `renderCell` and `rowActions`.
 */
export function ManagedTable({ title, headingLevel = 3, columns, rows: allRows, rowKey, renderCell, rowActions, totals: totalsRow, additive = [], totalRows, seeAllRoute, exportKey, exportSpec, tableId, sensitive = false, guideOnly = false, initialRows }: ManagedTableProps) {
  const [expanded, setExpanded] = useState(false)
  const id = useId()
  const source = useContext(TableExportContext)
  const { user } = useWorkspace()
  const canExport = user?.permissions.includes('REPORTS.EXPORT') ?? false
  const [busy, setBusy] = useState(false)
  const all: ColumnInput[] = columns.map((c) => ({ key: c.key, label: c.label, dataType: c.dataType, align: c.align, sortable: c.sortable, ...(c.metricCode ? { metricCode: c.metricCode } : {}) }))
  const [view, setView, { canKeep }] = useTableView(title, all, tableId ?? exportKey)
  const layout = view
  const sorts = view.sorts
  const setLayout = (l: { order: readonly string[]; hidden: readonly string[] }) => setView({ ...view, order: l.order, hidden: l.hidden })
  const setSorts = (s: Sort[]) => setView({ ...view, sorts: s })
  // Winston may arrange this table on the person's say-so (display state only). A table of people, access or operations data, or one Winston only explains, is never offered.
  const live = useRef<TableHandle | null>(null)
  const widgetKey = exportKey ?? exportSpec?.widget
  useEffect(() => { live.current = { title, ...(widgetKey ? { widgetKey } : {}), columns: all, rows: allRows, view, canKeep, setView } })
  const arrangeable = !sensitive && !guideOnly
  useEffect(() => (arrangeable ? registerTable(id, () => live.current!) : undefined), [arrangeable, id])
  // Anything reading the arrangement (Winston's question box) is told when the sort or filters change.
  const arrangement = JSON.stringify([view.sorts, view.filters, view.rows])
  useEffect(() => { if (arrangeable) touchTables() }, [arrangeable, arrangement])
  const [panel, setPanel] = useState(false)
  const [fpanel, setFpanel] = useState(false)
  const [vpanel, setVpanel] = useState(false)
  const [viewName, setViewName] = useState('')
  const [query, setQuery] = useState('')
  const [dragKey, setDragKey] = useState<string | null>(null)
  const askContext = use(AskWinstonContext)
  const ask = sensitive ? null : askContext
  const { pathname } = useLocation()
  const [showMe, setShowMe] = useState(false)
  const [picked, setPicked] = useState<number | null>(null)
  const [message, setMessage] = useState('')
  const cols = applyLayout(all, layout)
  const matched = sortRowsMulti(applyColumnFilters(filterRows(allRows, cols, query), all, view.filters), cols, sorts)
  const { shown: limited, hidden: hiddenRows } = limitRows(matched, view.rows)
  const held = initialRows !== undefined && !view.rows && limited.length > initialRows
  const rows = held && !expanded ? limited.slice(0, initialRows) : limited
  // The tool drawer works on the list as it is shown, including rows still folded away.
  useReportRows(sensitive ? null : title, cols, limited, totalRows ?? allRows.length)
  const cards = toCards(rows, cols)
  const totals = totalCells(cols, new Set(additive), totalsRow)
  const totalLabel = matched.length === allRows.length ? 'Total' : `Total of all ${allRows.length} rows`
  const sortable = sortChoices(cols)
  const routeOf = (r: Row) => safeRoute(typeof r.route === 'string' ? r.route : undefined)
  // Observations read the rows as drawn; each mark is the row's place in the table the server sent, so it survives sorting and filtering.
  const sourceId = new Map<Row, number>(allRows.map((r, i) => [r, i]))
  const insights = tableInsights(cols, rows.map((r) => ({ id: sourceId.get(r) ?? -1, row: r })), all[0], sorts[0]?.key)
  const active: TableInsight | null = showMe && picked !== null ? (insights[picked] ?? null) : null
  const spot = new Set(active?.rows ?? [])
  const nameOfRow = (id: number) => cellText(all[0], allRows[id] ?? {})
  // A status is drawn with emphasis by its words (never by colour alone); a custom cell keeps its own content.
  const statusCell = (c: ColumnInput, r: Row): ReactNode | undefined => {
    if (c.dataType !== 'STATUS') return undefined
    const text = cellText(c, r)
    const tone = statusTone(text)
    return tone === 'neutral' ? undefined : <span className={`status-word status-word--${tone}`}>{text}</span>
  }
  const askAbout = (insight: TableInsight | null) => {
    if (!ask) return
    const seen = guideOnly ? null : insight
    const h = buildTableHandoff(title, exportKey ?? null, seen, (seen?.rows ?? []).map(nameOfRow), pathname)
    ask({ question: questionFor(h), chart: chartContext(h) })
  }
  const filterable = all.filter((c) => canFilter(allRows, c))
  const activeCount = all.filter((c) => isActive(view.filters[c.key])).length
  const filtersText = describeColumnFilters(view.filters, all)
  const route = safeRoute(seeAllRoute)
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  const order = fullOrder(all, layout)
  const label = (key: string) => all.find((c) => c.key === key)?.label ?? key

  const move = (key: string, delta: number) => {
    setLayout(moveColumn(all, layout, key, delta))
    const to = Math.min(order.length, Math.max(1, order.indexOf(key) + 1 + delta))
    setMessage(`${label(key)} is now column ${to} of ${order.length}.`)
  }
  const viewJson = exportViewJson(view, cols.map((c) => c.key), all.map((c) => c.key))
  // Where the file comes from: a screen table's own entry, else the dashboard the table is drawn under.
  const target = exportSpec
    ? { page: exportSpec.page, key: exportSpec.widget, filters: exportFilters(exportSpec.filters ?? {}), asOf: null as string | null }
    : source && exportKey ? { page: source.page as string, key: exportKey, filters: exportFilters(source.filters), asOf: source.asOf } : null
  const exportCsv = async (withView = false) => {
    if (!target) return
    setBusy(true)
    setMessage('')
    try {
      saveBlob(await downloadTable(target.page, target.key, target.filters, 'CSV', undefined, withView ? (viewJson ?? undefined) : undefined), exportFileName(target.page, target.key, target.asOf ?? new Date().toISOString().slice(0, 10)))
      setMessage(withView && query.trim() ? 'Download started. The text search is not included in the file.' : 'Download started.')
    } catch (e) {
      setMessage(isApiError(e) && e.code === 'forbidden' ? 'Your role cannot export this table.' : 'The export could not be made. Try again.')
    } finally {
      setBusy(false)
    }
  }
  const copyRows = () => {
    if (!navigator.clipboard) { setMessage('Copying needs an https or localhost address.'); return }
    void navigator.clipboard.writeText(tableCopyText(cols, rows)).then(() => setMessage(`Copied ${rows.length} rows as a table.`), () => setMessage('The table could not be copied.'))
  }
  const onSort = (e: MouseEvent, key: string) => setSorts(nextSorts(sorts, key, e.shiftKey))
  const onDrop = (e: DragEvent, targetKey: string) => {
    e.preventDefault()
    if (dragKey) setLayout(moveColumnTo(all, layout, dragKey, targetKey))
    setDragKey(null)
  }

  return (
    <section className="data-table" aria-labelledby={`${id}-t`} data-spot={spot.size > 0 ? 'true' : undefined}>
      <Heading id={`${id}-t`} className="chart__title">{title}</Heading>
      <div className="data-table__tools">
        <label className="data-table__filter">
          <Search aria-hidden="true" />
          <input type="search" aria-label={`Filter rows in ${title}`} value={query} placeholder="Filter rows" onChange={(e) => setQuery(e.target.value)} />
        </label>
        <button type="button" className="chip" aria-expanded={panel} aria-controls={`${id}-cols`} onClick={() => setPanel((o) => !o)}>
          <SlidersHorizontal aria-hidden="true" /> Columns
        </button>
        {filterable.length > 0 && (
          <button type="button" className="chip" aria-expanded={fpanel} aria-controls={`${id}-flt`} onClick={() => setFpanel((o) => !o)}>
            <Funnel aria-hidden="true" className="btn__icon" /> Filters{activeCount > 0 ? ` (${activeCount})` : ''}
          </button>
        )}
        {canKeep && (
          <button type="button" className="chip" aria-expanded={vpanel} aria-controls={`${id}-views`} onClick={() => setVpanel((o) => !o)}>
            <FolderOpen aria-hidden="true" className="btn__icon" /> Views{view.named.length > 0 ? ` (${view.named.length})` : ''}
          </button>
        )}
        {insights.length > 0 && (
          <button type="button" className="chip" aria-expanded={showMe} aria-controls={`${id}-show`} onClick={() => { setShowMe((o) => !o); setPicked(null) }}>
            <Lightbulb aria-hidden="true" className="btn__icon" /> Show Me
          </button>
        )}
        {ask && arrangeable && (
          <button type="button" className="chip ask-winston no-print" onClick={() => ask({ question: 'Arrange ' + title })}>
            <SlidersHorizontal aria-hidden="true" className="btn__icon" /> Set Up with Winston<span className="visually-hidden"> {title}</span>
          </button>
        )}
        {ask && (
          <button type="button" className="chip ask-winston no-print" onClick={() => askAbout(null)}>
            <Compass aria-hidden="true" focusable="false" className="btn__icon" /> Ask Winston<span className="visually-hidden"> about {title}</span>
          </button>
        )}
        {!sensitive && (
          <button type="button" className="chip" onClick={copyRows} disabled={rows.length === 0}>
            <Copy aria-hidden="true" className="btn__icon" /> Copy as Table
          </button>
        )}
        {target && canExport && !sensitive && (
          <button type="button" className="chip" onClick={() => void exportCsv()} disabled={busy}>
            <Download aria-hidden="true" /> Export CSV
          </button>
        )}
        {target && canExport && !sensitive && viewJson && (
          <button type="button" className="chip" onClick={() => void exportCsv(true)} disabled={busy}>
            <Download aria-hidden="true" /> Export this view
          </button>
        )}
      </div>
      {showMe && insights.length > 0 && (
        <div id={`${id}-show`} className="data-table__panel data-table__insights" role="group" aria-label={`Observations about ${title}`}>
          <ul>
            {insights.map((ins, i) => (
              <li key={`${ins.kind}-${ins.column}`}>
                <button type="button" className="chip" aria-pressed={picked === i} onClick={() => setPicked(picked === i ? null : i)}>
                  <Lightbulb aria-hidden="true" className="btn__icon" /> {ins.text}
                </button>
              </li>
            ))}
          </ul>
          {active && <InsightSteps insight={active} allRows={allRows} sorts={sorts} nameOfRow={nameOfRow} canAsk={!!ask && !guideOnly} onAsk={() => askAbout(active)} onSort={(s) => setSorts(s)} />}
        </div>
      )}
      {vpanel && canKeep && (
        <div id={`${id}-views`} className="data-table__panel data-table__views" role="group" aria-label={`Saved views of ${title}`}>
          {view.named.length === 0 && <p className="muted">No saved views yet. Set the columns, sort, filters and rows you want, then save them under a name.</p>}
          {view.named.length > 0 && (
            <ul>
              {view.named.map((n) => (
                <li key={n.name}>
                  <strong>{n.name}</strong>{view.opening === n.name ? <span className="muted"> (opens first)</span> : null}
                  <button type="button" className="chip" onClick={() => { setView(applyNamed(view, n.name)); setMessage(`${n.name} is in place.`) }}>
                    <Check aria-hidden="true" className="btn__icon" /> Use<span className="visually-hidden"> {n.name}</span>
                  </button>
                  <button type="button" className="chip" aria-pressed={view.opening === n.name} onClick={() => { setView(setOpening(view, view.opening === n.name ? null : n.name)); setMessage(view.opening === n.name ? 'No view opens first.' : `${n.name} opens first.`) }}>
                    {view.opening === n.name ? <PinOff aria-hidden="true" className="btn__icon" /> : <Pin aria-hidden="true" className="btn__icon" />} Opens first<span className="visually-hidden"> {n.name}</span>
                  </button>
                  <button type="button" className="chip" onClick={() => { setView(removeNamed(view, n.name)); setMessage(`${n.name} is deleted.`) }}>
                    <Trash2 aria-hidden="true" className="btn__icon" /> Delete<span className="visually-hidden"> {n.name}</span>
                  </button>
                </li>
              ))}
            </ul>
          )}
          <form onSubmit={(e) => { e.preventDefault(); const r = saveNamed(view, viewName); if (r.problem) { setMessage(r.problem); return } setView(r.view); setViewName(''); setMessage('View saved.') }}>
            <label>Name for this view <input type="text" aria-label={`Name for this view of ${title}`} maxLength={NAME_MAX} value={viewName} onChange={(e) => setViewName(e.target.value)} /></label>
            <button type="submit" className="chip" disabled={viewName.trim() === ''}><Pin aria-hidden="true" className="btn__icon" /> Save This View</button>
          </form>
          <p className="muted">A view holds the columns, sort, filters and rows shown. The one marked Opens first is used each visit unless Remember this view is on.</p>
        </div>
      )}
      {fpanel && (
        <div id={`${id}-flt`} className="data-table__panel data-table__filters" role="group" aria-label={`Filters for ${title}`}>
          {filterable.map((c) => {
            const f = view.filters[c.key]
            const kind = filterKind(c)
            const setF = (n: Parameters<typeof withColumnFilter>[2]) => setView({ ...view, filters: withColumnFilter(view.filters, c.key, n) })
            if (kind === 'values') {
              const picked = f?.kind === 'values' ? f.values : []
              return (
                <fieldset key={c.key} className="check-list check-list--one">
                  <legend>{c.label}</legend>
                  {distinctValues(allRows, c).map((v) => (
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
              <Pin aria-hidden="true" className="btn__icon" /> Remember This View
            </button>
          )}
          <button type="button" className="chip" disabled={!hasViewChoices(view) && !query} onClick={() => { setView({ ...DEFAULT_VIEW, order: view.order, hidden: view.hidden, keep: view.keep, named: view.named, opening: view.opening }); setQuery(''); setMessage('Filters reset.') }}>
            <RotateCcw aria-hidden="true" focusable="false" className="btn__icon" /> Reset Filters
          </button>
        </div>
      )}
      {panel && (
        <div id={`${id}-cols`} className="data-table__panel" role="group" aria-label={`Columns of ${title}`}>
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
          <button type="button" className="chip" disabled={isDefaultLayout(layout)} onClick={() => { setLayout(DEFAULT_LAYOUT); setMessage('Columns reset.') }}><RotateCcw aria-hidden="true" focusable="false" className="btn__icon" />Reset Columns</button>
        </div>
      )}
      {sortable.length > 0 && (
        <div className="data-table__sortby" role="group" aria-label={`Sort ${title}`}>
          <label>Sort by
            <select aria-label={`Sort ${title} by`} value={sorts[0]?.key ?? ''} onChange={(e) => setSorts(e.target.value ? [{ key: e.target.value, dir: sorts[0]?.dir ?? 'asc' }] : [])}>
              <option value="">As supplied</option>
              {sortable.map((c) => <option key={c.key} value={c.key}>{c.label}</option>)}
            </select>
          </label>
          <button type="button" className="chip" disabled={sorts.length === 0} onClick={() => setSorts(sorts.map((s, i) => (i === 0 ? { ...s, dir: s.dir === 'asc' ? 'desc' : 'asc' } : s)))}>
            {sorts[0]?.dir === 'desc' ? <ArrowDown aria-hidden="true" className="btn__icon" /> : <ArrowUp aria-hidden="true" className="btn__icon" />} {sorts[0]?.dir === 'desc' ? 'Descending' : 'Ascending'}
          </button>
        </div>
      )}
      <p className="visually-hidden" role="status">{message}</p>
      {(filtersText || hiddenRows > 0) && <p className="muted data-table__hint" role="status">{filtersText ? `Filtered: ${filtersText}. ` : ''}Showing {rows.length} of {allRows.length} rows.</p>}
      {sorts.length > 0 && <p className="muted data-table__hint">Sorted by {sorts.map((s) => `${label(s.key)} ${s.dir === 'asc' ? 'ascending' : 'descending'}`).join(', then ')}.</p>}
      {/* A wide table scrolls sideways, so the region is focusable for keyboard users. */}
      {/* oxlint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
      <div className={`table-wrap data-table__wide${rows.length > 12 ? ' is-long' : ''}`} tabIndex={0} role="region" aria-labelledby={`${id}-t`}>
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
                    {c.metricCode && <Link to={`/kpi/${c.metricCode}`} className="table__about" aria-label={`About the measure behind ${c.label}`}><CircleHelp aria-hidden="true" /></Link>}
                  </th>
                )
              })}
              {rowActions && <th scope="col" className="data-table__actions">{rowActions.label}</th>}
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => (
              <tr key={rowKey ? rowKey(r, sourceId.get(r) ?? i) : i} className={`data-table__row${spot.has(sourceId.get(r) ?? -1) ? ' is-spot-row' : ''}`}>
                {cols.map((c, ci) => {
                  const custom = renderCell?.(c, r) ?? statusCell(c, r)
                  const content = custom ?? (ci === 0 && routeOf(r) ? <Link to={routeOf(r) as string}>{cellText(c, r)}</Link> : cellText(c, r))
                  return ci === 0 ? <th key={c.key} scope="row">{content}</th> : <td key={c.key} className={`align-${alignOf(c)}`}>{content}</td>
                })}
                {rowActions && <td className="data-table__actions">{rowActions.render(r)}</td>}
              </tr>
            ))}
          </tbody>
          {hasTotals(totals) && (
            <tfoot>
              <tr className="data-table__totals">
                {totals.map((t, i) => (i === 0 ? <th key={t.key} scope="row">{totalLabel}</th> : <td key={t.key} className={`align-${alignOf(cols[i] as ColumnInput)}`}>{t.text}</td>))}
                {rowActions && <td className="data-table__actions">&nbsp;</td>}
              </tr>
            </tfoot>
          )}
        </table>
      </div>
      <ul className="data-table__cards">
        {cards.map((c, i) => (
          <li key={rowKey ? rowKey(rows[i] as Row, sourceId.get(rows[i] as Row) ?? i) : i} className={`table-card data-table__row${spot.has(sourceId.get(rows[i]) ?? -1) ? ' is-spot-row' : ''}`}>
            <p className="table-card__title">{renderCell?.(cols[0] as ColumnInput, rows[i] as Row) ?? (routeOf(rows[i] as Row) ? <Link to={routeOf(rows[i] as Row) as string}>{c.title}</Link> : c.title)}</p>
            <dl>{c.lines.map((l, li) => <div key={l.label}><dt>{l.label}</dt><dd>{renderCell?.(cols[li + 1] as ColumnInput, rows[i] as Row) ?? statusCell(cols[li + 1] as ColumnInput, rows[i] as Row) ?? l.text}</dd></div>)}</dl>
            {rowActions && <div className="data-table__actions">{rowActions.render(rows[i] as Row)}</div>}
          </li>
        ))}
        {hasTotals(totals) && (
          <li className="table-card data-table__row data-table__totals">
            <p className="table-card__title">{totalLabel}</p>
            <dl>{totals.filter((t) => t.text !== null).map((t) => <div key={t.key}><dt>{t.label}</dt><dd>{t.text}</dd></div>)}</dl>
          </li>
        )}
      </ul>
      {held && (
        <div className="work-actions">
          <button type="button" className="chip" aria-expanded={expanded} onClick={() => setExpanded((v) => !v)}>
            {expanded ? <ChevronUp aria-hidden="true" className="btn__icon" /> : <ChevronDown aria-hidden="true" className="btn__icon" />} {expanded ? 'Show fewer' : `Show all ${limited.length}`}
          </button>
        </div>
      )}
      {rows.length === 0 && <p className="muted">{query || filtersText ? 'No rows match this filter.' : 'No rows.'}</p>}
      {typeof totalRows === 'number' && totalRows > allRows.length && (
        <p className="muted">Showing {allRows.length} of {totalRows} rows. Export and sorting cover the rows shown.{route && <> <Link to={route}>See all</Link></>}</p>
      )}
    </section>
  )
}

/** The detail under the chosen observation: up to three suggested next steps (suggestions from the numbers shown, not findings about cause) and a "Why?" for each property row it names. */
function InsightSteps({ insight, allRows, sorts, nameOfRow, canAsk, onAsk, onSort }: { insight: TableInsight; allRows: readonly Row[]; sorts: Sort[]; nameOfRow: (id: number) => string; canAsk: boolean; onAsk: () => void; onSort: (s: Sort[]) => void }) {
  const rows = insight.rows.map((id) => ({ id, name: nameOfRow(id), row: (allRows[id] ?? {}) as Row }))
  const steps = tableSteps(insight, rows, sorts).filter((s) => s.kind !== 'ask' || canAsk)
  const why = canAsk ? rows.slice(0, 3).flatMap((r) => {
    const route = safeRoute(typeof r.row.route === 'string' ? r.row.route : undefined)
    const question = route ? rowQuestion(route) : null
    return route && question ? [{ ...r, question, propertyId: propertyIdFromRoute(route) ?? undefined }] : []
  }) : []
  if (steps.length === 0 && why.length === 0) return null
  return (
    <div className="data-table__steps">
      <p className="muted"><Lightbulb aria-hidden="true" className="btn__icon" /> Suggested next steps (suggestions from the numbers shown, not findings about cause)</p>
      <ol>
        {steps.map((s) => (
          <li key={s.label}>
            {s.kind === 'ask' && <button type="button" className="chip" onClick={onAsk}><Compass aria-hidden="true" focusable="false" className="btn__icon" /> {s.label}</button>}
            {s.kind === 'sort' && s.column && <button type="button" className="chip" onClick={() => onSort([{ key: s.column as string, dir: s.dir ?? 'desc' }])}><ArrowDown aria-hidden="true" className="btn__icon" /> {s.label}</button>}
            {s.kind === 'open' && s.route && <Link to={s.route} className="chip">{s.label}</Link>}
            <span className="muted"> {s.text}</span>
          </li>
        ))}
      </ol>
      {why.length > 0 && (
        <ul className="data-table__why">
          {why.map((w) => <li key={w.id}>{w.name} <AskWinstonButton question={w.question} about={w.name} propertyId={w.propertyId} label="Why?" /></li>)}
        </ul>
      )}
    </div>
  )
}
