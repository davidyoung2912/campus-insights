import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { LivingRenewalData, LivingRenewalGroupData, RenewalDecisionRequest } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Receipt, Send } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { offerRailPicture, optionBarsPicture, optionRowId, personRowId, pointAt, syncRingPicture } from '../domain/residentLaterPictures'
import { money } from '../domain/daily'
import { closingLine, decisionLine, earlyLine, groupLine, RENEWAL_STATUS_LABELS, RENEWAL_STATUS_TONES, rentChange } from '../domain/renewal'
import { useLiving } from '../hooks/livingContext'
import { useDecideRenewal, useRenewalGroup, useRenewalOffer } from '../hooks/useRenewal'
import { LivePage, type LiveProps } from './LivePage'

const SUBTEXT: Readonly<Record<string, string>> = {
  'your-offer': 'Your renewal offer and your answer',
  sync: 'Who in your household has answered',
  options: 'Stay, transfer, upgrade or move out',
}

/** The answer form. Nothing is pre-ticked: the answer is sent only after the resident ticks that they understand it signs nothing. */
function AnswerForm({ d, busy, onSend }: { d: LivingRenewalData; busy: boolean; onSend: (x: RenewalDecisionRequest) => void }) {
  const id = useId()
  const [answer, setAnswer] = useState(d.decision?.answer ?? '')
  const [reason, setReason] = useState(d.decision?.reason ?? '')
  const [confirmed, setConfirmed] = useState(false)
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); if (answer && confirmed) onSend({ answer, reason: answer === 'LEAVE' && reason ? reason : null, confirmed, wordingVersion: d.wordingVersion }) }}>
      <fieldset className="field">
        <legend>Your answer</legend>
        {d.options.map((o) => (
          <label key={o.code} className="check"><input type="radio" name={`${id}-a`} value={o.code} checked={answer === o.code} onChange={() => setAnswer(o.code)} /> {o.label}{o.monthlyRent != null && `, ${money(o.monthlyRent)} a month`}</label>
        ))}
      </fieldset>
      {answer === 'LEAVE' && (
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-r`}>Why are you leaving? (optional)</label></div>
          <select id={`${id}-r`} className="field__input" value={reason} onChange={(e) => setReason(e.target.value)}>
            <option value="">Rather not say</option>
            {d.exitReasons.map((r) => <option key={r.code} value={r.code}>{r.label}</option>)}
          </select>
        </div>
      )}
      <label className="check"><input type="checkbox" checked={confirmed} onChange={(e) => setConfirmed(e.target.checked)} /> {d.wording}</label>
      <div className="row"><Button icon={Send} type="submit" disabled={busy || !answer || !confirmed}>{d.decision ? 'Change my answer' : 'Send my answer'}</Button></div>
    </form>
  )
}

function Offer({ d, today, busy, onSend }: { d: LivingRenewalData; today: string; busy: boolean; onSend: (x: RenewalDecisionRequest) => void }) {
  const o = d.offer
  const ask = useHelpAboutPictures()
  if (!o) return <Banner kind="info" title="No offer yet"><p>Your renewal offer will appear here when it is ready.</p></Banner>
  const rail = offerRailPicture(d, today)
  return (
    <>
      <Picture id="living-offer-dates" data={rail} points={pointAt(rail, 'next', (m) => `Next: ${m.label}.`)} onAsk={ask} />
      <Card labelledBy="lv-of-h">
        <div className="living-check__head"><h2 id="lv-of-h">Your offer</h2><span className={`badge badge--${RENEWAL_STATUS_TONES[d.status] ?? 'neutral'}`}>{RENEWAL_STATUS_LABELS[d.status] ?? d.status}</span></div>
        <p>{closingLine(d.status, o.closesOn, o.daysLeft)}</p>
        {d.status !== 'CLOSED' && <p>{earlyLine(o, today)}</p>}
        <dl className="living-facts">
          <div><dt>You pay now</dt><dd>{money(o.currentRent)} a month</dd></div>
          <div><dt>Stay, answered early</dt><dd>{money(o.earlyRent)} a month</dd></div>
          <div><dt>Stay, answered later</dt><dd>{money(o.standardRent)} a month</dd></div>
          <div><dt>New term</dt><dd>{o.termMonths} months from {o.newTermStarts}</dd></div>
        </dl>
        {d.decision && <p><strong>{decisionLine(d.decision)}</strong></p>}
      </Card>
      {d.canDecide && (
        <Card labelledBy="lv-an-h">
          <h2 id="lv-an-h">{d.decision ? 'Change your answer' : 'Answer this offer'}</h2>
          <p className="muted">{d.note}</p>
          <AnswerForm key={d.decision?.answer ?? 'none'} d={d} busy={busy} onSend={onSend} />
        </Card>
      )}
    </>
  )
}

function Options({ d }: { d: LivingRenewalData }) {
  const o = d.offer
  const ask = useHelpAboutPictures()
  if (!o) return <Banner kind="info" title="No offer yet"><p>Your choices will appear here with your renewal offer.</p></Banner>
  return (
    <>
      <Picture id="living-options" data={optionBarsPicture(d)} points={[]} onAsk={ask} />
      <Card labelledBy="lv-op-h">
        <h2 id="lv-op-h">Your choices</h2>
        <ul className="living-checks">
          {d.options.map((x) => (
            <li key={x.code} id={optionRowId(x.code)} className="living-check">
              <div className="living-check__head"><strong>{x.label}</strong>{d.decision?.answer === x.code && <span className="badge badge--good">Your answer</span>}</div>
              <p>{x.description}</p>
              <p className="muted">{rentChange(x.monthlyRent, o.currentRent)}</p>
            </li>
          ))}
        </ul>
        {d.canDecide && <div className="row"><LinkButton icon={Receipt} to="/living/renewal/offer">Answer on Your offer</LinkButton></div>}
      </Card>
    </>
  )
}

function Group({ g }: { g: LivingRenewalGroupData }) {
  const ask = useHelpAboutPictures()
  if (!g.hasHousehold) return <Banner kind="info" title="No household yet"><p>No roommates are recorded for you yet.</p></Banner>
  return (
    <>
      <Banner kind="info" title="Answers stay private"><p>{g.note}</p></Banner>
      <Picture id="living-sync" data={syncRingPicture(g)} points={[]} onAsk={ask} />
      <Card labelledBy="lv-gr-h">
        <h2 id="lv-gr-h">Your household</h2>
        <p>{groupLine(g.answered, g.total)}</p>
        <ul className="living-checks">
          {g.people.map((p) => (
            <li key={p.name} id={personRowId(p.name)} className="living-check">
              <div className="living-check__head"><strong>{p.name}</strong><span className={`badge badge--${p.answered ? 'good' : 'neutral'}`}>{p.answered ? 'Answered' : 'Not yet'}</span></div>
            </li>
          ))}
        </ul>
      </Card>
    </>
  )
}

/** Your offer, the roommate group and the choices compared (CL11). The server decides every rent, date and status. */
export default function LivingRenewal({ tab, page }: LiveProps) {
  const subtext = SUBTEXT[page.key] ?? ''
  const { me } = useLiving()
  const offer = useRenewalOffer(), group = useRenewalGroup(), decide = useDecideRenewal()
  const q = page.key === 'sync' ? group : offer
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="This page could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const problem = decide.error ? (isApiError(decide.error) ? decide.error.message : 'That did not go through. Nothing was changed.') : ''
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'your-offer' && <Offer d={offer.data!} today={me?.today ?? ''} busy={decide.isPending} onSend={(x) => decide.mutate(x)} />}
      {page.key === 'options' && <Options d={offer.data!} />}
      {page.key === 'sync' && <Group g={group.data!} />}
    </LivePage>
  )
}
