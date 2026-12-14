import { useEffect, useId, useRef, useState, useSyncExternalStore, type ReactNode } from 'react'
import { Link, matchPath, useLocation, useNavigate } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { WinstonDestinationData, WinstonPageData, WinstonProposalParams } from '../../../shared/api/types'
import { useSectionSnapshot } from '../../../shared/sections/sectionContext'
import { ARRIVAL_STATE, directDestination, isSafeLink, placeInView } from '../../../shared/winston/destinations'
import { Button } from '../../../shared/ui/Button'
import { useWide } from '../../../shared/hooks/useWide'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { Compass, MessageCircleQuestion, Send, Eye, ClipboardCheck, StickyNote, ListPlus, MessageSquare, TriangleAlert, CalendarPlus, Save, Download, FilePlus, FlaskConical, RotateCcw, Handshake, Paperclip, ListChecks, UserPlus, CalendarClock, SquarePen, CheckCheck, TrendingUp, CalendarCheck, SlidersHorizontal, type LucideIcon } from '../../../shared/ui/icons'
import type { AskRequest } from '../../../shared/winston/askContext'
import { isKind, KIND_LABEL, seedFor, type ProposalKind } from '../../../shared/winston/proposals'
import { typedDetails, typedStep } from '../../../shared/winston/typedStep'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useTrendWindow } from '../../../shared/widgets/trendWindowState'
import { describeView, viewContext } from '../../../shared/winston/viewContext'
import { starterChips } from '../../../shared/winston/starters'
import { before, describeTrail, trailContext, useTrail } from '../../../shared/winston/trail'
import { describeTableContext, tableContext, tableToTell } from '../../../shared/winston/tableContext'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAsk, useWinstonStarters } from '../hooks/useAssistant'
import { MAX_QUESTION_CHARS, askErrorMessage, pushTurn, questionProblem, replaceTurn, type Turn } from '../logic/assistantModel'
import { previousFor, propertyNamed, subjectAfter, type Subject } from '../logic/followUp'
import { starterQuestion } from '../logic/winstonPages'
import { PageTour } from './PageTour'
import { ProposalReview } from './ProposalReview'
import { TableViewStep } from './TableViewStep'
import { subscribeTables, tableEntries, tableHandle } from '../../../shared/widgets/logic/tableBridge'
import { TurnCard } from './TurnCard'

const PROPOSAL_ICONS: Record<ProposalKind, LucideIcon> = {
  OPEN_VIEW: Eye, OPEN_APPROVAL: ClipboardCheck, ANNOTATE: StickyNote, CREATE_ACTION: ListPlus, COMMENT_ACTION: MessageSquare, UPDATE_EXCEPTION: TriangleAlert,
  ADD_MEETING_ITEM: CalendarPlus, SAVE_VIEW: Save, EXPORT_TABLE: Download, CREATE_REPORT_DRAFT: FilePlus, SAVE_SCENARIO: FlaskConical, RESET_HOME: RotateCcw,
  PARTNER_ISSUE: Handshake, GATE_EVIDENCE: Paperclip, BULK_ACTIONS: ListChecks, SUBMIT_REPORT: Send, REQUEST_RECIPIENT: UserPlus, SET_SCHEDULE: CalendarClock,
  UPDATE_ACTION: SquarePen, MARK_NOTIFICATIONS_READ: CheckCheck, FORECAST_VERSION: TrendingUp, RECORD_MEETING: CalendarCheck, TABLE_VIEW: SlidersHorizontal,
}

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/**
 * Winston on the page the person is on (Winston everywhere, X0). The question box and the latest answer come first; everything else is folded to a line. It opens with the page's starter
 * questions, never an empty box, and never opens by itself.
 * The page key is sent with each question; the server checks it against its catalogue. A property page also sends its public property id. Answers stay in memory until the sheet closes.
 */
export default function WinstonSheet({ page, canAsk, jobs, destinations, request, onClose }: { page: WinstonPageData; canAsk: boolean; jobs: readonly string[]; destinations: readonly WinstonDestinationData[]; request: (AskRequest & { n: number }) | null; onClose: () => void }) {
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
  // What the screen is set to; sent with each question and shown, so the person can see which slice Winston is told about.
  const view = viewContext(selection, useTrendWindow())
  const viewText = describeView(view)
  // The pages visited just before this one (memory only, never stored); sent with each question and shown.
  const recentPages = before(useTrail(), page.key)
  const trailText = describeTrail(recentPages)
  // Where on the page the person is: the section in view, as an id the server checks against its own list (an id it does not know is ignored).
  const sections = useSectionSnapshot()
  const inView = placeInView(destinations, page.key, sections?.page, sections?.inView)
  const here = destinations.filter((d) => d.page === page.key && d.sectionId)
  // `n` makes asking for the same step again start it afresh.
  const [reviewing, setReviewing] = useState<{ kind: ProposalKind; n: number; typed: WinstonProposalParams } | null>(null)
  const review = (kind: ProposalKind, typed: WinstonProposalParams = {}) => setReviewing((last) => ({ kind, typed, n: (last?.n ?? 0) + 1 }))
  // Only kinds the server offers here and this page can seed (for example a comment needs an action in the address).
  // Setting up a table is offered only while a table Winston may arrange is on the page.
  const tables = useSyncExternalStore(subscribeTables, tableEntries)
  // How the one keyed table in view is arranged (sort, filters, rows shown); sent with each question and shown. The handoff's own table wins when a chart or table asked.
  const tableState = (chartWidgetKey?: string) => { const entry = tableToTell(tables, chartWidgetKey); return entry ? tableContext(tableHandle(entry.id)) : undefined }
  const tableText = describeTableContext(tableState())
  const offered = page.proposals.filter(isKind).flatMap((kind) => { const seed = kind === 'TABLE_VIEW' && tables.length === 0 ? null : seedFor(kind, page, location.pathname); return seed ? [{ kind, seed }] : [] })
  const current = offered.find((o) => o.kind === reviewing?.kind)
  // Docked beside the page on wide screens, a dialog below that.
  const Frame = useWide() ? DockPanel : Dialog
  const scope = selection ? dashboardQuery(selection) : {}
  const routeProperty = matchPath(page.route, location.pathname)?.params.propertyId
  const propertyId = routeProperty && GUID.test(routeProperty) ? routeProperty : scope.propertyId
  // Starters built from the person's own situation; a one-property page asks only about its property.
  const built = useWinstonStarters(page.key, routeProperty && GUID.test(routeProperty) ? routeProperty : undefined, canAsk)
  const chips = starterChips(page.starters, built.data?.data.starters)

  const submit = (question: string, about?: string, chart?: AskRequest['chart']) => {
    const p = questionProblem(question)
    setProblem(p)
    if (p) return
    // "Take me to receivables" goes straight there; nothing is asked or sent.
    const place = directDestination(question, destinations)[0]
    if (place && isSafeLink(place.route)) {
      setText('')
      onClose()
      void navigate(place.route, { state: ARRIVAL_STATE })
      return
    }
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
    const findingId = page.key === 'finding' ? matchPath('/findings/:findingId', location.pathname)?.params.findingId : undefined
    const context = { page: { pageCode: page.key, ...(inView?.sectionId ? { sectionId: inView.sectionId } : {}), ...(findingId ? { findingId } : {}) }, ...(property ? { propertyId: property } : {}), ...(!property && scope.regionId ? { regionId: scope.regionId } : {}), ...(chart ? { chart } : {}), ...(previous ? { previous } : {}), ...(view ? { view } : {}), ...(trailContext(recentPages) ? { trail: trailContext(recentPages) } : {}), ...(tableState(chart?.widgetKey) ? { table: tableState(chart?.widgetKey) } : {}) }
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
    submit(request.question, request.propertyId, request.chart)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [request, canAsk])

  const latest = turns[turns.length - 1]
  const earlier = turns.slice(0, -1).reverse()
  // A new answer or a step to review appears at the top, so bring the top into view wherever the person had scrolled to.
  const top = useRef<HTMLDivElement>(null)
  const reviewBox = useRef<HTMLDivElement>(null)
  useEffect(() => { top.current?.closest('.dialog__body')?.scrollTo({ top: 0 }) }, [turns.length, reviewing?.n])
  // The button that asked for a review is folded away below, so focus follows to the review itself.
  useEffect(() => { if (reviewing) reviewBox.current?.focus({ preventScroll: true }) }, [reviewing])
  const turnCard = (t: Turn) => <TurnCard key={t.id} turn={t} compact busy={ask.isPending} onAsk={(q) => submit(q)} onGo={onClose} onDraft={(title) => { onClose(); void navigate('/work', { state: { draftAction: title } }) }} />
  const starters = (
    <ul className="winston-chips">
      {chips.map((s) => <li key={s.text}><Button icon={MessageCircleQuestion} variant="secondary" className="btn--small" title={s.reason} disabled={ask.isPending} onClick={() => submit(starterQuestion(s.text), s.propertyId)}>{s.text}</Button></li>)}
    </ul>
  )

  return (
    <Frame title="Winston" subtext={`Help on ${page.title}`} icon={Compass} compact onClose={onClose}>
      <div ref={top} className="stack winston-sheet">
        {canAsk && <form className="winston-ask" onSubmit={(e) => { e.preventDefault(); submit(text) }} noValidate>
          <label htmlFor={inputId}>Ask a question</label>
          <div className="winston-ask__row">
            <input id={inputId} className="field__input" autoComplete="off" maxLength={MAX_QUESTION_CHARS} value={text} onChange={(e) => setText(e.target.value)}
              aria-invalid={problem ? true : undefined} aria-describedby={problem ? errorId : undefined} />
            <Button icon={Send} type="submit" className="btn--small" disabled={ask.isPending}>{ask.isPending ? 'Asking…' : 'Ask'}</Button>
          </div>
          {problem && <p id={errorId} className="field__error"><span>{problem}</span></p>}
          {viewText && <p className="muted">Winston is told the screen is set to: {viewText}.</p>}
          {trailText && <p className="muted">Recent pages Winston is told about: {trailText}.</p>}
          {tableText && <p className="muted">Winston is told how your table is arranged: {tableText}.</p>}
        </form>}
        {current && (
          <div ref={reviewBox} tabIndex={-1}>
            {current.kind === 'TABLE_VIEW'
              ? <TableViewStep key={`${current.kind}-${reviewing?.n}`} typed={reviewing?.typed.text ?? ''} pageCode={page.key} onDone={() => setReviewing(null)} />
              : <ProposalReview key={`${current.kind}-${reviewing?.n}`} kind={current.kind} seed={{ ...current.seed, ...reviewing?.typed }} pageCode={page.key} onDone={() => setReviewing(null)} onLeave={onClose} />}
          </div>
        )}
        <section aria-live="polite" aria-label="Answer">{latest && turnCard(latest)}</section>
        <div className="winston-folds">
          {canAsk && (latest
            ? <Fold title="Ask about this page">{starters}</Fold>
            : <section aria-label="Suggested questions">{starters}</section>)}
          {earlier.length > 0 && <Fold title={`Earlier answers (${earlier.length})`}><div className="stack">{earlier.map(turnCard)}</div></Fold>}
          {offered.length > 0 && (
            <Fold title="What I can prepare here">
              <p className="muted">You review each step; nothing happens until you confirm.</p>
              <ul className="winston-chips">
                {offered.map((o) => <li key={o.kind}><Button icon={PROPOSAL_ICONS[o.kind]} variant="secondary" className="btn--small" onClick={() => review(o.kind)}>{KIND_LABEL[o.kind]}</Button></li>)}
              </ul>
            </Fold>
          )}
          {here.length > 0 && (
            <Fold title={`Sections on ${page.title}`}>
              <ul className="plain-list">
                {here.filter((d) => isSafeLink(d.route)).map((d) => <li key={d.code}><Link to={d.route} state={ARRIVAL_STATE} onClick={onClose}>{d.title}</Link>{inView?.code === d.code && <span className="muted"> (in view)</span>}</li>)}
              </ul>
            </Fold>
          )}
          {page.guide.length > 0 && <Fold title={`How ${page.title} works`}><PageTour title={page.title} steps={page.guide} /></Fold>}
          {page.key === 'home' && jobs.length > 0 && <Fold title="For your role"><ul>{jobs.map((j) => <li key={j}>{j}</li>)}</ul></Fold>}
        </div>
        <p className="muted winston-foot">
          Winston reads what you can already see and changes nothing without your confirmation.{' '}
          {canAsk
            ? <Link to="/me/winston" onClick={onClose}>Open the full Ask Winston screen</Link>
            : 'Questions are not switched on for your role. Page help and prepared steps still work.'}
        </p>
      </div>
    </Frame>
  )
}

/** One closed line until it is wanted, so the answer stays in view. */
function Fold({ title, children }: { title: string; children: ReactNode }) {
  return (
    <details className="fold">
      <summary><h3>{title}</h3></summary>
      <div className="fold__body">{children}</div>
    </details>
  )
}
