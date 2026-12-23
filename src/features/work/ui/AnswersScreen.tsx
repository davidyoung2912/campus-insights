import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useId, useState, type FormEvent } from 'react'
import { Link, useLocation, useSearchParams, useNavigate } from 'react-router'
import { createKnowledge, decideCaseTemplate, listKnowledge, listSavedCaseTemplates, retireKnowledge, searchKnowledge, updateKnowledge } from '../../../shared/api/knowledgeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { KnowledgeList, KnowledgeNoteData, KnowledgeSaveRequest, SavedCaseTemplate } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Archive, BookOpen, Check, Pencil, Plus, Save, Search, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { problemText } from '../logic/problemText'
import { isGuid } from '../logic/workRules'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { reviewRail } from '../logic/pictures'

type Draft = Partial<KnowledgeSaveRequest>

/** How we do this: saved answers with an owner and a review date, a search across what was said and decided, and case templates waiting for a manager. */
export default function AnswersScreen() {
  const { owner } = useWorkspace()
  const [params] = useSearchParams()
  const noteId = params.get('note') ?? ''
  const one = isGuid(noteId) ? noteId : undefined
  // An answered question can be carried here to be saved; the person still reviews it.
  // It is taken out of the history entry once read, or Back to this page would open the form again.
  const location = useLocation()
  const navigate = useNavigate()
  const [carried] = useState(() => location.state as Draft | null)
  const [adding, setAdding] = useState(carried?.question !== undefined)
  useEffect(() => {
    if ((location.state as Draft | null)?.question !== undefined) void navigate({ pathname: location.pathname, search: location.search }, { replace: true, state: null })
  }, [location, navigate])
  const query = useQuery({ queryKey: queryKeys.work(owner, 'knowledge', { noteId: one ?? '' }), queryFn: ({ signal }) => listKnowledge({ noteId: one }, signal) })
  const list = query.data?.data
  const onAsk = useAskAboutMark('Saved answers')
  useReportRows(...LISTS.answers, list?.notes ?? [])
  return (
    <>
      <PageHeader title="How we do this" subtext="Answers worth keeping" back icon={BookOpen} />
      <div className="page">
        <SearchCard />
        {query.isPending && <PageLoading label="Loading answers" />}
        {query.isError && <Banner kind="warning" title="Answers could not be loaded"><p>{problemText(query.error, 'loading answers')}</p></Banner>}
        {list?.canWrite && !adding && <div className="button-row"><Button icon={Plus} onClick={() => setAdding(true)}>Save an answer</Button></div>}
        {list && adding && <Card><h2>Save an answer</h2><NoteForm list={list} draft={carried ?? {}} onDone={() => setAdding(false)} /></Card>}
        {one && <p><Link to="/work/answers">All saved answers</Link></p>}
        {list && list.notes.length === 0 && <p className="muted">No saved answers.</p>}
        {list && <Picture id="answer-reviews" data={reviewRail(list.notes)} onAsk={onAsk} />}
        {list?.notes.map((n) => <Note key={n.id} n={n} list={list} />)}
        <Templates />
      </div>
    </>
  )
}

function SearchCard() {
  const { owner } = useWorkspace()
  const [text, setText] = useState('')
  const [asked, setAsked] = useState('')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'knowledge-search', { q: asked }), queryFn: ({ signal }) => searchKnowledge(asked, signal), enabled: asked !== '' })
  return (
    <Card>
      <form className="form-flow" role="search" onSubmit={(e) => { e.preventDefault(); setAsked(text.trim()) }}>
        <Field label="Search answers, conversations, decisions and announcements" type="search" value={text} maxLength={100} onChange={(e) => setText(e.target.value)} />
        <Button icon={Search} type="submit" disabled={text.trim().length < 3}>Search</Button>
      </form>
      {query.isError && <p role="alert">{problemText(query.error, 'searching')}</p>}
      {query.data && query.data.data.length === 0 && <p className="muted">Nothing found in what you can see.</p>}
      <ul className="plain-list">
        {query.data?.data.map((h) => (
          <li key={`${h.kind}-${h.id}`}><span className="badge badge--neutral">{h.kind === 'NOTE' ? 'Answer' : h.kind[0] + h.kind.slice(1).toLowerCase()}</span> <Link to={h.route}>{h.title}</Link> <span className="muted">{formatDate(h.date)}</span><br />{h.snippet}</li>
        ))}
      </ul>
    </Card>
  )
}

function Note({ n, list }: { n: KnowledgeNoteData; list: KnowledgeList }) {
  const [editing, setEditing] = useState(false)
  const retire = useWorkMutation(() => retireKnowledge(n.id))
  return (
    <Card>
      <h2>{n.title}</h2>
      <p className="item__meta">
        {n.reviewDue && <span className="badge badge--watch">Due for review</span>}
        {n.retired && <span className="badge badge--neutral">Retired</span>}
        <span>{n.propertyName ?? 'All properties'}</span><span>{n.ownerName}</span><span>Review by {formatDate(n.reviewDate)}</span>
      </p>
      {editing ? <NoteForm list={list} note={n} draft={{ ...n, propertyId: n.propertyId ?? undefined }} onDone={() => setEditing(false)} /> : (
        <>
          <p><strong>{n.question}</strong></p>
          <p>{n.answer}</p>
          {n.canChange && !n.retired && (
            <div className="button-row">
              <Button icon={Pencil} variant="secondary" onClick={() => setEditing(true)}>Change</Button>
              <Button icon={Archive} variant="secondary" disabled={retire.isPending} onClick={() => retire.mutate(undefined)}>Retire</Button>
            </div>
          )}
        </>
      )}
      {retire.isError && <p role="alert">{problemText(retire.error, 'retiring the answer')}</p>}
    </Card>
  )
}

function NoteForm({ list, note, draft, onDone }: { list: KnowledgeList; note?: KnowledgeNoteData; draft: Draft; onDone: () => void }) {
  const answerId = useId()
  const [f, setF] = useState({ title: draft.title ?? '', question: draft.question ?? '', answer: draft.answer ?? '', propertyId: draft.propertyId ?? '', playbook: draft.playbookCode ?? '', review: draft.reviewDate ?? '' })
  const set = (key: keyof typeof f) => (value: string) => setF({ ...f, [key]: value })
  const save = useWorkMutation((body: KnowledgeSaveRequest) => (note ? updateKnowledge(note.id, body) : createKnowledge(body)))
  const submit = (e: FormEvent) => {
    e.preventDefault()
    save.mutate({
      title: f.title.trim(), question: f.question.trim(), answer: f.answer.trim(), propertyId: f.propertyId || undefined, dutyCode: draft.dutyCode ?? undefined,
      playbookCode: f.playbook.trim().toUpperCase() || undefined, sourceType: draft.sourceType, sourceId: draft.sourceId ?? undefined, reviewDate: f.review || undefined,
    }, { onSuccess: onDone })
  }
  return (
    <form className="form-flow" onSubmit={submit} noValidate>
      <Field label="Title" value={f.title} maxLength={120} onChange={(e) => set('title')(e.target.value)} />
      <Field label="Question" value={f.question} maxLength={300} onChange={(e) => set('question')(e.target.value)} />
      <div className="field">
        <div className="field__top"><label htmlFor={answerId}>Answer</label></div>
        <textarea id={answerId} className="field__input" rows={5} maxLength={1500} value={f.answer} onChange={(e) => set('answer')(e.target.value)} />
        <p className="muted">No resident names or contacts.</p>
      </div>
      <SelectField label="Property" value={f.propertyId} emptyLabel={list.canWriteCompany ? 'All properties' : 'Choose a property'} options={list.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={set('propertyId')} />
      <Field label="Playbook step code" value={f.playbook} maxLength={40} hint="Optional. The page then shows on that step." onChange={(e) => set('playbook')(e.target.value)} />
      <Field label="Review by" type="date" value={f.review} onChange={(e) => set('review')(e.target.value)} />
      {save.isError && <Banner kind="danger" title="That was not saved"><p>{problemText(save.error, 'the answer')}</p></Banner>}
      <div className="button-row">
        <Button icon={Save} type="submit" disabled={save.isPending || !f.title.trim() || !f.question.trim() || !f.answer.trim()}>Save</Button>
        <Button icon={X} variant="secondary" onClick={onDone}>Cancel</Button>
      </div>
    </form>
  )
}

function Templates() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'case-templates'), queryFn: ({ signal }) => listSavedCaseTemplates(signal) })
  const templates = query.data?.data ?? []
  if (templates.length === 0) return null
  return (
    <Card>
      <h2>Case templates from closed cases</h2>
      <ul className="ranking__list">{templates.map((t) => <Template key={t.id} t={t} />)}</ul>
    </Card>
  )
}

function Template({ t }: { t: SavedCaseTemplate }) {
  const [reason, setReason] = useState('')
  const decide = useWorkMutation((approve: boolean) => decideCaseTemplate(t.id, approve, reason.trim() || undefined))
  return (
    <li className="item">
      <p><strong>{t.label}</strong></p>
      <p className="item__meta"><span className="badge badge--info">{t.state[0] + t.state.slice(1).toLowerCase()}</span><Link to={`/work/cases/${t.caseId}`}>The case</Link><span>Proposed by {t.proposedByName}</span></p>
      {t.reason && <p>{t.reason}</p>}
      {t.canDecide && (
        <div className="form-flow">
          <Button icon={Check} disabled={decide.isPending} onClick={() => decide.mutate(true)}>Approve</Button>
          <Field label="Or say why not" value={reason} maxLength={300} onChange={(e) => setReason(e.target.value)} />
          <Button icon={X} variant="secondary" disabled={decide.isPending || reason.trim().length < 5} onClick={() => decide.mutate(false)}>Return it</Button>
        </div>
      )}
      {decide.isError && <p role="alert">{problemText(decide.error, 'the decision')}</p>}
    </li>
  )
}
