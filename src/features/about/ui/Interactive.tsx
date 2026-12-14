import { useState } from 'react'
import { titleCase } from '../../../shared/ui/titleCase'
import { Link } from 'react-router'
import { deviceStore } from '../../../shared/data/deviceStorage'
import { Button } from '../../../shared/ui/Button'
import { ArrowRight, Building2, CircleUser, Landmark, RotateCcw, ShieldCheck, TrendingUp, type LucideIcon } from '../../../shared/ui/icons'
import { SITE_PAGES } from '../domain/content'
import {
  AT_RISK_LIMIT, bedsToTarget, boardOrder, countOf, INTERESTS, moveOn, PACE_START, readInterest, riskOf, saveInterest, STAGES, START_TURNS,
} from '../domain/interactive'
import { TryAs } from './TryAs'

const INTEREST_ICONS: Record<string, LucideIcon> = { leadership: CircleUser, leasing: TrendingUp, operations: Building2, finance: Landmark, risk: ShieldCheck }

/** Asks what the visitor came for and puts that first. The choice is remembered on this device; Reset Demonstration clears it. */
export function InterestPicker() {
  const [chosen, setChosen] = useState(() => readInterest(deviceStore()))
  const choose = (id: string | null) => {
    saveInterest(deviceStore(), id)
    setChosen(INTERESTS.find((i) => i.id === id) ?? null)
  }
  return (
    <div className="mk-you">
      <div className="mk-demo__choices" role="group" aria-label="What brings you here?">
        {INTERESTS.map((i) => {
          const Icon = INTEREST_ICONS[i.id]!
          return <button key={i.id} type="button" className="chip" aria-pressed={chosen?.id === i.id} onClick={() => choose(chosen?.id === i.id ? null : i.id)}><Icon aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(i.label)}</button>
        })}
      </div>
      <div aria-live="polite">
        {chosen && (
          <div className="mk-you__result">
            <section aria-labelledby="you-read">
              <h3 id="you-read">Read these first</h3>
              <ol>{chosen.pages.map((path) => { const p = SITE_PAGES.find((x) => x.path === path)!; return <li key={path}><Link to={`/about/${path}`}>{p.title}</Link></li> })}</ol>
            </section>
            <section aria-labelledby="you-tools">
              <h3 id="you-tools">Tools you would reach for</h3>
              <ul>{chosen.tools.map((t) => <li key={t}>{t}</li>)}</ul>
            </section>
            <section aria-labelledby="you-ask">
              <h3 id="you-ask">What you might ask Winston</h3>
              <ul>{chosen.questions.map((q) => <li key={q}>{q}</li>)}</ul>
            </section>
            <section aria-labelledby="you-try">
              <h3 id="you-try">See it for real</h3>
              <p><Link to="/about/demo">Your demo tour opens on {chosen.track ?? 'the first six stops'}.</Link></p>
              <TryAs username={chosen.username} />
            </section>
          </div>
        )}
      </div>
    </div>
  )
}

export function TurnBoardPreview() {
  const [turns, setTurns] = useState(() => [...START_TURNS])
  const risky = countOf(turns, 'At risk', 'Late')
  return (
    <div className="mk-demo mk-demo--wide">
      <p className="mk-tag">Try the turn board, with sample units</p>
      <p className="mk-demo__result" role="status">
        {countOf(turns, 'Ready')} of {turns.length} ready, {risky} at risk. {risky > AT_RISK_LIMIT ? `Warning raised: more than ${AT_RISK_LIMIT} turns at risk of missing move-in.` : 'The warning has cleared.'}
      </p>
      <ul className="mk-turns">
        {boardOrder(turns).map((t) => {
          const risk = riskOf(t)
          return (
            <li key={t.unit} className={risk === 'At risk' || risk === 'Late' ? 'is-raised' : undefined}>
              <strong>Unit {t.unit}</strong>
              <span>{STAGES[t.stage]}</span>
              <span className="muted">Move-in in {t.daysLeft} {t.daysLeft === 1 ? 'day' : 'days'}</span>
              <span>{risk}</span>
              <Button icon={ArrowRight} variant="secondary" disabled={risk === 'Ready'} aria-label={`Move unit ${t.unit} on a stage`} onClick={() => setTurns(moveOn(turns, t.unit))}>Move on</Button>
            </li>
          )
        })}
      </ul>
      <div className="row"><Button icon={RotateCcw} variant="secondary" onClick={() => setTurns([...START_TURNS])}>Start again</Button></div>
      <p className="muted">A unit is at risk when the stages left need more days than remain, at two days a stage.</p>
    </div>
  )
}

function Slide({ id, label, value, min, max, onChange }: { id: string; label: string; value: number; min: number; max: number; onChange: (n: number) => void }) {
  return (
    <div>
      <label htmlFor={id}><strong>{label}: {value}</strong></label>
      <input id={id} type="range" className="tool-range" min={min} max={max} value={value} onChange={(e) => onChange(Number(e.target.value))} />
    </div>
  )
}

export function BedsToTargetPreview() {
  const [target, setTarget] = useState(PACE_START.target)
  const [leased, setLeased] = useState(PACE_START.leased)
  const [weeks, setWeeks] = useState(PACE_START.weeks)
  const { remaining, perWeek } = bedsToTarget(target, leased, weeks)
  return (
    <div className="mk-demo">
      <p className="mk-tag">Beds to target, with sample figures</p>
      <Slide id="pace-target" label="Target beds" value={target} min={400} max={700} onChange={setTarget} />
      <Slide id="pace-leased" label="Leased so far" value={leased} min={0} max={700} onChange={setLeased} />
      <Slide id="pace-weeks" label="Weeks left" value={weeks} min={0} max={52} onChange={setWeeks} />
      <div role="status">
        <p className="mk-calc__value">{perWeek === null ? 'No weeks left' : `${perWeek.toFixed(1)} beds a week`}</p>
        <ul className="mk-checks">
          <li>{target} target beds less {leased} leased leaves {remaining}.</li>
          {perWeek !== null && <li>{remaining} beds over {weeks} weeks is {perWeek.toFixed(1)} a week.</li>}
          {perWeek !== null && <li>The recent rate here is {PACE_START.recent} a week, so {perWeek > PACE_START.recent ? 'it needs to speed up' : 'it is enough'}.</li>}
        </ul>
      </div>
      <p className="muted">In the app the tool starts from the property and term on your screen.</p>
    </div>
  )
}
