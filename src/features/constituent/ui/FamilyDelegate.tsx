import { useId, useState } from 'react'
import {
  getContactNotices, getContactVerification, getDelegateArrival, getDelegateDelay, getDelegatePickups, getDelegateReceipt, getDelegateStatus, getDelegateTasks,
} from '../../../shared/api/familyDelegateEndpoints'
import type { FamilyDelayViewData, FamilyVerificationData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Check, Send, Trash2 } from '../../../shared/ui/icons'
import { clockTime, DELEGATE_GUIDES, HELP_CONTACTS, minuteOf, PICKUP_STATE, type DelegateView } from '../domain/familyDelegate'
import { appointmentText, taskStateText, taskTone } from '../domain/familySupporter'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import {
  appointmentPicture, contactTilesPicture, delaySpanPicture, GUIDE_FLOW, GUIDE_FLOW_LINE, HELP_FLOW, HELP_FLOW_LINE, pickupRowId, pickupSteps, receiptRowId,
  receiptTimelinePicture, statusRowId, statusTilesPicture, supportRailPicture, supportRingPicture, supportTaskFacts, supportTaskRowId, verificationSteps,
} from '../domain/familySharedPictures'
import { formatDay } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { useDelegateDelay, useDelegateTask, useNoticeChoice, useVerification } from '../hooks/useFamilyDelegate'
import { problemOf } from '../hooks/useFamilySupporter'
import { Choices, Notices, Read, Section } from './FamilySupporter'

const stamp = (utc: string) => formatDay(utc.slice(0, 10))

function Arrival() {
  const ask = useHelpAboutPictures()
  return (
    <Read name="delegate-arrival" read={getDelegateArrival}>
      {(d) => (
        <>
          <Picture id="family-delegate-appointment" data={appointmentPicture(d.appointmentShared ? d.appointment ?? d.pass : null)} points={[]} onAsk={ask} />
          <Section title="Appointment">
            <p>{!d.appointmentShared ? 'The resident has not shared their arrival time with you.' : d.appointment ? appointmentText(d.appointment.date, d.appointment.startMinute) : 'No arrival time has been booked yet.'}</p>
          </Section>
          {d.pass && (
            <Section title="Arrival pass">
              <dl>
                <dt>Reference</dt><dd><strong>{d.pass.reference}</strong></dd>
                <dt>Helper</dt><dd>{d.pass.name}</dd>
                {d.pass.propertyName && <><dt>Property</dt><dd>{d.pass.propertyName}</dd></>}
                <dt>When</dt><dd>{appointmentText(d.pass.date, d.pass.startMinute)}</dd>
              </dl>
              <p className="muted">{d.note}</p>
            </Section>
          )}
          <Section title={d.propertyName ? `Arriving at ${d.propertyName}` : 'Arriving'}>
            <Notices items={d.notices} empty="The property has not posted arrival details yet." />
          </Section>
        </>
      )}
    </Read>
  )
}

function Guide() {
  const ask = useHelpAboutPictures()
  return (
    <>
      <Picture id="family-delegate-guide" data={GUIDE_FLOW} points={[{ markId: 'before', text: GUIDE_FLOW_LINE }]} onAsk={ask} />
      <Read name="delegate-arrival" read={getDelegateArrival}>
        {(d) => (
          <Section title="From the property">
            <Notices items={d.notices} empty="The property has not posted arrival details yet." />
          </Section>
        )}
      </Read>
      {DELEGATE_GUIDES.map((g) => (
        <Section key={g.title} title={g.title}>
          <ul>{g.points.map((p) => <li key={p}>{p}</li>)}</ul>
        </Section>
      ))}
    </>
  )
}

function Checklist() {
  const { me } = useConstituent()
  const act = useDelegateTask(me?.relationship.id)
  const ask = useHelpAboutPictures()
  return (
    <Read name="delegate-tasks" read={getDelegateTasks}>
      {(d) => (
        <>
        {d.shared && <Picture id="family-delegate-done" data={supportRingPicture(d.tasks)} points={[]} onAsk={ask} />}
        {d.shared && <Picture id="family-delegate-due" data={supportRailPicture(d.tasks)} facts={supportTaskFacts(d.tasks)} onAsk={ask} />}
        <Section title="Your logistics tasks">
          {act.error && <Banner kind="warning" title="Not saved"><p>{problemOf(act.error)}</p></Banner>}
          {d.shared && d.tasks.length === 0 && <p>The resident has not given you any tasks.</p>}
          <ul className="living-checks">
            {d.tasks.map((t) => (
              <li key={t.id} id={supportTaskRowId(t.id)} className="living-check">
                <div className="living-check__head"><strong>{t.title}</strong> <span className={`badge badge--${taskTone(t.state)}`}>{taskStateText(t)}</span></div>
                <p>{t.instruction}</p>
                {t.state !== 'DONE' && (
                  <div className="row"><Button icon={Check} variant="secondary" disabled={act.isPending} onClick={() => act.mutate(t.id)}>Mark done</Button></div>
                )}
              </li>
            ))}
          </ul>
          <p className="muted">{d.note}</p>
        </Section>
        </>
      )}
    </Read>
  )
}

function DelayForm({ d }: { d: FamilyDelayViewData }) {
  const { me } = useConstituent()
  const save = useDelegateDelay(me?.relationship.id)
  const id = useId()
  const [reasonCode, setReason] = useState('TRAFFIC')
  const [expectedDate, setDate] = useState(d.today)
  const [time, setTime] = useState('')
  const minute = minuteOf(time)
  const ask = useHelpAboutPictures()
  return (
    <>
    <Picture id="family-delegate-delay" data={delaySpanPicture(d)} points={[]} onAsk={ask} />
    <Section title="Running late?">
      {d.current && (
        <>
          <p role="status">Reported {stamp(d.current.reportedAtUtc)}: {d.current.reasonLabel.toLowerCase()}, now expected {formatDay(d.current.expectedDate)} at {clockTime(d.current.expectedMinute)}.</p>
          <div className="row"><Button icon={Trash2} variant="secondary" disabled={save.isPending} onClick={() => save.mutate(null)}>Take back</Button></div>
        </>
      )}
      <form className="stack" onSubmit={(e) => { e.preventDefault(); if (minute !== null) save.mutate({ reasonCode, expectedDate, expectedMinute: minute }) }}>
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-r`}>Why?</label></div>
          <select id={`${id}-r`} className="field__input" value={reasonCode} onChange={(e) => setReason(e.target.value)}>
            {d.reasons.map((r) => <option key={r.code} value={r.code}>{r.label}</option>)}
          </select>
        </div>
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-d`}>Day you now expect to arrive</label></div>
          <input id={`${id}-d`} type="date" className="field__input" required min={d.today} value={expectedDate} onChange={(e) => setDate(e.target.value)} />
        </div>
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-t`}>Time</label></div>
          <input id={`${id}-t`} type="time" className="field__input" required value={time} onChange={(e) => setTime(e.target.value)} />
        </div>
        {save.error && <Banner kind="warning" title="Not saved"><p>{problemOf(save.error)}</p></Banner>}
        <div className="row"><Button icon={Send} type="submit" disabled={save.isPending}>Tell the resident</Button></div>
      </form>
      <p className="muted">{d.note}</p>
    </Section>
    </>
  )
}

function Verification({ d }: { d: FamilyVerificationData }) {
  const { me } = useConstituent()
  const act = useVerification(me?.relationship.id)
  const id = useId()
  const [phone, setPhone] = useState('')
  const [code, setCode] = useState('')
  const ask = useHelpAboutPictures()
  return (
    <>
    <Picture id="family-verification" data={verificationSteps(d)} points={[]} onAsk={ask} />
    <Section title="Your contact number">
      <p>{d.phone && d.verifiedAtUtc ? `${d.phone}, confirmed ${stamp(d.verifiedAtUtc)}.` : 'No confirmed number yet.'}</p>
      {act.error && <Banner kind="warning" title="Not saved"><p>{problemOf(act.error)}</p></Banner>}
      <form className="stack" onSubmit={(e) => { e.preventDefault(); act.mutate({ phone }) }}>
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-p`}>{d.phone ? 'New number' : 'Your number'}</label></div>
          <input id={`${id}-p`} type="tel" autoComplete="tel" className="field__input" required maxLength={20} value={phone} onChange={(e) => setPhone(e.target.value)} />
        </div>
        <div className="row"><Button icon={Send} type="submit" variant="secondary" disabled={act.isPending}>Get a code</Button></div>
      </form>
      {d.shownCode && (
        <form className="stack" onSubmit={(e) => { e.preventDefault(); act.mutate({ code }) }}>
          <p role="status">Code for {d.pendingPhone}: <strong>{d.shownCode}</strong></p>
          <div className="field">
            <div className="field__top"><label htmlFor={`${id}-c`}>Enter the code</label></div>
            <input id={`${id}-c`} inputMode="numeric" autoComplete="one-time-code" className="field__input" required maxLength={6} value={code} onChange={(e) => setCode(e.target.value)} />
          </div>
          <div className="row"><Button icon={Check} type="submit" disabled={act.isPending}>Confirm number</Button></div>
        </form>
      )}
      <p className="muted">{d.note}</p>
    </Section>
    </>
  )
}

function ContactNotices() {
  const { me } = useConstituent()
  const choose = useNoticeChoice(me?.relationship.id)
  const ask = useHelpAboutPictures()
  return (
    <Read name="contact-notices" read={getContactNotices}>
      {(d) => (
        <>
          <Picture id="family-contact-preferences" data={contactTilesPicture(d)} points={[]} onAsk={ask} />
          <Section title="Current notices"><Notices items={d.notices} empty="No current notice." /></Section>
          <Choices d={d} choose={choose} locked="EMERGENCY" />
        </>
      )}
    </Read>
  )
}

/** The move-in delegate's pages and the Contacts pages (FAM8). Everything private is filtered by the server from what the resident shares. */
export function FamilyDelegatePage({ view }: { view: DelegateView }) {
  const ask = useHelpAboutPictures()
  if (view === 'arrival') return <Arrival />
  if (view === 'guide') return <Guide />
  if (view === 'checklist') return <Checklist />
  if (view === 'notices') return <ContactNotices />
  if (view === 'verification') return <Read name="contact-verification" read={getContactVerification}>{(d) => <Verification d={d} />}</Read>
  if (view === 'delay') {
    return (
      <Read name="delegate-delay" read={getDelegateDelay}>
        {(d) => (d.shared ? <DelayForm d={d} /> : <Section title="Running late?"><p>{d.note}</p></Section>)}
      </Read>
    )
  }
  if (view === 'pickup') {
    return (
      <Read name="delegate-pickups" read={getDelegatePickups}>
        {(d) => (
          <>
          <Picture id="family-pickups" data={pickupSteps(d)} points={[]} onAsk={ask} />
          <Section title="Pickups">
            {d.shared && d.pickups.length === 0 && <p>The resident has not named anything for you to collect.</p>}
            <ul className="living-checks">
              {d.pickups.map((p) => (
                <li key={p.id} id={pickupRowId(p.id)} className="living-check">
                  <div className="living-check__head"><strong>{p.itemLabel}</strong> <span className={`badge badge--${PICKUP_STATE[p.state]?.tone ?? 'neutral'}`}>{PICKUP_STATE[p.state]?.label ?? p.state}</span></div>
                  {p.code && <p>Task code <strong>{p.code}</strong>, until {stamp(p.expiresAtUtc)}.</p>}
                  {p.releasedAtUtc && <p>Handed to you {stamp(p.releasedAtUtc)}.</p>}
                </li>
              ))}
            </ul>
            <p className="muted">{d.note}</p>
          </Section>
          </>
        )}
      </Read>
    )
  }
  if (view === 'status') {
    return (
      <Read name="delegate-status" read={getDelegateStatus}>
        {(d) => (
          <>
          <Picture id="family-status" data={statusTilesPicture(d)} points={[]} onAsk={ask} />
          <Section title="Shared with you">
            <dl>
              {d.fields.map((f) => (
                <div key={f.code} id={statusRowId(f.code)}>
                  <dt>{f.label}</dt>
                  <dd>{f.value}{f.updatedAtUtc && <span className="muted"> (updated {stamp(f.updatedAtUtc)})</span>}</dd>
                </div>
              ))}
            </dl>
            <p className="muted">{d.note}</p>
          </Section>
          </>
        )}
      </Read>
    )
  }
  if (view === 'receipt') {
    return (
      <Read name="delegate-receipt" read={getDelegateReceipt}>
        {(d) => (
          <>
          <Picture id="family-receipt" data={receiptTimelinePicture(d)} points={[]} onAsk={ask} />
          <Section title="What you have done">
            {d.entries.length === 0 ? <p>Nothing completed yet.</p> : <ul>{d.entries.map((e, n) => <li key={`${e.atUtc}-${e.text}`} id={receiptRowId(n)}>{stamp(e.atUtc)}: {e.text}</li>)}</ul>}
            <p className="muted">{d.note}</p>
          </Section>
          </>
        )}
      </Read>
    )
  }
  return (
    <>
      <Picture id="family-help-directory" data={HELP_FLOW} points={[{ markId: 'danger', text: HELP_FLOW_LINE }]} onAsk={ask} />
      {HELP_CONTACTS.map((c) => (
        <Section key={c.who} title={c.who}>
          <p>{c.when}</p>
          <p className="muted">{c.escalate}</p>
        </Section>
      ))}
    </>
  )
}
