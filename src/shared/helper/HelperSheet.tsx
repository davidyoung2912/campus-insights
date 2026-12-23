import { useId, useRef, useState } from 'react'
import { Link } from 'react-router'
import { useWide } from '../hooks/useWide'
import { Button } from '../ui/Button'
import { helperName } from '../product/product'
import { useProduct } from '../product/useProduct'
import { Companion } from '../ui/Companion'
import { Dialog } from '../ui/Dialog'
import { DockPanel } from '../ui/DockPanel'
import { Compass, MessageCircleQuestion, Send } from '../ui/icons'
import { answerFor, MAX_QUESTION_CHARS, questionProblem, type HelpTopic } from './helpModel'

/** What a frame tells the helper: the page in view, the help topics of the app, and a few starter questions that each open one topic. */
export interface AppHelp {
  pageTitle: string
  pageText: string
  topics: readonly HelpTopic[]
  starters: readonly { label: string; topicId: string }[]
}

type Shown = { question: string; matches: readonly HelpTopic[] }

/**
 * The helper of the apps other than Campus Insights (the Insights assistant is features/assistant), named for the product: a question box answered from the app's own fixed help text, starter questions, and the page's
 * help. Docked beside the page on wide screens, a dialog below that. It calls no server, reads no account data and changes nothing.
 */
export function HelperSheet({ appName, help, topicId, onClose }: { appName: string; help: AppHelp; topicId?: string; onClose: () => void }) {
  const Frame = useWide() ? DockPanel : Dialog
  const name = helperName(useProduct().id)
  const inputId = useId()
  const errorId = useId()
  const [text, setText] = useState('')
  const [problem, setProblem] = useState<string | null>(null)
  // Opened from a picture, the sheet starts on that picture's topic.
  const [shown, setShown] = useState<Shown | null>(() => {
    const topic = help.topics.find((t) => t.id === topicId)
    return topic ? { question: topic.title, matches: [topic] } : null
  })
  const answer = useRef<HTMLElement>(null)

  const ask = (question: string) => {
    const p = questionProblem(question)
    setProblem(p)
    if (p) return
    setShown({ question: question.trim(), matches: answerFor(question, help.topics).matches })
    setText('')
    answer.current?.focus({ preventScroll: true })
  }
  const open = (starter: AppHelp['starters'][number]) => {
    const t = help.topics.find((x) => x.id === starter.topicId)
    setProblem(null)
    setShown({ question: starter.label, matches: t ? [t] : [] })
  }

  return (
    <Frame title={name} subtext={`Help on ${help.pageTitle}`} icon={name === 'Winston' ? Compass : MessageCircleQuestion} compact onClose={onClose}>
      <div className="stack winston-sheet">
        <div className="constituent-hello">
          <Companion pose="wave" size={64} />
          <p>Hi, I am {name}. Ask me how something in {appName} works.</p>
        </div>
        <form className="winston-ask" onSubmit={(e) => { e.preventDefault(); ask(text) }} noValidate>
          <label htmlFor={inputId}>Ask a question</label>
          <div className="winston-ask__row">
            <input id={inputId} className="field__input" autoComplete="off" maxLength={MAX_QUESTION_CHARS} value={text} onChange={(e) => setText(e.target.value)}
              aria-invalid={problem ? true : undefined} aria-describedby={problem ? errorId : undefined} />
            <Button icon={Send} type="submit" className="btn--small">Ask</Button>
          </div>
          {problem && <p id={errorId} className="field__error"><span>{problem}</span></p>}
        </form>
        <section ref={answer} tabIndex={-1} aria-live="polite" aria-label="Answer">
          {shown && (
            <div className="stack">
              <p><strong>{shown.question}</strong></p>
              {shown.matches.length > 0 ? (
                <>
                  <p className="muted">From the help for {appName}:</p>
                  {shown.matches.map((t) => (
                    <div key={t.id}>
                      <h3>{t.title}</h3>
                      <p>{t.text}</p>
                      {t.route && <p><Link to={t.route} onClick={onClose}>Open it</Link></p>}
                    </div>
                  ))}
                </>
              ) : (
                <p>I could not find that in the help for {appName}. Try other words, or pick one of the questions below. For anything about your own situation, ask a person at the property.</p>
              )}
            </div>
          )}
        </section>
        <section aria-label="Suggested questions">
          <ul className="winston-chips">
            {help.starters.map((s) => <li key={s.topicId}><Button icon={MessageCircleQuestion} variant="secondary" className="btn--small" onClick={() => open(s)}>{s.label}</Button></li>)}
          </ul>
        </section>
        <div className="winston-folds">
          <details className="fold">
            <summary><h3>About {help.pageTitle}</h3></summary>
            <div className="fold__body"><p>{help.pageText}</p></div>
          </details>
        </div>
        <p className="muted winston-foot">{name} answers from the help written for {appName} and does not look at your account or change anything.</p>
      </div>
    </Frame>
  )
}
