import { useState } from 'react'
import type { ReviewAction, ReviewList } from '../../../shared/api/types'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, ChevronDown, ChevronUp } from '../../../shared/ui/icons'
import { cellText, type ColumnInput, type Row } from '../../../shared/widgets/logic/table'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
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
  const [first] = columns
  return (
    <Card>
      {list.rows.length === 0 && <><h2>{list.title} <span className="muted">{list.totalRows}</span></h2><p className="muted">{list.emptyMessage}</p></>}
      {list.rows.length > 0 && first && (
        <ManagedTable
          tableId={`review-${list.key}`}
          title={list.title}
          headingLevel={3}
          columns={columns}
          rows={rows.map((r) => ({ ...r.cells, rowRef: r.rowRef }))}
          rowKey={(r) => String(r.rowRef)}
          totalRows={list.totalRows}
          {...(acts ? { rowActions: { label: 'Actions', render: (row: Row) => {
            const r = rows.find((x) => x.rowRef === row.rowRef)
            if (!r) return null
            const subject = cellText(first, r.cells)
            return <><ReviewActionButtons actions={r.actions} subject={subject} busy={busy} onPick={(a) => onPick(a, r.rowRef, subject)} /><RowLink row={r} /></> } } } : {})}
        />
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
