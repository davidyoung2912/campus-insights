import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { answerFigureQuestion, askFigureQuestion, getFigureQuestions } from '../api/caseEndpoints'
import { queryKeys } from '../api/queryKeys'
import type { FigureQuestionData, FigureQuestions } from '../api/types'
import { saveProblem } from '../property/saveProblem'
import { Banner } from '../ui/Banner'
import { EarlierAnswers } from '../knowledge/EarlierAnswers'
import { Button, LinkButton } from '../ui/Button'
import { Dialog } from '../ui/Dialog'
import { Field, SelectField } from '../ui/Field'
import { BookOpen, MessageCircleQuestion, Send } from '../ui/icons'
import { PageLoading } from '../ui/Skeleton'
import { formatDate } from '../widgets/logic/format'
import { useWorkspace } from '../workspace/useWorkspace'

export interface FigureAnchor { propertyId: string; anchorKind: 'METRIC' | 'REVIEW'; anchorCode: string; rowRef?: string; label: string }

/** "Ask about this": what has been asked and answered about one figure, then the form. Answers stay here, so the next person sees them before asking. */
export function AskFigureButton({ anchor }: { anchor: FigureAnchor }) {
  const [open, setOpen] = useState(false)
  return (
    <>
      <Button icon={MessageCircleQuestion} variant="secondary" onClick={() => setOpen(true)}>Ask</Button>
      {open && (
        <Dialog title={`Ask about ${anchor.label}`} icon={MessageCircleQuestion} onClose={() => setOpen(false)}>
          <FigureQuestionsBody anchor={anchor} />
        </Dialog>
      )}
    </>
  )
}

function FigureQuestionsBody({ anchor }: { anchor: FigureAnchor }) {
  const { owner, selection } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.work(owner, 'figure-questions', { propertyId: anchor.propertyId, code: anchor.anchorCode })
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getFigureQuestions(anchor.propertyId, anchor.anchorKind, anchor.anchorCode, signal) })
  const refresh = () => client.invalidateQueries({ queryKey: queryKeys.work(owner) })
  const data: FigureQuestions | undefined = query.data?.data
  const [text, setText] = useState('')
  const [who, setWho] = useState('')
  const [by, setBy] = useState('')
  const ask = useMutation({
    mutationFn: () => askFigureQuestion({
      propertyId: anchor.propertyId, anchorKind: anchor.anchorKind, anchorCode: anchor.anchorCode, rowRef: anchor.rowRef, academicYearId: selection?.academicYearId, termType: selection?.termType,
      text: text.trim(), respondBy: by, userIds: who.startsWith('user:') ? [who.slice(5)] : undefined, dutyCode: who.startsWith('duty:') ? who.slice(5) : undefined,
    }),
    onSuccess: () => { setText(''); setWho(''); return refresh() },
  })
  const submit = (e: FormEvent) => { e.preventDefault(); ask.mutate() }
  // Questions about this row first; the others about the same figure follow.
  const questions = [...(data?.questions ?? [])].sort((a, b) => Number(b.rowRef === (anchor.rowRef ?? '')) - Number(a.rowRef === (anchor.rowRef ?? '')))
  return (
    <>
      {query.isPending && <PageLoading label="Loading questions" />}
      {query.isError && <Banner kind="warning" title="Questions could not be loaded"><p>{saveProblem(query.error)}</p></Banner>}
      {questions.length > 0 && <ul className="ranking__list">{questions.map((q) => <Question key={q.questionId} q={q} propertyId={anchor.propertyId} onAnswered={refresh} />)}</ul>}
      {data && (
        <form className="form-flow" onSubmit={submit} noValidate>
          <Field label="Your question" value={text} maxLength={500} onChange={(e) => setText(e.target.value)} />
          <EarlierAnswers question={text} />
          <SelectField label="Ask" value={who} emptyLabel="Choose who" onChange={setWho}
            options={[...data.duties.map((d) => ({ value: `duty:${d.code}`, label: `Whoever handles ${d.label.toLowerCase()}` })), ...data.people.map((p) => ({ value: `user:${p.userId}`, label: p.displayName }))]} />
          <Field label="Answer needed by" type="date" value={by} onChange={(e) => setBy(e.target.value)} />
          <Button icon={Send} type="submit" disabled={ask.isPending || !text.trim() || !who || !by}>Send</Button>
        </form>
      )}
      {ask.isError && <Banner kind="danger" title="Your question was not sent"><p>{saveProblem(ask.error)}</p></Banner>}
    </>
  )
}

function Question({ q, propertyId, onAnswered }: { q: FigureQuestionData; propertyId: string; onAnswered: () => unknown }) {
  const [text, setText] = useState('')
  const answer = useMutation({ mutationFn: () => answerFigureQuestion(q.questionId, text.trim()), onSuccess: () => onAnswered() })
  return (
    <li className="item">
      <p>{q.text}</p>
      <p className="item__meta">
        {q.answer ? <span className="badge badge--good">Explained</span> : <span className="badge badge--watch">Open</span>}
        <span>{q.askedByName} to {q.askedOf.map((t) => (t.me ? 'you' : t.displayName)).join(', ')}, {formatDate(q.askedAtUtc)}</span>
        {!q.answer && <span>by {formatDate(q.respondBy)}</span>}
      </p>
      {q.answer && <p><strong>{q.answeredByName}</strong>, {q.answeredAtUtc && formatDate(q.answeredAtUtc)}: {q.answer}</p>}
      {q.answer && (
        <LinkButton icon={BookOpen} variant="secondary" to="/work/answers" state={{ question: q.text, answer: q.answer, propertyId, sourceType: 'FIGURE_QUESTION', sourceId: q.questionId }}>Save as how we do this</LinkButton>
      )}
      {q.canAnswer && (
        <div className="form-flow">
          <Field label="Your answer" value={text} maxLength={1000} onChange={(e) => setText(e.target.value)} />
          <Button icon={Send} disabled={answer.isPending || !text.trim()} onClick={() => answer.mutate()}>Answer</Button>
        </div>
      )}
      {answer.isError && <Banner kind="danger" title="Your answer was not saved"><p>{saveProblem(answer.error)}</p></Banner>}
    </li>
  )
}
