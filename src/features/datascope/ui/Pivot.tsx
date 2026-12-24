import { useState } from 'react'
import type { DataScopeLimits, DataScopeResult } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { ArrowDown, ArrowUp, ChevronDown, ChevronRight, ChevronsDownUp, ChevronsUpDown, Funnel, Search } from '../../../shared/ui/icons'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { cellText, columnLabel, compareText, fieldLabel, hasChildren, parentIds, rowId, rowLabel, visibleRows, type Cell, type Row } from '../logic/result'
import { COMPARE_LABELS, cycleSort, setFilter, stepInto, type Analysis } from '../logic/spec'
import type { Dataset } from '../logic/types'

interface PivotProps {
  d: Dataset
  a: Analysis
  limits: DataScopeLimits
  result: DataScopeResult
  change: (next: Analysis) => void
  /** On a phone the table starts at one level; open a row to see under it. */
  startClosed: boolean
  /** Opens the working behind one figure. Without it (the side-by-side copy) the table only reads. */
  onCell?: (picked: PickedCell) => void
}

/** One figure that was chosen: which it is, and the members of its row and column. */
export interface PickedCell {
  measure: number
  cell: Cell
  members: readonly { field: string; label: string }[]
  /** The cell's members as filters, for the records behind it; none where the cell is an "Other" that folds several together. */
  filters?: { dimension: string; values: string[] }[]
}

/** The result as a table: rows as a tree with subtotals, one column per figure (and per column member), and totals. Every number is the server's. */
export function Pivot({ d, a, limits, result, change, startClosed, onCell }: PivotProps) {
  const [closed, setClosed] = useState<ReadonlySet<string>>(() => new Set(startClosed ? parentIds(result.rows) : []))
  const [picked, setPicked] = useState<Row | null>(null)
  const parents = parentIds(result.rows)
  const toggle = (id: string) => { const next = new Set(closed); if (!next.delete(id)) next.add(id); setClosed(next) }
  const measures = result.measures
  const rowHead = result.rowFields.map((c) => fieldLabel(d, c)).join(' / ') || 'All'
  const across = result.columns.length > 0
  const against = result.compare ? COMPARE_LABELS[result.compare] ?? result.compare : undefined

  const members = (row: Row | undefined, column: number | undefined) => [
    ...(row?.path.map((m, i) => ({ field: fieldLabel(d, result.rowFields[i]!), label: m.label })) ?? []),
    ...(column === undefined ? [] : result.columns[column]!.path.map((m, i) => ({ field: fieldLabel(d, result.columnFields[i]!), label: m.label }))),
  ]
  const filtersOf = (row: Row | undefined, column: number | undefined) => {
    const across = column === undefined ? undefined : result.columns[column]!
    if (row?.isOther || across?.isOther) return undefined
    return [
      ...(row?.path.map((m, i) => ({ dimension: result.rowFields[i]!, values: [m.key] })) ?? []),
      ...(across?.path.map((m, i) => ({ dimension: result.columnFields[i]!, values: [m.key] })) ?? []),
    ]
  }
  const subtotal = (column: number | undefined) => (column !== undefined && result.columns[column]!.isSubtotal ? ' ds-subtotal' : '')
  const figure = (key: string, cell: Cell | undefined, i: number, row: Row | undefined, column: number | undefined) => {
    const unit = measures[i]!.unit
    const text = cellText(cell, unit)
    return (
      <td key={key} className={`num${subtotal(column)}`}>
        {onCell && cell
          ? <button type="button" className="ds-figure" title="Show the working" onClick={() => onCell({ measure: i, cell, members: members(row, column), filters: filtersOf(row, column) })}>{text}</button>
          : text}
        {against && <span className="ds-against">{compareText(cell, unit, against)}</span>}
      </td>
    )
  }

  // The heading's own words are the button's name: on a phone they also label each value (TableWrap), so nothing is added to them.
  const sortHead = (code: string, text: string) => {
    if (!onCell) return <th key={code} scope="col" className="num">{text}</th>
    const dir = a.sort?.measure === code ? a.sort.direction : undefined
    return (
      <th key={code} scope="col" className="num" aria-sort={dir ? (dir === 'ASC' ? 'ascending' : 'descending') : undefined}>
        <button type="button" className="ds-sort" onClick={() => change(cycleSort(a, code))}>
          {text}{dir === 'ASC' && <ArrowUp aria-hidden="true" focusable="false" className="btn__icon" />}{dir === 'DESC' && <ArrowDown aria-hidden="true" focusable="false" className="btn__icon" />}        </button>
      </th>
    )
  }

  return (
    <>
      {parents.length > 0 && (
        <div className="work-actions">
          <Button icon={ChevronsUpDown} variant="secondary" onClick={() => setClosed(new Set())}>Open all</Button>
          <Button icon={ChevronsDownUp} variant="secondary" onClick={() => setClosed(new Set(parents))}>Close all</Button>
        </div>
      )}
      {/* A region that scrolls must be reachable by keyboard. */}
      {/* oxlint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
      <div className="ds-scroll" role="region" aria-label="Result table" tabIndex={0}>
        <TableWrap>
          <table className="table ds-pivot">
            <caption className="visually-hidden">Result by {rowHead}.{onCell && ' Choose a row name to filter or step into it, or a figure to see its working.'}</caption>
            <thead>
              <tr>
                <th scope="col">{rowHead}</th>
                {result.columns.flatMap((c, i) => measures.map((m) => <th key={`${i}:${m.code}`} scope="col" className={`num${subtotal(i)}`}>{columnLabel(c)} · {m.label}</th>))}
                {measures.map((m) => sortHead(m.code, across ? `Total · ${m.label}` : m.label))}
              </tr>
            </thead>
            {/* Redrawn, and so eased in, when the shape or the order changes; the headings stay put so focus is kept. */}
            <tbody className="ds-result" key={`${result.rowFields.join()}/${result.columnFields.join()}/${a.sort?.measure}${a.sort?.direction}`}>
              {visibleRows(result.rows, closed).map(({ row, index }) => {
                const id = rowId(row)
                const parent = hasChildren(result.rows, index)
                return (
                  <tr key={id} data-depth={row.depth} className={parent ? 'ds-parent' : undefined}>
                    <th scope="row">
                      <span className="ds-member" style={{ ['--depth' as string]: row.depth - 1 }}>
                        {parent && (
                          <button type="button" className="ds-toggle" aria-expanded={!closed.has(id)} aria-label={`Rows under ${rowLabel(row)}`} onClick={() => toggle(id)}>
                            {closed.has(id) ? <ChevronRight aria-hidden="true" focusable="false" /> : <ChevronDown aria-hidden="true" focusable="false" />}
                          </button>
                        )}
                        {row.isOther || !onCell ? <span>{rowLabel(row)}</span> : <button type="button" className="ds-name" onClick={() => setPicked(row)}>{rowLabel(row)}</button>}
                      </span>
                    </th>
                    {row.cells.flatMap((cells, c) => measures.map((m, i) => figure(`${c}:${m.code}`, cells[i], i, row, c)))}
                    {measures.map((m, i) => figure(m.code, row.total[i], i, row, undefined))}
                  </tr>
                )
              })}
            </tbody>
            <tfoot>
              <tr>
                <th scope="row">Total</th>
                {result.columnTotals.flatMap((cells, c) => measures.map((m, i) => figure(`${c}:${m.code}`, cells[i], i, undefined, c)))}
                {measures.map((m, i) => figure(m.code, result.grandTotal[i], i, undefined, undefined))}
              </tr>
            </tfoot>
          </table>
        </TableWrap>
      </div>
      {result.rowsTruncated && <p className="muted">Only {limits.maxRows} rows are shown; the rest are added together as Other.</p>}
      {result.rowsLeftOut > 0 && <p className="muted" role="status">{result.rowsLeftOut} {result.rowsLeftOut === 1 ? 'row is' : 'rows are'} outside the figure filter. The totals still include {result.rowsLeftOut === 1 ? 'it' : 'them'}.</p>}
      {result.columnsTruncated && <p className="muted">Only {limits.maxColumns} columns are shown; the rest are added together as Other.</p>}
      {picked && <RowDialog d={d} a={a} limits={limits} fields={result.rowFields} row={picked} change={(next) => { setPicked(null); change(next) }} onClose={() => setPicked(null)} />}
    </>
  )
}

/** What can be done with one row: keep only it, or keep it and break it down another way. */
function RowDialog({ d, a, limits, fields, row, change, onClose }: { d: Dataset; a: Analysis; limits: DataScopeLimits; fields: readonly string[]; row: Row; change: (next: Analysis) => void; onClose: () => void }) {
  const field = fields[row.depth - 1]!
  const member = row.path[row.depth - 1]!
  // Keeping a row under another one keeps the ones above it too.
  const kept = row.path.reduce((next, m, i) => setFilter(next, fields[i]!, [m.key]), a)
  const others = d.dimensions.filter((x) => !a.rows.includes(x.code) && !a.filters.some((f) => f.dimension === x.code))
  return (
    <Dialog title={member.label} subtext={`${fieldLabel(d, field)}. Keep only this, or see it another way.`} icon={Search} onClose={onClose}>
      <div className="work-actions"><Button icon={Funnel} onClick={() => change(kept)}>Show only this</Button></div>
      {others.length > 0 && (
        <>
          <h3>Step in and break down by</h3>
          <div className="work-actions">
            {others.map((x) => <Button key={x.code} icon={ChevronRight} variant="secondary" onClick={() => change(stepInto(kept, field, member.key, x.code, limits))}>{x.label}</Button>)}
          </div>
        </>
      )}
    </Dialog>
  )
}
