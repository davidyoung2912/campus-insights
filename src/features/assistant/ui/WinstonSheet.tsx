import { useId, useRef, useState } from 'react'
import { Link, matchPath, useLocation, useNavigate } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { WinstonPageData } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Compass } from '../../../shared/ui/icons'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAsk } from '../hooks/useAssistant'
import { MAX_QUESTION_CHARS, askErrorMessage, pushTurn, questionProblem, replaceTurn, type Turn } from '../logic/assistantModel'
import { starterQuestion } from '../logic/winstonPages'
import { TurnCard } from './TurnCard'

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/**
 * Winston on the page the person is on (Winston everywhere, X0). It opens with what Winston can do here (the page's starter questions), never an empty box, and never opens by itself.
 * The page key is sent with each question; the server checks it against its catalogue. A property page also sends its public property id. Answers stay in memory until the sheet closes.
 */
export default function WinstonSheet({ page, onClose }: { page: WinstonPageData; onClose: () => void }) {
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
  const scope = selection ? dashboardQuery(selection) : {}
  const routeProperty = matchPath(page.route, location.pathname)?.params.propertyId
  const propertyId = routeProperty && GUID.test(routeProperty) ? routeProperty : scope.propertyId

  const submit = (question: string) => {
    const p = questionProblem(question)
    setProblem(p)
    if (p) return
    const id = `w${++counter.current}`
    setTurns((t) => pushTurn(t, { id, question: question.trim() }))
    setText('')
    const context = { page: { pageCode: page.key }, ...(propertyId ? { propertyId } : {}), ...(!propertyId && scope.regionId ? { regionId: scope.regionId } : {}) }
    ask.mutate({ question: question.trim(), context }, {
      onSuccess: (r) => setTurns((t) => replaceTurn(t, id, { answer: r.data })),
      onError: (e) => setTurns((t) => replaceTurn(t, id, { error: isApiError(e) ? askErrorMessage(e.code, e.message) : askErrorMessage(undefined) })),
    })
  }

  return (
    <Dialog title="Winston" subtext={`Help on ${page.title}. Winston reads what you can already see and changes nothing.`} icon={Compass} onClose={onClose}>
      <div className="stack winston-sheet">
        <section aria-labelledby="winston-starters-h">
          <h3 id="winston-starters-h">Ask about this page</h3>
          <ul className="plain-list">
            {page.starters.map((s) => <li key={s}><Button variant="tertiary" disabled={ask.isPending} onClick={() => submit(starterQuestion(s))}>{s}</Button></li>)}
          </ul>
        </section>
        <form onSubmit={(e) => { e.preventDefault(); submit(text) }} noValidate>
          <div className="field">
            <div className="field__top"><label htmlFor={inputId}>Or ask your own question</label></div>
            <textarea id={inputId} className="field__input" rows={2} maxLength={MAX_QUESTION_CHARS} value={text} onChange={(e) => setText(e.target.value)}
              aria-invalid={problem ? true : undefined} aria-describedby={problem ? errorId : undefined} />
            {problem && <p id={errorId} className="field__error"><span>{problem}</span></p>}
          </div>
          <Button type="submit" disabled={ask.isPending}>{ask.isPending ? 'Asking…' : 'Ask'}</Button>
        </form>
        <section aria-live="polite" aria-label="Answers">
          {[...turns].reverse().map((t) => (
            <TurnCard key={t.id} turn={t} busy={ask.isPending} onAsk={submit} onDraft={(title) => { onClose(); void navigate('/work', { state: { draftAction: title } }) }} />
          ))}
        </section>
        <p className="muted"><Link to="/me/assistant" onClick={onClose}>Open the full Ask Winston screen</Link> to see what Winston can and cannot do.</p>
      </div>
    </Dialog>
  )
}
