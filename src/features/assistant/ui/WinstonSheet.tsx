import { useEffect, useId, useRef, useState } from 'react'
import { Link, matchPath, useLocation, useNavigate } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { WinstonPageData, WinstonProposalParams } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { useWide } from '../../../shared/hooks/useWide'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { Compass } from '../../../shared/ui/icons'
import type { AskRequest } from '../../../shared/winston/askContext'
import { isKind, KIND_LABEL, seedFor, type ProposalKind } from '../../../shared/winston/proposals'
import { typedDetails, typedStep } from '../../../shared/winston/typedStep'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAsk } from '../hooks/useAssistant'
import { MAX_QUESTION_CHARS, askErrorMessage, pushTurn, questionProblem, replaceTurn, type Turn } from '../logic/assistantModel'
import { previousFor, propertyNamed, subjectAfter, type Subject } from '../logic/followUp'
import { starterQuestion } from '../logic/winstonPages'
import { PageTour } from './PageTour'
import { ProposalReview } from './ProposalReview'
import { TurnCard } from './TurnCard'

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/**
 * Winston on the page the person is on (Winston everywhere, X0). It opens with what Winston can do here (the page's starter questions), never an empty box, and never opens by itself.
 * The page key is sent with each question; the server checks it against its catalogue. A property page also sends its public property id. Answers stay in memory until the sheet closes.
 */
export default function WinstonSheet({ page, canAsk, jobs, request, onClose }: { page: WinstonPageData; canAsk: boolean; jobs: readonly string[]; request: (AskRequest & { n: number }) | null; onClose: () => void }) {
  const { selection } = useWorkspace()
  const location = useLocation()
  const navigate = useNavigate()
  const ask = useAsk()
  const inputId = useId()
  const errorId = useId()
  const [text, setText] = useState('')
  const [problem, setProblem] = useState<string | null>(null)
  const [turns, setTurns] = useState<Turn[]>([])
  const counter = useRef(0)
  const subject = useRef<Subject | null>(null)
  const { filters } = useWorkspace()
  // `n` makes asking for the same step again start it afresh.
  const [reviewing, setReviewing] = useState<{ kind: ProposalKind; n: number; typed: WinstonProposalParams } | null>(null)
  const review = (kind: ProposalKind, typed: WinstonProposalParams = {}) => setReviewing((last) => ({ kind, typed, n: (last?.n ?? 0) + 1 }))
  // Only kinds the server offers here and this page can seed (for example a comment needs an action in the address).
  const offered = page.proposals.filter(isKind).flatMap((kind) => { const seed = seedFor(kind, page, location.pathname); return seed ? [{ kind, seed }] : [] })
  const current = offered.find((o) => o.kind === reviewing?.kind)
  // Docked beside the page on wide screens, a dialog below that.
  const Frame = useWide() ? DockPanel : Dialog
  const scope = selection ? dashboardQuery(selection) : {}
  const routeProperty = matchPath(page.route, location.pathname)?.params.propertyId
  const propertyId = routeProperty && GUID.test(routeProperty) ? routeProperty : scope.propertyId

  const submit = (question: string, about?: string) => {
    const p = questionProblem(question)
    setProblem(p)
    if (p) return
    // A command such as "save this view" opens its review; it is not sent anywhere.
    const step = typedStep(question, offered.map((o) => o.kind))
    if (step) {
      review(step, typedDetails(step, question))
      setText('')
      return
    }
    const id = `w${++counter.current}`
    setTurns((t) => pushTurn(t, { id, question: question.trim() }))
    setText('')
    const named = propertyNamed(question, filters?.properties ?? [])
    const property = about ?? named ?? propertyId
    const previous = previousFor(subject.current, named)
    const context = { page: { pageCode: page.key }, ...(property ? { propertyId: property } : {}), ...(!property && scope.regionId ? { regionId: scope.regionId } : {}), ...(previous ? { previous } : {}) }
    // The promise, not per-call callbacks: a question sent as the sheet mounts must still get its answer.
    ask.mutateAsync({ question: question.trim(), context }).then(
      (r) => {
        subject.current = subjectAfter(subject.current, question.trim(), r.data)
        setTurns((t) => replaceTurn(t, id, { answer: r.data }))
      },
      (e: unknown) => setTurns((t) => replaceTurn(t, id, { error: isApiError(e) ? askErrorMessage(e.code, e.message) : askErrorMessage(undefined) })),
    )
  }

  // A question handed in by an "Ask Winston" button on the page: sent once each time one is pressed.
  const sent = useRef(0)
  useEffect(() => {
    if (!request || !canAsk || sent.current === request.n) return
    sent.current = request.n
    submit(request.question, request.propertyId)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [request, canAsk])

  return (
    <Frame title="Winston" subtext={`Help on ${page.title}. Winston reads what you can already see and changes nothing without your confirmation.`} icon={Compass} onClose={onClose}>
      <div className="stack winston-sheet">
        {page.key === 'home' && jobs.length > 0 && (
          <section aria-labelledby="winston-jobs-h">
            <h3 id="winston-jobs-h">For your role</h3>
            <ul>{jobs.map((j) => <li key={j}>{j}</li>)}</ul>
          </section>
        )}
        {canAsk && <section aria-labelledby="winston-starters-h">
          <h3 id="winston-starters-h">Ask about this page</h3>
          <ul className="plain-list">
            {page.starters.map((s) => <li key={s}><Button variant="tertiary" disabled={ask.isPending} onClick={() => submit(starterQuestion(s))}>{s}</Button></li>)}
          </ul>
        </section>}
        <PageTour title={page.title} steps={page.guide} />
        {current ? (
          <ProposalReview key={`${current.kind}-${reviewing?.n}`} kind={current.kind} seed={{ ...current.seed, ...reviewing?.typed }} pageCode={page.key} onDone={() => setReviewing(null)} onLeave={onClose} />
        ) : offered.length > 0 && (
          <section aria-labelledby="winston-prepare-h">
            <h3 id="winston-prepare-h">What I can prepare here</h3>
            <p className="muted">You review each step; nothing happens until you confirm.</p>
            <ul className="plain-list">
              {offered.map((o) => <li key={o.kind}><Button variant="secondary" onClick={() => review(o.kind)}>{KIND_LABEL[o.kind]}</Button></li>)}
            </ul>
          </section>
        )}
        {canAsk && <form onSubmit={(e) => { e.preventDefault(); submit(text) }} noValidate>
          <div className="field">
            <div className="field__top"><label htmlFor={inputId}>Or ask your own question</label></div>
            <textarea id={inputId} className="field__input" rows={2} maxLength={MAX_QUESTION_CHARS} value={text} onChange={(e) => setText(e.target.value)}
              aria-invalid={problem ? true : undefined} aria-describedby={problem ? errorId : undefined} />
            {problem && <p id={errorId} className="field__error"><span>{problem}</span></p>}
          </div>
          <Button type="submit" disabled={ask.isPending}>{ask.isPending ? 'Asking…' : 'Ask'}</Button>
        </form>}
        <section aria-live="polite" aria-label="Answers">
          {[...turns].reverse().map((t) => (
            <TurnCard key={t.id} turn={t} busy={ask.isPending} onAsk={(q) => submit(q)} onDraft={(title) => { onClose(); void navigate('/work', { state: { draftAction: title } }) }} />
          ))}
        </section>
        {canAsk
          ? <p className="muted"><Link to="/me/winston" onClick={onClose}>Open the full Ask Winston screen</Link> to see what Winston can and cannot do.</p>
          : <p className="muted">Questions are not switched on for your role. Page help and prepared steps still work.</p>}
      </div>
    </Frame>
  )
}
