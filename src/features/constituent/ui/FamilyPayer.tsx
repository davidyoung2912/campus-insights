import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import {
  askFamilyPayerCase, endFamilyAutopay, exportFamilyPayments, getFamilyAutopay, getFamilyBillingAnswers, getFamilyPayerAuthority, getFamilyPayerCases, getFamilyPayerReminders, getFamilyPayments,
  setFamilyAutopay, setFamilyPayerReminder,
} from '../../../shared/api/familyPayerEndpoints'
import type {
  CreateFamilyPayerCaseRequest, FamilyAutopayViewData, FamilyPayerCasesData, FamilyPaymentData, FamilyRemindersData, SetFamilyAutopayRequest,
} from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { saveBlob } from '../../../shared/ui/download'
import { CircleSlash, Download, Power, Send } from '../../../shared/ui/icons'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { authoritySpanPicture, autopaySpanPicture, casesTimelinePicture, failedTimelinePicture, payerCaseRowId, paymentDotsPicture, paymentRowId, reminderRowId, reminderTilesPicture } from '../domain/familyGuarantorPictures'
import { formatDay } from '../domain/day'
import { formatMoney } from '../domain/familyMoney'
import { autopayProblem, failedPayments, needsTransaction, paymentTone, type PayerView } from '../domain/familyPayer'
import { MESSAGE_MAX, MESSAGE_MIN } from '../domain/familySupporter'
import { useConstituent } from '../hooks/constituentContext'
import { problemOf, useFamilyWrite } from '../hooks/useFamilySupporter'
import { Read } from './FamilySupporter'

const day = (utc: string) => formatDay(utc.slice(0, 10))

function Authority() {
  const ask = useHelpAboutPictures()
  return (
    <Read name="payer-authority" read={getFamilyPayerAuthority}>
      {(d) => (
        <>
        <Picture id="family-authority" data={authoritySpanPicture(d)} points={[]} onAsk={ask} />
        <Card labelledBy="payer-authority-h">
          <h2 id="payer-authority-h">Your payment authority</h2>
          {d.record ? (
            <>
              <p><span className={`family-badge family-badge--${d.record.state === 'ACTIVE' ? 'good' : d.record.state === 'ENDED' ? 'bad' : 'neutral'}`}>{d.record.stateLabel}</span></p>
              <dl className="constituent-facts">
                {d.propertyName && <div><dt>Property</dt><dd>{d.propertyName}</dd></div>}
                <div><dt>Basis</dt><dd>{d.record.basis}</dd></div>
                <div><dt>May pay</dt><dd>{d.scope.length > 0 ? d.scope.join(', ') : 'Nothing now'}</dd></div>
                <div><dt>From</dt><dd>{formatDay(d.record.effectiveDate)}</dd></div>
                <div><dt>Ends after</dt><dd>{formatDay(d.record.expiryDate)}</dd></div>
                <div><dt>Source reference</dt><dd>{d.record.sourceReference}</dd></div>
              </dl>
            </>
          ) : <p>No authority record is held for you yet. Ask the property team if you expected one.</p>}
          <p className="muted">{d.note}</p>
        </Card>
        </>
      )}
    </Read>
  )
}

function PaymentRow({ p, currency }: { p: FamilyPaymentData; currency: string }) {
  return (
    <li id={paymentRowId(p.transactionReference)} className="family-task">
      <div>
        <strong>{p.chargeTitle}</strong>
        <p className="muted">{p.transactionReference}, {day(p.createdAtUtc)}{p.statementReference ? `, statement ${p.statementReference}` : ''}</p>
        {p.receiptReference && <p className="muted">Receipt {p.receiptReference} (demonstration reference)</p>}
        {p.nextStep && <p>{p.nextStep}</p>}
      </div>
      <div className="family-task__when">
        <strong>{formatMoney(p.amount, currency)}</strong>
        <span className={`family-badge family-badge--${paymentTone(p.status)}`}>{p.statusLabel}</span>
        <span>Changed {day(p.updatedAtUtc)}</span>
      </div>
    </li>
  )
}

function ExportButton({ relationshipId }: { relationshipId: string | undefined }) {
  const [busy, setBusy] = useState(false)
  const [problem, setProblem] = useState('')
  const run = async () => {
    setBusy(true)
    setProblem('')
    try {
      saveBlob(await exportFamilyPayments(relationshipId), 'campus-family-payments.csv')
    } catch (e) {
      setProblem(isApiError(e) ? e.message : 'The file could not be made. Try again.')
    } finally {
      setBusy(false)
    }
  }
  return (
    <>
      <div className="row"><Button icon={Download} variant="secondary" disabled={busy} onClick={() => void run()}>Export my payments</Button></div>
      {problem && <Banner kind="warning" title="Not exported"><p>{problem}</p></Banner>}
    </>
  )
}

function Payments({ failedOnly }: { failedOnly: boolean }) {
  const ask = useHelpAboutPictures()
  return (
    <Read name="payer-payments" read={getFamilyPayments}>
      {(d, relationshipId) => {
        const items = failedOnly ? failedPayments(d.payments) : d.payments
        return (
          <>
          <Picture id={failedOnly ? 'family-recovery' : 'family-payments'} data={(failedOnly ? failedTimelinePicture : paymentDotsPicture)(items, d.currency)} onAsk={ask} />
          <Card labelledBy="payer-payments-h">
            <h2 id="payer-payments-h">{failedOnly ? 'Payments that did not go through' : 'Your payments'}</h2>
            {items.length === 0 ? <p>{failedOnly ? 'Nothing has failed.' : 'You have not made a payment yet.'}</p> : (
              <ul className="family-tasks">{items.map((p) => <PaymentRow key={p.transactionReference} p={p} currency={d.currency} />)}</ul>
            )}
            {!failedOnly && d.payments.length > 0 && <ExportButton relationshipId={relationshipId} />}
            <p className="muted">{d.note}</p>
          </Card>
          </>
        )
      }}
    </Read>
  )
}

function AutopayForm({ d, relationshipId }: { d: FamilyAutopayViewData; relationshipId: string | undefined }) {
  const set = useFamilyWrite(relationshipId, 'payer-autopay', (v: SetFamilyAutopayRequest) => setFamilyAutopay(v, relationshipId))
  const end = useFamilyWrite(relationshipId, 'payer-autopay', () => endFamilyAutopay(relationshipId))
  const [limit, setLimit] = useState('')
  const [endDate, setEndDate] = useState('')
  const [problem, setProblem] = useState('')
  const id = useId()
  const ask = useHelpAboutPictures()
  const submit = () => {
    const why = autopayProblem(limit, endDate, d.maxLimit)
    setProblem(why)
    if (!why) set.mutate({ limitAmount: Number(limit), endDate }, { onSuccess: () => { setLimit(''); setEndDate('') } })
  }
  const failed = set.error ?? end.error
  return (
    <>
    <Picture id="family-autopay" data={autopaySpanPicture(d)} points={[]} onAsk={ask} />
    <Card labelledBy="payer-autopay-h">
      <h2 id="payer-autopay-h">Autopay</h2>
      {d.mandate ? (
        <>
          <p role="status">{d.mandate.lapsed ? 'Ended on its last day' : 'On'}: up to {formatMoney(d.mandate.limitAmount)} a payment, until {formatDay(d.mandate.endDate)}.</p>
          <div className="row"><Button icon={CircleSlash} variant="secondary" disabled={end.isPending} onClick={() => end.mutate(undefined)}>End autopay</Button></div>
        </>
      ) : <p role="status">Autopay is off.</p>}
      {d.canSet ? (
        <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); submit() }}>
          <div className="field">
            <div className="field__top"><label htmlFor={`${id}-l`}>Most per payment, in dollars</label></div>
            <input id={`${id}-l`} className="field__input" type="number" inputMode="decimal" min="1" max={d.maxLimit} step="0.01" value={limit} onChange={(e) => setLimit(e.target.value)}
              aria-describedby={problem ? `${id}-e` : undefined} />
          </div>
          <div className="field">
            <div className="field__top"><label htmlFor={`${id}-d`}>Last day</label></div>
            <input id={`${id}-d`} className="field__input" type="date" max={d.authorityEnds ?? undefined} value={endDate} onChange={(e) => setEndDate(e.target.value)}
              aria-describedby={problem ? `${id}-e` : undefined} />
          </div>
          {problem && <p id={`${id}-e`} className="field__error" role="alert">{problem}</p>}
          <div className="row"><Button icon={Power} type="submit" disabled={set.isPending}>{d.mandate ? 'Replace autopay' : 'Turn on autopay'}</Button></div>
        </form>
      ) : <p>You have no open payment authority, so autopay cannot be set.</p>}
      {failed && <Banner kind="warning" title="Not saved"><p>{problemOf(failed)}</p></Banner>}
      <p className="muted">{d.note}</p>
    </Card>
    </>
  )
}

function ReminderChoices({ d, relationshipId }: { d: FamilyRemindersData; relationshipId: string | undefined }) {
  const save = useFamilyWrite(relationshipId, 'payer-reminders', (v: { category: string; enabled: boolean; channel: string }) =>
    setFamilyPayerReminder(v.category, { enabled: v.enabled, channel: v.channel }, relationshipId))
  const id = useId()
  const ask = useHelpAboutPictures()
  return (
    <>
      <Picture id="family-reminders" data={reminderTilesPicture(d)} points={[]} onAsk={ask} />
      <Card labelledBy="payer-reminders-h">
        <h2 id="payer-reminders-h">Payment reminders</h2>
        <ul className="plain">
          {d.categories.map((c) => (
            <li key={c.code} id={reminderRowId(c.code)}>
              <label className="choice">
                <input type="checkbox" checked={c.enabled} disabled={save.isPending} onChange={(e) => save.mutate({ category: c.code, enabled: e.target.checked, channel: c.channel })} />
                <span><strong>{c.title}</strong></span>
              </label>
              <p className="muted">{c.explanation}</p>
              <div className="field">
                <div className="field__top"><label htmlFor={`${id}-${c.code}`}>How, for {c.title.toLowerCase()}</label></div>
                <select id={`${id}-${c.code}`} className="field__input" value={c.channel} disabled={save.isPending} onChange={(e) => save.mutate({ category: c.code, enabled: c.enabled, channel: e.target.value })}>
                  {d.channels.map((h) => <option key={h.code} value={h.code}>{h.label}</option>)}
                </select>
              </div>
            </li>
          ))}
        </ul>
        {save.error && <Banner kind="warning" title="Not saved"><p>{problemOf(save.error)}</p></Banner>}
        <p className="muted">{d.note}</p>
      </Card>
      <Card labelledBy="payer-would-h">
        <h2 id="payer-would-h">What would be sent</h2>
        {d.wouldSend.length === 0 ? <p>Nothing.</p> : (
          <ul className="plain" aria-live="polite">{d.wouldSend.map((l, n) => <li key={`${l.text}-${n}`}>{l.text} <span className="muted">({l.channel})</span></li>)}</ul>
        )}
      </Card>
    </>
  )
}

function Answers() {
  return (
    <Read name="payer-answers" read={getFamilyBillingAnswers}>
      {(d) => (
        <Card labelledBy="payer-answers-h">
          <h2 id="payer-answers-h">Billing answers</h2>
          {d.answers.map((a) => (
            <details key={a.code}>
              <summary>{a.question}</summary>
              <p>{a.answer}</p>
              <p className="muted">From: {a.basis}</p>
            </details>
          ))}
          <p className="muted">{d.note}</p>
        </Card>
      )}
    </Read>
  )
}

function Help({ d, relationshipId }: { d: FamilyPayerCasesData; relationshipId: string | undefined }) {
  const ask = useFamilyWrite(relationshipId, 'payer-cases', (v: CreateFamilyPayerCaseRequest) => askFamilyPayerCase(v, relationshipId))
  const [topicCode, setTopic] = useState(d.topics[0]?.code ?? '')
  const [transaction, setTransaction] = useState('')
  const [message, setMessage] = useState('')
  const [problem, setProblem] = useState('')
  const id = useId()
  const picture = useHelpAboutPictures()
  const submit = () => {
    const why = needsTransaction(topicCode) && !transaction ? 'Choose the payment this is about.' : message.trim().length < MESSAGE_MIN ? `Write at least ${MESSAGE_MIN} characters.` : ''
    setProblem(why)
    if (!why) ask.mutate({ topicCode, message: message.trim(), transactionReference: transaction || null }, { onSuccess: () => setMessage('') })
  }
  return (
    <>
      <Picture id="family-payment-help" data={casesTimelinePicture(d.cases, payerCaseRowId)} points={[]} onAsk={picture} />
      <Card labelledBy="payer-ask-h">
        <h2 id="payer-ask-h">Payment support</h2>
        <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); submit() }}>
          <div className="field">
            <div className="field__top"><label htmlFor={`${id}-t`}>What is it about?</label></div>
            <select id={`${id}-t`} className="field__input" value={topicCode} onChange={(e) => setTopic(e.target.value)}>
              {d.topics.map((t) => <option key={t.code} value={t.code}>{t.label}</option>)}
            </select>
          </div>
          <div className="field">
            <div className="field__top"><label htmlFor={`${id}-r`}>Which payment?</label></div>
            <select id={`${id}-r`} className="field__input" value={transaction} onChange={(e) => setTransaction(e.target.value)}>
              <option value="">None in particular</option>
              {d.transactionReferences.map((r) => <option key={r} value={r}>{r}</option>)}
            </select>
          </div>
          <div className="field">
            <div className="field__top"><label htmlFor={`${id}-m`}>Your question</label></div>
            <textarea id={`${id}-m`} className="field__input" rows={3} maxLength={MESSAGE_MAX} value={message} onChange={(e) => setMessage(e.target.value)}
              aria-describedby={problem ? `${id}-e` : undefined} />
          </div>
          {problem && <p id={`${id}-e`} className="field__error" role="alert">{problem}</p>}
          {ask.error && <Banner kind="warning" title="Not sent"><p>{problemOf(ask.error)}</p></Banner>}
          <div className="row"><Button icon={Send} type="submit" disabled={ask.isPending}>Ask</Button></div>
        </form>
        <p className="muted">{d.note}</p>
      </Card>
      <Card labelledBy="payer-cases-h">
        <h2 id="payer-cases-h">Your questions</h2>
        {d.cases.length === 0 ? <p>You have not asked anything yet.</p> : (
          <ul className="plain" aria-live="polite">
            {d.cases.map((c) => (
              <li key={c.reference} id={payerCaseRowId(c.reference)}>
                <strong>{c.topicLabel}</strong> <span className={`family-badge family-badge--${c.status === 'ANSWERED' ? 'good' : 'neutral'}`}>{c.status === 'ANSWERED' ? 'Answered' : 'Waiting'}</span>
                <p>{c.message}</p>
                {c.answer && <p><strong>Answer:</strong> {c.answer}</p>}
                <p className="muted">{c.reference}, asked {day(c.createdAtUtc)}{c.transactionReference ? `, about ${c.transactionReference}` : ''}</p>
              </li>
            ))}
          </ul>
        )}
      </Card>
    </>
  )
}

/** The authorized payer's record, history and help (FAM10). These stay open after the authority ends, except the billing answers. */
export function FamilyPayerPage({ view }: { view: PayerView }) {
  const { me } = useConstituent()
  const key = me?.relationship.id
  if (view === 'authority') return <Authority key={key} />
  if (view === 'payments' || view === 'recovery') return <Payments key={`${key}-${view}`} failedOnly={view === 'recovery'} />
  if (view === 'answers') return <Answers key={key} />
  if (view === 'autopay') return <Read key={key} name="payer-autopay" read={getFamilyAutopay}>{(d, r) => <AutopayForm d={d} relationshipId={r} />}</Read>
  if (view === 'reminders') return <Read key={key} name="payer-reminders" read={getFamilyPayerReminders}>{(d, r) => <ReminderChoices d={d} relationshipId={r} />}</Read>
  return <Read key={key} name="payer-cases" read={getFamilyPayerCases}>{(d, r) => <Help d={d} relationshipId={r} />}</Read>
}
