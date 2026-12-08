import { useState } from 'react'
import type { ReviewAction, ReviewList } from '../../../shared/api/types'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, ChevronDown, ChevronUp } from '../../../shared/ui/icons'
import { alignOf, cellText, type ColumnInput } from '../../../shared/widgets/logic/table'
import { FIRST_ROWS } from '../logic/reviewModel'
import { ReviewActionButtons } from './ReviewActionButtons'

function RowLink({ row }: { row: ReviewList['rows'][number] }) {
  const link = row.link
  if (!link) return null
  const state = typeof link.paceShiftPoints === 'number' ? { paceShiftPoints: link.paceShiftPoints } : undefined
  return <LinkButton icon={ArrowRight} variant="secondary" to={link.route} state={state}>{link.label}</LinkButton>
}

/** One list of a review: a table where there is room, cards on a phone, with each row's actions beside it. */
export function ReviewListCard({ list, onPick, busy }: { list: ReviewList; onPick: (action: ReviewAction, rowRef: string, subject: string) => void; busy: boolean }) {
  const [all, setAll] = useState(false)
  const columns = list.columns as ColumnInput[]
  const rows = all ? list.rows : list.rows.slice(0, FIRST_ROWS)
  const acts = list.rows.some((r) => r.actions.length > 0 || r.link)
  const [first, ...rest] = columns
  return (
    <Card>
      <h2>{list.title} <span className="muted">{list.totalRows}</span></h2>
      {list.rows.length === 0 && <p className="muted">{list.emptyMessage}</p>}
      {list.rows.length > 0 && first && (
        <div className="data-table review-table">
          <div className="data-table__wide table-wrap">
            <table className="table" aria-label={list.title}>
              <thead>
                <tr>
                  {columns.map((c) => <th key={c.key} scope="col" className={`align-${alignOf(c)}`}>{c.label}</th>)}
                  {acts && <th scope="col"><span className="visually-hidden">Actions</span></th>}
                </tr>
              </thead>
              <tbody>
                {rows.map((r) => (
                  <tr key={r.rowRef}>
                    <th scope="row">{cellText(first, r.cells)}</th>
                    {rest.map((c) => <td key={c.key} className={`align-${alignOf(c)}`}>{cellText(c, r.cells)}</td>)}
                    {acts && <td><ReviewActionButtons actions={r.actions} subject={cellText(first, r.cells)} busy={busy} onPick={(a) => onPick(a, r.rowRef, cellText(first, r.cells))} /><RowLink row={r} /></td>}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <ul className="data-table__cards">
            {rows.map((r) => (
              <li key={r.rowRef} className="table-card">
                <p className="table-card__title">{cellText(first, r.cells)}</p>
                <dl>{rest.map((c) => <div key={c.key}><dt>{c.label}</dt><dd>{cellText(c, r.cells)}</dd></div>)}</dl>
                {r.actions.length > 0 && <ReviewActionButtons actions={r.actions} subject={cellText(first, r.cells)} busy={busy} onPick={(a) => onPick(a, r.rowRef, cellText(first, r.cells))} />}
                <RowLink row={r} />
              </li>
            ))}
          </ul>
        </div>
      )}
      {list.rows.length > FIRST_ROWS && (
        <div className="work-actions">
          <Button icon={all ? ChevronUp : ChevronDown} variant="secondary" aria-expanded={all} onClick={() => setAll((v) => !v)}>
            {all ? 'Show fewer' : `Show ${list.rows.length === list.totalRows ? 'all' : 'the first'} ${list.rows.length}`}
          </Button>
        </div>
      )}
    </Card>
  )
}
