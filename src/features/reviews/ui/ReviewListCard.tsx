import { useState } from 'react'
import type { ReviewAction, ReviewList, ReviewListRow } from '../../../shared/api/types'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, CheckCheck, ListChecks, Play, Search, X } from '../../../shared/ui/icons'
import { cellText, type ColumnInput, type Row } from '../../../shared/widgets/logic/table'
import { useReportTicked } from '../../../shared/tools/useReportRows'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { bulkActions, canSelect, FIRST_ROWS, shownRows } from '../logic/reviewModel'
import { ReviewActionButtons } from './ReviewActionButtons'

function RowLink({ row }: { row: ReviewListRow }) {
  const link = row.link
  if (!link) return null
  const state = typeof link.paceShiftPoints === 'number' ? { paceShiftPoints: link.paceShiftPoints } : undefined
  return <LinkButton icon={ArrowRight} variant="secondary" to={link.route} state={state}>{link.label}</LinkButton>
}

export interface ListHandlers {
  onPick: (action: ReviewAction, rowRef: string, subject: string) => void
  onBulk: (action: ReviewAction, rowRefs: string[]) => void
  /** Open one row, with the rows that can be stepped to from it. */
  onOpen: (list: ReviewList, rows: readonly ReviewListRow[], rowRef: string) => void
  busy: boolean
}

/** One list of a review: a table where there is room, cards on a phone, with each row's actions beside it, and one action across the rows selected. */
export function ReviewListCard({ list, queue, label, onPick, onBulk, onOpen, busy }: { list: ReviewList; queue: string | null; label: string | null } & ListHandlers) {
  const [selecting, setSelecting] = useState(false)
  const [chosen, setChosen] = useState<ReadonlySet<string>>(new Set())
  const columns = list.columns as ColumnInput[]
  const { rows, byLabel } = shownRows(list, queue, label)
  const [first] = columns
  // A row hidden by a queue or a pick, or gone after a change, is not acted on.
  const selected = new Set(rows.filter((r) => chosen.has(r.rowRef) && canSelect(r)).map((r) => r.rowRef))
  const selectable = rows.filter(canSelect)
  const nameOf = (r: ReviewListRow) => (first ? cellText(first, r.cells) : r.rowRef)
  const toggle = (rowRef: string) => setChosen((c) => { const next = new Set(c); if (!next.delete(rowRef)) next.add(rowRef); return next })
  const stop = () => { setSelecting(false); setChosen(new Set()) }
  const acts = rows.filter((r) => r.actions.length > 0)
  const narrowed = queue !== null || byLabel
  useReportTicked(selectable.length > 1 ? list.title : null, columns, rows.filter((r) => selected.has(r.rowRef)).map((r) => r.cells))
  return (
    <Card>
      {rows.length === 0 && <><h2>{list.title} <span className="muted">{narrowed ? 0 : list.totalRows}</span></h2><p className="muted">{narrowed ? 'Nothing here in this queue.' : list.emptyMessage}</p></>}
      {rows.length > 0 && first && (
        <>
          <div className="work-actions">
            {acts.length > 0 && <Button icon={Play} variant="secondary" onClick={() => onOpen(list, acts, acts[0]!.rowRef)}>Step through {acts.length}</Button>}
            {selectable.length > 1 && !selecting && <Button icon={ListChecks} variant="secondary" onClick={() => setSelecting(true)}>Select rows</Button>}
            {selecting && (
              <>
                <span role="status">{selected.size} selected</span>
                <Button icon={CheckCheck} variant="secondary" onClick={() => setChosen(new Set(selectable.map((r) => r.rowRef)))}>Select all {selectable.length}</Button>
                {bulkActions(rows, selected).map((a) => (
                  <Button key={a.actionCode} icon={CheckCheck} disabled={busy} onClick={() => { onBulk(a, [...selected]); stop() }}>{a.label}: {selected.size}</Button>
                ))}
                <Button icon={X} variant="secondary" onClick={stop}>Stop selecting</Button>
              </>
            )}
          </div>
          <ManagedTable
            tableId={`review-${list.key}`}
            title={list.title}
            headingLevel={3}
            columns={columns}
            rows={rows.map((r) => ({ ...r.cells, rowRef: r.rowRef }))}
            rowKey={(r) => String(r.rowRef)}
            totalRows={list.totalRows}
            initialRows={FIRST_ROWS}
            rowActions={{ label: 'Actions', render: (row: Row) => {
              const r = rows.find((x) => x.rowRef === row.rowRef)
              if (!r) return null
              const subject = nameOf(r)
              return (
                <>
                  {selecting && canSelect(r) && (
                    <label className="review-select"><input type="checkbox" checked={selected.has(r.rowRef)} onChange={() => toggle(r.rowRef)} /> Select<span className="visually-hidden"> {subject}</span></label>
                  )}
                  <Button icon={Search} variant="secondary" aria-label={`Details: ${subject}`} onClick={() => onOpen(list, rows, r.rowRef)}>Details</Button>
                  <ReviewActionButtons actions={r.actions} subject={subject} busy={busy} onPick={(a) => onPick(a, r.rowRef, subject)} />
                  <RowLink row={r} />
                </>
              )
            } }}
          />
        </>
      )}
    </Card>
  )
}
