import { useId, useState } from 'react'
import { askFamilyGuarantyCase, getFamilyGuaranty, getFamilyGuarantyCases, getFamilyGuarantyHistory } from '../../../shared/api/familyGuarantyEndpoints'
import type { CreateFamilyCaseRequest, FamilyCasesData, FamilyGuarantyData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Send } from '../../../shared/ui/icons'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { casesTimelinePicture, changeRowId, changeSpanPicture, guarantyCaseRowId, historyRowId, historyTimelinePicture, obligationSpanPicture } from '../domain/familyGuarantorPictures'
import { formatDay } from '../domain/day'
import { limitText, matchLabel, matchTone, periodText, stateTone, type GuarantyView } from '../domain/familyGuaranty'
import { MESSAGE_MAX, MESSAGE_MIN } from '../domain/familySupporter'
import { useConstituent } from '../hooks/constituentContext'
import { problemOf, useFamilyWrite } from '../hooks/useFamilySupporter'
import { Read } from './FamilySupporter'

function Record({ d }: { d: FamilyGuarantyData }) {
  const r = d.record
  const ask = useHelpAboutPictures()
  return (
    <>
      <Picture id="family-obligation" data={obligationSpanPicture(d)} points={[]} onAsk={ask} />
      <Card labelledBy="guaranty-match-h">
        <div className="family-doc__head">
          <h2 id="guaranty-match-h">Your obligation</h2>
          <span className={`family-badge family-badge--${matchTone(d.match)}`}>{matchLabel(d.match)}</span>
        </div>
        <p>{d.matchText}</p>
        {r && (
          <>
            <p><span className={`family-badge family-badge--${stateTone(r.state)}`}>{r.stateLabel}</span></p>
            <p>{r.summary}</p>
            <dl className="constituent-facts">
              {d.propertyName && <div><dt>Property</dt><dd>{d.propertyName}</dd></div>}
              <div><dt>Covers</dt><dd>{r.coveredLabel}</dd></div>
              <div><dt>Limit</dt><dd>{limitText(r.limitAmount)}</dd></div>
              <div><dt>Period</dt><dd>{periodText(r.effectiveDate, r.endDate)}</dd></div>
              <div><dt>Source reference</dt><dd>{r.sourceReference}</dd></div>
            </dl>
          </>
        )}
        <p className="muted">{d.note}</p>
      </Card>
    </>
  )
}

function Changes({ d }: { d: FamilyGuarantyData }) {
  const ask = useHelpAboutPictures()
  return (
    <>
    <Picture id="family-obligation-changes" data={changeSpanPicture(d)} points={[]} onAsk={ask} />
    <Card labelledBy="guaranty-changes-h">
      <h2 id="guaranty-changes-h">Changes and renewals</h2>
      {d.changes.length === 0 ? <p>{d.record ? 'Nothing has been recorded.' : d.matchText}</p> : (
        <ul className="plain">
          {d.changes.map((c) => (
            <li key={c.version} id={changeRowId(c.version)}>
              <strong>{c.kindLabel}</strong> <span className={`family-badge family-badge--${c.current ? 'good' : 'neutral'}`}>{c.current ? 'Current' : 'Earlier'}</span>
              <p>{c.coveredLabel}, {limitText(c.limitAmount)}, {periodText(c.effectiveDate, c.endDate)}</p>
              <p className="muted">Recorded {formatDay(c.recordedUtc.slice(0, 10))}</p>
            </li>
          ))}
        </ul>
      )}
    </Card>
    </>
  )
}

function History() {
  const ask = useHelpAboutPictures()
  return (
    <Read name="guaranty-history" read={getFamilyGuarantyHistory}>
      {(d) => (
        <>
        <Picture id="family-access-history" data={historyTimelinePicture(d)} points={[]} onAsk={ask} />
        <Card labelledBy="guaranty-history-h">
          <h2 id="guaranty-history-h">Your history and receipts</h2>
          {d.items.length === 0 ? <p>Nothing yet.</p> : (
            <ul className="plain">
              {d.items.map((i, n) => (
                <li key={`${i.occurredAtUtc}-${n}`} id={historyRowId(n)}>
                  <strong>{i.label}</strong>
                  <p className="muted">{formatDay(i.occurredAtUtc.slice(0, 10))}{i.receiptCode ? `, receipt ${i.receiptCode}` : ''}</p>
                </li>
              ))}
            </ul>
          )}
          <p className="muted">{d.note}</p>
        </Card>
        </>
      )}
    </Read>
  )
}

function AskForm({ d, relationshipId }: { d: FamilyCasesData; relationshipId: string | undefined }) {
  const ask = useFamilyWrite(relationshipId, 'guaranty-cases', (v: CreateFamilyCaseRequest) => askFamilyGuarantyCase(v, relationshipId))
  const [topicCode, setTopic] = useState(d.topics[0]?.code ?? '')
  const [message, setMessage] = useState('')
  const [problem, setProblem] = useState('')
  const id = useId()
  const submit = () => {
    const short = message.trim().length < MESSAGE_MIN
    setProblem(short ? `Write at least ${MESSAGE_MIN} characters.` : '')
    if (!short) ask.mutate({ topicCode, message: message.trim() }, { onSuccess: () => setMessage('') })
  }
  return (
    <Card labelledBy="guaranty-ask-h">
      <h2 id="guaranty-ask-h">Ask about your guaranty</h2>
      <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); submit() }}>
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-t`}>What is it about?</label></div>
          <select id={`${id}-t`} className="field__input" value={topicCode} onChange={(e) => setTopic(e.target.value)}>
            {d.topics.map((t) => <option key={t.code} value={t.code}>{t.label}</option>)}
          </select>
        </div>
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-m`}>Your question</label></div>
          <textarea id={`${id}-m`} className="field__input" rows={3} maxLength={MESSAGE_MAX} value={message} onChange={(e) => setMessage(e.target.value)}
            aria-invalid={problem ? true : undefined} aria-describedby={problem ? `${id}-e` : undefined} />
          {problem && <p id={`${id}-e`} className="field__error" role="alert">{problem}</p>}
        </div>
        {ask.error && <Banner kind="warning" title="Not sent"><p>{problemOf(ask.error)}</p></Banner>}
        <div className="row"><Button icon={Send} type="submit" disabled={ask.isPending}>Ask</Button></div>
      </form>
      <p className="muted">{d.note}</p>
    </Card>
  )
}

function Help() {
  const ask = useHelpAboutPictures()
  return (
    <Read name="guaranty-cases" read={getFamilyGuarantyCases}>
      {(d, relationshipId) => (
        <>
          <Picture id="family-guaranty-help" data={casesTimelinePicture(d.cases, guarantyCaseRowId)} points={[]} onAsk={ask} />
          <AskForm d={d} relationshipId={relationshipId} />
          <Card labelledBy="guaranty-cases-h">
            <h2 id="guaranty-cases-h">Your questions</h2>
            {d.cases.length === 0 ? <p>You have not asked anything yet.</p> : (
              <ul className="plain" aria-live="polite">
                {d.cases.map((c) => (
                  <li key={c.reference} id={guarantyCaseRowId(c.reference)}>
                    <strong>{c.topicLabel}</strong> <span className={`family-badge family-badge--${c.status === 'ANSWERED' ? 'good' : 'neutral'}`}>{c.status === 'ANSWERED' ? 'Answered' : 'Waiting'}</span>
                    <p>{c.message}</p>
                    {c.answer && <p><strong>Answer:</strong> {c.answer}</p>}
                    <p className="muted">{c.reference}, asked {formatDay(c.createdAtUtc.slice(0, 10))}</p>
                  </li>
                ))}
              </ul>
            )}
          </Card>
        </>
      )}
    </Read>
  )
}

/** The guarantor's record, history and help (FAM9). These stay open after the guaranty ends. */
export function FamilyGuarantyRecordPage({ view }: { view: GuarantyView }) {
  const { me } = useConstituent()
  if (view === 'history') return <History key={me?.relationship.id} />
  if (view === 'help') return <Help key={me?.relationship.id} />
  return (
    <Read name="guaranty" read={getFamilyGuaranty}>
      {(d) => (view === 'record' ? <Record d={d} /> : <Changes d={d} />)}
    </Read>
  )
}
