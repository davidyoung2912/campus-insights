import { useId, useState } from 'react'
import { Link } from 'react-router'
import { ArrowDown, ArrowUp } from '../../ui/icons'
import { alignOf, ariaSort, cellText, nextSort, sortRows, toCards, type ColumnInput, type Row, type Sort } from '../logic/table'
import { safeRoute } from '../logic/widgetModel'
import type { DataTableData } from '../../api/types'

/** A table at tablet width and up, a stack of cards on a phone (both are in the page; CSS shows one). Sort buttons live in the headers. */
export function DataTable({ table, headingLevel = 3 }: { table: DataTableData; headingLevel?: 2 | 3 }) {
  const id = useId()
  const [sort, setSort] = useState<Sort | null>(null)
  const cols: ColumnInput[] = table.columns.map((c) => ({ key: c.key, label: c.label, dataType: c.dataType, align: c.align, sortable: c.sortable }))
  const rows = sortRows(table.rows as Row[], cols, sort)
  const cards = toCards(rows, cols)
  const route = safeRoute(table.route)
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  return (
    <section className="data-table" aria-labelledby={`${id}-t`}>
      <Heading id={`${id}-t`} className="chart__title">{table.title}</Heading>
      {/* A wide table scrolls sideways, so the region is focusable for keyboard users. */}
      {/* oxlint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
      <div className="table-wrap data-table__wide" tabIndex={0} role="region" aria-labelledby={`${id}-t`}>
        <table className="table">
          <thead>
            <tr>
              {cols.map((c) => (
                <th key={c.key} scope="col" aria-sort={c.sortable ? ariaSort(sort, c.key) : undefined} className={`align-${alignOf(c)}`}>
                  {c.sortable ? (
                    <button type="button" className="table__sort" onClick={() => setSort(nextSort(sort, c.key))}>
                      {c.label}
                      {sort?.key === c.key && (sort.dir === 'asc' ? <ArrowUp aria-hidden="true" /> : <ArrowDown aria-hidden="true" />)}
                    </button>
                  ) : c.label}
                </th>
              ))}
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
      {typeof table.totalRows === 'number' && table.totalRows > rows.length && (
        <p className="muted">Showing {rows.length} of {table.totalRows} rows.{route && <> <Link to={route}>See all</Link></>}</p>
      )}
    </section>
  )
}
