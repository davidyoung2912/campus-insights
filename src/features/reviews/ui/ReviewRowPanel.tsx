import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { queryKeys } from '../../../shared/api/queryKeys'
import { AskFigureButton } from '../../../shared/ask/AskFigure'
import { ThreadPanel } from '../../../shared/threads/ui/ThreadPanel'
import { addReviewEvidence, addReviewLine, getReviewRowDetail, removeReviewLine } from '../../../shared/api/reviewEndpoints'
import type { Envelope, ReviewAction, ReviewList, ReviewListRow, ReviewRecordDetail, ReviewRowDetail } from '../../../shared/api/types'
import { useWide } from '../../../shared/hooks/useWide'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { Field } from '../../../shared/ui/Field'
import { ChevronLeft, ChevronRight, FileText, PencilRuler, Plus, Trash2 } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate, formatValue } from '../../../shared/widgets/logic/format'
import { cellText, type ColumnInput } from '../../../shared/widgets/logic/table'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { rowDraft } from '../logic/rowDraft'
import { historyRiver } from '../logic/pictures'
import { Picture } from '../../../shared/visual/ui/Picture'
import { ReviewActionButtons } from './ReviewActionButtons'

interface Props {
  reviewCode: string
  list: ReviewList
  row: ReviewListRow
  /** Where this row is among those being stepped through, from 0. */
  at: number
  of: number
  onStep: (by: number) => void
  onAct: (action: ReviewAction, subject: string) => void
  onClose: () => void
  busy: boolean
  problem?: string
  /** Opens the tools drawer for this row; the panel steps aside while it is open. */
  onTools?: () => void
}

/** One row on its own: its figures, what can be done, and the records about it. Beside the list on a wide screen, over it on a phone. */
export function ReviewRowPanel({ reviewCode, list, row, at, of, onStep, onAct, onClose, busy, problem, onTools }: Props) {
  const Frame = useWide() ? DockPanel : Dialog
  const { owner, selection } = useWorkspace()
  const propertyId = selection?.propertyId
  const columns = list.columns as ColumnInput[]
  const subject = columns[0] ? cellText(columns[0], row.cells) : row.rowRef
  const key = queryKeys.analytics(owner, `review-${reviewCode}-row`, { propertyId, rowRef: row.rowRef })
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getReviewRowDetail(reviewCode, row.rowRef, propertyId, signal) })
  const records = query.data?.data.records ?? []
  return (
    <Frame title={subject} subtext={`${list.title}, ${at + 1} of ${of}`} icon={FileText} onClose={onClose}>
      <div className="work-actions">
        <Button icon={ChevronLeft} variant="secondary" disabled={at === 0} onClick={() => onStep(-1)}>Previous</Button>
        <Button icon={ChevronRight} variant="secondary" disabled={at >= of - 1} onClick={() => onStep(1)}>Next</Button>
        {onTools && <Button icon={PencilRuler} variant="secondary" onClick={onTools}>Tools for this row</Button>}
      </div>
      {problem && <Banner kind="danger" title="That was not saved"><p>{problem}</p></Banner>}
      <dl className="review-row">{columns.map((c) => <div key={c.key}><dt>{c.label}</dt><dd>{cellText(c, row.cells)}</dd></div>)}</dl>
      {row.actions.length > 0 && <div className="work-actions"><ReviewActionButtons actions={row.actions} subject={subject} busy={busy} onPick={(a) => onAct(a, subject)} /></div>}
      <details key={row.rowRef}>
        <summary>Winston's draft note</summary>
        <textarea className="field__input" rows={4} aria-label="Draft note, edit before using" defaultValue={rowDraft(list.title, columns, row.cells, row.actions)} />
      </details>
      {propertyId && <div className="work-actions"><AskFigureButton anchor={{ propertyId, anchorKind: 'REVIEW', anchorCode: reviewCode, rowRef: row.rowRef.slice(0, 100), label: subject }} /></div>}
      {query.isPending && <PageLoading label="Loading the record" />}
      {query.isError && <Banner kind="warning" title="The history could not be loaded"><p>{saveProblem(query.error)}</p></Banner>}
      {query.isSuccess && records.length === 0 && <p className="muted">Nothing has been recorded about this yet.</p>}
      {records.map((record) => (
        <Record key={record.recordId} reviewCode={reviewCode} record={record} queryKey={key} />
      ))}
    </Frame>
  )
}

function Record({ reviewCode, record, queryKey }: { reviewCode: string; record: ReviewRecordDetail; queryKey: readonly unknown[] }) {
  const client = useQueryClient()
  // A write returns this record alone, so it replaces that one among the row's records.
  const change = useMutation({
    mutationFn: (write: () => Promise<Envelope<ReviewRowDetail>>) => write(),
    onSuccess: (result) => client.setQueryData<Envelope<ReviewRowDetail>>(queryKey, (old) =>
      old && { ...old, data: { ...old.data, records: old.data.records.map((r) => result.data.records.find((x) => x.recordId === r.recordId) ?? r) } }),
  })
  return (
    <section className="review-record" aria-label={record.title}>
      <h3>{record.title}</h3>
      <ol className="review-stages">
        {record.stages.map((s) => <li key={s.status} aria-current={s.current ? 'step' : undefined}>{s.label}</li>)}
      </ol>
      {change.isError && <Banner kind="danger" title="That was not saved"><p>{saveProblem(change.error)}</p></Banner>}
      {(record.lines.length > 0 || record.canAdd) && <h4>What makes it up</h4>}
      {record.lines.length > 0 && (
        <ul className="review-lines">
          {record.lines.map((l) => (
            <li key={l.lineId}>
              <span>{l.description}</span><span>{formatValue(l.amount, 'CURRENCY')}</span>
              {record.canAdd && <Button icon={Trash2} variant="secondary" aria-label={`Remove: ${l.description}`} disabled={change.isPending} onClick={() => change.mutate(() => removeReviewLine(reviewCode, record.recordId, l.lineId))}>Remove</Button>}
            </li>
          ))}
          <li className="review-lines__total"><span>Total of the lines</span><span>{formatValue(record.linesTotal, 'CURRENCY')}</span></li>
        </ul>
      )}
      {record.linesChart && <ChartWidget chart={record.linesChart} headingLevel={3} />}
      {record.canAdd && (
        <AddForm busy={change.isPending} button="Add line" first={{ label: 'Line description', max: 160 }} second={{ label: 'Amount', decimal: true }}
          onAdd={(description, amount, done) => change.mutate(() => addReviewLine(reviewCode, record.recordId, { description, amount: Number(amount) }), { onSuccess: done })} />
      )}
      {(record.evidence.length > 0 || record.canAdd) && <h4>Evidence</h4>}
      {record.evidence.length > 0 && <ul>{record.evidence.map((e) => <li key={e.referenceCode}>{e.title}: <code>{e.referenceCode}</code> <span className="muted">added by {e.addedByName}</span></li>)}</ul>}
      {record.canAdd && (
        <AddForm busy={change.isPending} button="Add evidence" first={{ label: 'Document name', max: 160 }} second={{ label: 'Reference code', max: 60 }}
          onAdd={(title, referenceCode, done) => change.mutate(() => addReviewEvidence(reviewCode, record.recordId, { title, referenceCode }), { onSuccess: done })} />
      )}
      <h4>History</h4>
      <Picture id="review-history" data={historyRiver(record)} />
      <ul>{record.history.map((h, i) => <li key={i}>{h.label} by {h.byName} on {formatDate(h.date)}{h.note ? `: ${h.note}` : ''}</li>)}</ul>
      <ThreadPanel subjectType="REVIEW" subjectId={record.recordId} />
    </section>
  )
}

function AddForm({ button, first, second, onAdd, busy }: { button: string; first: { label: string; max: number }; second: { label: string; max?: number; decimal?: boolean }; onAdd: (a: string, b: string, done: () => void) => void; busy: boolean }) {
  const [a, setA] = useState('')
  const [b, setB] = useState('')
  const submit = (e: FormEvent) => {
    e.preventDefault()
    onAdd(a.trim(), b.trim(), () => { setA(''); setB('') })
  }
  const ready = a.trim() !== '' && b.trim() !== '' && (!second.decimal || Number.isFinite(Number(b)))
  return (
    <form className="form-flow" onSubmit={submit}>
      <Field label={first.label} maxLength={first.max} value={a} onChange={(e) => setA(e.target.value)} />
      <Field label={second.label} maxLength={second.max} inputMode={second.decimal ? 'decimal' : undefined} value={b} onChange={(e) => setB(e.target.value)} />
      <Button icon={Plus} type="submit" variant="secondary" disabled={busy || !ready}>{button}</Button>
    </form>
  )
}
