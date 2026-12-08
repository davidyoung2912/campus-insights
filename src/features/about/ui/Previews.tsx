import { useState } from 'react'
import { Button } from '../../../shared/ui/Button'
import { Ban, Check, MessageCircleQuestion, RotateCcw, SquarePen } from '../../../shared/ui/icons'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { Scorecard } from '../../../shared/widgets/ui/Scorecard'
import { APPROVERS, decide, EXCHANGES, flagged, FORECAST_SCORE, OCCUPANCY_RULE, OCCUPANCY_SAMPLE, SCORECARD_SAMPLE, type ApproverId, type Outcome } from '../domain/preview'
import { SampleWorkspace } from './SampleWorkspace'

export function ScorecardPreview() {
  return <SampleWorkspace><Scorecard cards={SCORECARD_SAMPLE} title="A sample scorecard" /></SampleWorkspace>
}

export function ForecastPreview() {
  return <SampleWorkspace><ChartWidget chart={{ widgetType: 'LINE', title: 'Occupancy: forecast against what happened', description: 'Sample figures.', series: FORECAST_SCORE }} /></SampleWorkspace>
}

/** A scripted exchange: pick a question, read the labelled answer, and where there is a step, review it before confirming. Nothing is sent anywhere. */
export function WinstonPreview() {
  const [asked, setAsked] = useState<number | null>(null)
  const [stage, setStage] = useState<'answer' | 'review' | 'done'>('answer')
  const exchange = asked === null ? null : EXCHANGES[asked]
  const ask = (i: number) => { setAsked(i); setStage('answer') }
  return (
    <div className="mk-demo">
      <p className="mk-tag">A scripted preview with sample figures</p>
      <div className="mk-demo__choices" role="group" aria-label="Ask a sample question">
        {EXCHANGES.map((e, i) => <button key={e.question} type="button" className="chip" aria-pressed={asked === i} onClick={() => ask(i)}><MessageCircleQuestion aria-hidden="true" focusable="false" className="btn__icon" />{e.question}</button>)}
      </div>
      <div aria-live="polite">
        {exchange ? (
          <>
            <ul className="mk-demo__answers">{exchange.answers.map((a) => <li key={a.text}><strong>{a.label}</strong> {a.text}</li>)}</ul>
            <p className="muted">From: {exchange.evidence}</p>
            {exchange.prepare && stage === 'answer' && <Button icon={SquarePen} variant="secondary" onClick={() => setStage('review')}>{exchange.prepare.button}</Button>}
            {exchange.prepare && stage === 'review' && (
              <div className="mk-demo__review">
                <p><strong>What will happen:</strong> {exchange.prepare.will}</p>
                <p><strong>What will not:</strong> {exchange.prepare.wont}</p>
                <div className="row">
                  <Button icon={Check} onClick={() => setStage('done')}>Confirm</Button>
                  <Button icon={Ban} variant="secondary" onClick={() => setStage('answer')}>Cancel</Button>
                </div>
              </div>
            )}
            {exchange.prepare && stage === 'done' && <p className="mk-demo__result">{exchange.prepare.done}</p>}
          </>
        ) : <p className="muted">Choose a question.</p>}
      </div>
    </div>
  )
}

/** Drag the occupancy rule's threshold and see which sample properties it would raise. */
export function ThresholdPreview() {
  const [threshold, setThreshold] = useState(OCCUPANCY_RULE.start)
  const raised = new Set(flagged(threshold).map((p) => p.name))
  return (
    <div className="mk-demo">
      <p className="mk-tag">Try a rule, with sample figures</p>
      <label htmlFor="rule-threshold"><strong>Warn me when physical occupancy is below {threshold}%</strong></label>
      <input id="rule-threshold" type="range" className="tool-range" min={OCCUPANCY_RULE.min} max={OCCUPANCY_RULE.max} step={1} value={threshold} aria-valuetext={`${threshold} percent`} onChange={(e) => setThreshold(Number(e.target.value))} />
      <p className="mk-demo__result" role="status">{raised.size === 0 ? 'No exception would be raised.' : `${raised.size} of ${OCCUPANCY_SAMPLE.length} properties would raise an exception.`}</p>
      <ul className="mk-rule">
        {OCCUPANCY_SAMPLE.map((p) => (
          <li key={p.name} className={raised.has(p.name) ? 'is-raised' : undefined}>
            <span>{p.name}</span>
            <span className="mk-rule__track" aria-hidden="true"><span style={{ width: `${p.percent}%` }} /><i style={{ left: `${threshold}%` }} /></span>
            <strong>{p.percent.toFixed(1)}%</strong>
            <span className="mk-rule__word">{raised.has(p.name) ? '! Raised' : 'Fine'}</span>
          </li>
        ))}
      </ul>
      <p className="muted">In the app a data administrator changes the threshold, and the next hourly run uses it.</p>
    </div>
  )
}

/** The two-person rule, with the visitor playing either person. */
export function ApprovalPreview() {
  const [who, setWho] = useState<ApproverId>('asker')
  const [outcome, setOutcome] = useState<Outcome | null>(null)
  const settled = outcome !== null && outcome.decided !== null
  return (
    <div className="mk-demo">
      <p className="mk-tag">A preview of the rule, with sample figures</p>
      <p><strong>Rate change at Foundry Lofts:</strong> four bedroom, $910 to $875. Asked for by the leasing manager.</p>
      <fieldset className="mk-demo__who">
        <legend>You are the</legend>
        {APPROVERS.map((a) => (
          <label key={a.id}><input type="radio" name="approver" checked={who === a.id} disabled={settled} onChange={() => { setWho(a.id); setOutcome(null) }} /> {a.name}</label>
        ))}
      </fieldset>
      <div className="row">
        <Button icon={Check} disabled={settled} onClick={() => setOutcome(decide(who, 'APPROVED'))}>Approve</Button>
        <Button icon={Ban} variant="secondary" disabled={settled} onClick={() => setOutcome(decide(who, 'REJECTED'))}>Reject</Button>
        {settled && <Button icon={RotateCcw} variant="secondary" onClick={() => { setOutcome(null); setWho('asker') }}>Start again</Button>}
      </div>
      <p className="mk-demo__result" role="status">{outcome?.message}</p>
    </div>
  )
}
