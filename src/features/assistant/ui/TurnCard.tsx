import { useId } from 'react'
import { Link } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ARRIVAL_STATE, isSafeLink } from '../../../shared/winston/destinations'
import { groundingLine, safeRoute, segmentLabel, sourceKey, statusWarning, type Turn } from '../logic/assistantModel'
import { ListPlus, MessageCircleQuestion } from '../../../shared/ui/icons'
import { EvidenceTables } from './EvidenceTables'

/** One question and its answer: labelled statements, grounding line, sources, next steps and follow-up questions. Shared by the Ask Winston screen and the page sheet, where `compact` folds the sources. */
export function TurnCard({ turn, onAsk, onDraft, onGo, busy, compact = false }: { turn: Turn; onAsk: (q: string) => void; onDraft: (title: string) => void; onGo?: () => void; busy: boolean; compact?: boolean }) {
  const headingId = useId()
  const a = turn.answer
  const warning = a ? statusWarning(a.dataStatus) : null
  return (
    <Card labelledBy={headingId}>
      <h3 id={headingId} className="assistant__question">{turn.question}</h3>
      {!a && !turn.error && <p role="status">Working on it…</p>}
      {turn.error && <p role="alert">{turn.error}</p>}
      {a && (
        <>
          {a.notice && <Banner kind="info" title={a.notice} />}
          <ul className="plain-list">
            {a.segments.map((s, i) => {
              const l = segmentLabel(s.kind)
              return <li key={i}><span className={`badge badge--${l.tone}`} title={l.hint}>{l.label}</span> {s.text}</li>
            })}
          </ul>
          {a.requiresHumanReview && <p className="muted">Draft for your review: this includes an interpretation or a suggestion.</p>}
          <p className="muted">{groundingLine(a)}</p>
          {warning && <Banner kind="warning" title={warning} />}
          <EvidenceTables tables={a.evidence} compact={compact} />
          {a.sources.length > 0 && (() => {
            const list = (
              <ul className="plain-list">
                {a.sources.map((s) => {
                  const route = safeRoute(s.route ?? '')
                  return <li key={sourceKey(s)}>{route ? <Link to={route}>{s.label}</Link> : s.label}{s.metricCode ? ` (${s.metricCode})` : ''}{s.periodLabel ? `, ${s.periodLabel}` : ''}</li>
                })}
              </ul>
            )
            return compact
              ? <details className="fold"><summary><h4>Where this comes from ({a.sources.length})</h4></summary>{list}</details>
              : <><h4>Where this comes from</h4>{list}</>
          })()}
          {(a.links ?? []).filter((l) => isSafeLink(l.route)).length > 0 && (
            <>
              <h4>Go to</h4>
              <ul className="plain-list">
                {(a.links ?? []).filter((l) => isSafeLink(l.route)).map((l) => <li key={l.route}><Link to={l.route} state={ARRIVAL_STATE} onClick={onGo}>{l.label}</Link></li>)}
              </ul>
            </>
          )}
          {(a.nextSteps ?? []).length > 0 && (
            <>
              <h4>Next steps</h4>
              <ul className="plain-list">
                {(a.nextSteps ?? []).map((n) => {
                  const route = n.route ? safeRoute(n.route) : null
                  return (
                    <li key={`${n.kind}|${n.title}`}>
                      {n.kind === 'CREATE_ACTION' ? <Button icon={ListPlus} variant="secondary" onClick={() => onDraft(n.title)}>Draft an action: {n.title}</Button>
                        : route ? <Link to={route}>{n.title}</Link> : n.title}
                      <span className="muted"> {n.reason}</span>
                    </li>
                  )
                })}
              </ul>
            </>
          )}
          {(a.suggestedQuestions ?? []).length > 0 && (
            <ul className="plain-list">
              {(a.suggestedQuestions ?? []).map((q) => <li key={q}><Button icon={MessageCircleQuestion} variant="tertiary" disabled={busy} onClick={() => onAsk(q)}>{q}</Button></li>)}
            </ul>
          )}
          <p className="muted">{a.mode === 'MODEL' ? "Written by Winston from the approved tools." : "Listed by Winston's plain mode from the approved tools."}</p>
        </>
      )}
    </Card>
  )
}
