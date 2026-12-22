import { useCallback, useId, useState } from 'react'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { Card } from '../../ui/Card'
import { Field } from '../../ui/Field'
import { formatDate } from '../../widgets/logic/format'
import { useAddNote, useNotes, useRemoveNote, type NoteAnchor } from '../hooks/useNotes'
import { changeProblem } from '../logic/problem'
import { MAX_NOTE, monthStart, noteProblems } from '../logic/notesModel'
import { Trash2, StickyNote } from '../../ui/icons'
import { NoteThread } from './NoteThread'

/** Notes on a property or a report: who wrote what and when, with a form to add one. A note on a property shows to everyone who can see the property. */
export function NotesPanel({ anchor, heading = 'Notes', level = 2, focusId }: { anchor: NoteAnchor; heading?: string; level?: 2 | 4; focusId?: string | null }) {
  // The drawer can show notes beside a page that already has its own notes, so the heading id must be unique.
  const headingId = useId()
  const Heading = `h${level}` as const
  const q = useNotes(anchor)
  const add = useAddNote()
  const remove = useRemoveNote()
  const [f, setF] = useState({ body: '', metric: '', month: '' })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const onReport = !!anchor.reportId
  // The note a notice is about is brought into view once it has loaded.
  const focusRef = useCallback((el: HTMLDivElement | null) => { el?.scrollIntoView({ block: 'center' }); el?.focus() }, [])
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found = noteProblems(onReport ? { ...f, metric: '', month: '' } : f)
    setErrors(found)
    if (Object.keys(found).length) return
    add.mutate({ ...anchor, body: f.body.trim(), ...(onReport ? {} : { metricCode: f.metric.trim() || undefined, periodMonthStartDate: monthStart(f.month) ?? undefined }) }, { onSuccess: () => setF({ body: '', metric: '', month: '' }) })
  }
  const items = q.data?.data.items ?? []
  return (
    <section aria-labelledby={headingId} className="page__section">
      <Heading id={headingId}>{heading}</Heading>
      {q.isError && <p role="alert">Notes could not be loaded.</p>}
      {q.isSuccess && items.length === 0 && <p>No notes yet.</p>}
      {items.map((n) => (
        <Card key={n.annotationId}>
          {n.annotationId === focusId && <div ref={focusRef} tabIndex={-1}><span className="badge badge--info">The note you were told about</span></div>}
          <p>{n.body}</p>
          <p className="muted">{n.authorName}, {formatDate(n.createdAtUtc)}{n.metricCode ? `, ${n.metricCode}` : ''}{n.periodMonthStartDate ? `, ${n.periodMonthStartDate.slice(0, 7)}` : ''}</p>
          <NoteThread noteId={n.annotationId} propertyId={n.propertyId} author={`${n.authorName}, ${formatDate(n.createdAtUtc)}`} />
          {n.canRemove && <Button icon={Trash2} variant="secondary" disabled={remove.isPending} onClick={() => remove.mutate(n.annotationId)}>Remove note from {n.authorName}, {formatDate(n.createdAtUtc)}</Button>}
        </Card>
      ))}
      {remove.isError && <Banner kind="danger" title="The note was not removed">{changeProblem(remove.error)}</Banner>}
      <Card>
        <form className="form-flow" onSubmit={submit} noValidate>
          <Field label="Add a note" maxLength={MAX_NOTE} value={f.body} onChange={(e) => setF({ ...f, body: e.target.value })} {...(errors.body ? { error: errors.body } : {})} />
          {!onReport && (
            <>
              <Field label="About metric (optional)" hint="For example OCC-005." value={f.metric} onChange={(e) => setF({ ...f, metric: e.target.value })} {...(errors.metric ? { error: errors.metric } : {})} />
              <Field label="About month (optional)" hint="YYYY-MM" value={f.month} onChange={(e) => setF({ ...f, month: e.target.value })} {...(errors.month ? { error: errors.month } : {})} />
            </>
          )}
          <Button icon={StickyNote} type="submit" disabled={add.isPending}>{add.isPending ? 'Saving' : 'Add note'}</Button>
        </form>
        {add.isError && <Banner kind="danger" title="The note was not added">{changeProblem(add.error)}</Banner>}
      </Card>
    </section>
  )
}
