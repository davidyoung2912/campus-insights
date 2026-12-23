import { useId, useState, type ReactNode } from 'react'
import {
  getSupporterAnswers, getSupporterArrival, getSupporterCases, getSupporterContact, getSupporterProgress, getSupporterTasks,
} from '../../../shared/api/familySupporterEndpoints'
import type { Envelope, FamilyContactData, FamilyNoticeData, FamilySupportTaskData } from '../../../shared/api/types'
import { ConnectRelayView } from '../../../shared/connect/ConnectRelayView'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, ListChecks, Send, ThumbsUp } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { casesTimelinePicture, noticeRowId, noticeTimelinePicture } from '../domain/familyGuarantorPictures'
import {
  appointmentPicture, contactRowId, contactTilesPicture, progressJourneyPicture, supportCaseRowId, supportRailPicture, supportRingPicture, supportTaskFacts, supportTaskRowId,
} from '../domain/familySharedPictures'
import { formatDay } from '../domain/familyTasks'
import {
  appointmentText, MESSAGE_MAX, MESSAGE_MIN, openTasks, PUBLIC_GUIDES, taskStateText, taskTone, type SupporterView,
} from '../domain/familySupporter'
import { useConstituent } from '../hooks/constituentContext'
import { useFamilyConnect } from '../hooks/useFamilyMoveIn'
import { problemOf, useAskSupporterCase, useSupporterContactChoice, useSupporterRead, useSupporterTask } from '../hooks/useFamilySupporter'

/** One family read with its loading and failure states. */
export function Read<T>({ name, read, children }: { name: string; read: (r?: string, s?: AbortSignal) => Promise<Envelope<T>>; children: (d: T, relationshipId: string | undefined) => ReactNode }) {
  const { me } = useConstituent()
  const relationshipId = me?.relationship.id
  const query = useSupporterRead(name, read, relationshipId)
  if (query.data !== undefined) return <>{children(query.data, relationshipId)}</>
  if (query.isPending) return <Skeleton height="8rem" />
  return (
    <Banner kind="warning" title="This could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
      <p>{problemOf(query.error)}</p>
    </Banner>
  )
}

export function Notices({ items, empty }: { items: readonly FamilyNoticeData[]; empty: string }) {
  if (items.length === 0) return <p>{empty}</p>
  return (
    <ul className="plain">
      {items.map((n) => (
        <li key={n.id} id={noticeRowId(n.id)}>
          <strong>{n.title}</strong> <span className={`badge badge--${n.kind === 'EMERGENCY' ? 'bad' : 'neutral'}`}>{n.kindTitle}</span>
          <p>{n.body}</p>
          <p className="muted">Posted by the property, {formatDay(n.postedUtc.slice(0, 10))}</p>
        </li>
      ))}
    </ul>
  )
}

export function Section({ title, children }: { title: string; children: ReactNode }) {
  const id = useId()
  return (
    <Card labelledBy={id}>
      <h2 id={id}>{title}</h2>
      {children}
    </Card>
  )
}

function Tasks({ view }: { view: 'reminders' | 'checklist' }) {
  const { me } = useConstituent()
  const act = useSupporterTask(me?.relationship.id)
  const ask = useHelpAboutPictures()
  const row = (t: FamilySupportTaskData) => (
    <li key={t.id} id={supportTaskRowId(t.id)} className="living-check">
      <div className="living-check__head"><strong>{t.title}</strong> <span className={`badge badge--${taskTone(t.state)}`}>{taskStateText(t)}</span></div>
      <p>{t.instruction}</p>
      {t.state !== 'DONE' && (
        <div className="row">
          {view === 'reminders' && (t.acknowledged
            ? <span className="muted">You have seen this.</span>
            : <Button icon={ThumbsUp} variant="secondary" disabled={act.isPending} onClick={() => act.mutate({ taskId: t.id, action: 'acknowledge' })}>Got it</Button>)}
          <Button icon={Check} variant="secondary" disabled={act.isPending} onClick={() => act.mutate({ taskId: t.id, action: 'done' })}>Mark done</Button>
        </div>
      )}
    </li>
  )
  return (
    <Read name="tasks" read={getSupporterTasks}>
      {(d) => {
        const items = view === 'reminders' ? openTasks(d.tasks) : d.tasks
        const facts = supportTaskFacts(items)
        return (
          <>
          {view === 'checklist' && d.shared && <Picture id="family-support-done" data={supportRingPicture(items)} points={[]} onAsk={ask} />}
          {d.shared && <Picture id={`family-support-${view}`} data={supportRailPicture(items)} facts={facts} onAsk={ask} />}
          <Section title={view === 'reminders' ? 'Waiting for you' : 'Your family checklist'}>
            {act.error && <Banner kind="warning" title="Not saved"><p>{problemOf(act.error)}</p></Banner>}
            {!d.shared ? <p>{d.note}</p> : (
              <>
                {items.length === 0 && <p>{view === 'reminders' ? 'Nothing is waiting for you.' : 'The resident has not given you any tasks.'}</p>}
                <ul className="living-checks">{items.map(row)}</ul>
                <p className="muted">{d.note}</p>
              </>
            )}
          </Section>
          </>
        )
      }}
    </Read>
  )
}

export interface ChoiceWrite {
  error: unknown
  isPending: boolean
  mutate: (v: { category: string; enabled: boolean; channel: string }) => void
}

/** The person's own notice choices. A locked category is always on; its channel can still be chosen. */
export function Choices({ d, choose, locked }: { d: Pick<FamilyContactData, 'categories' | 'channels' | 'note'>; choose: ChoiceWrite; locked?: string }) {
  const id = useId()
  return (
    <Section title="What you hear about">
      {!!choose.error && <Banner kind="warning" title="Not saved"><p>{problemOf(choose.error)}</p></Banner>}
      <ul className="living-checks">
        {d.categories.map((c) => (
          <li key={c.code} id={contactRowId(c.code)} className="living-check">
            <label className="check">
              <input type="checkbox" checked={c.enabled} disabled={choose.isPending || c.code === locked} onChange={(e) => choose.mutate({ category: c.code, enabled: e.target.checked, channel: c.channel })} />{' '}
              <strong>{c.title}</strong>
            </label>
            <p>{c.explanation}</p>
            <div className="field">
              <div className="field__top"><label htmlFor={`${id}-${c.code}`}>How, for {c.title.toLowerCase()}</label></div>
              <select id={`${id}-${c.code}`} className="field__input" value={c.channel} disabled={choose.isPending}
                onChange={(e) => choose.mutate({ category: c.code, enabled: c.enabled, channel: e.target.value })}>
                {d.channels.map((x) => <option key={x.code} value={x.code}>{x.label}</option>)}
              </select>
            </div>
            <p className="muted">{c.code === locked ? 'Always on.' : c.chosenAtUtc ? `${c.enabled ? 'Turned on' : 'Turned off'} by you on this page, ${formatDay(c.chosenAtUtc.slice(0, 10))}.` : 'Not chosen yet.'}</p>
          </li>
        ))}
      </ul>
      <p className="muted">{d.note}</p>
    </Section>
  )
}

function Help() {
  const { me } = useConstituent()
  const ask = useAskSupporterCase(me?.relationship.id)
  const picture = useHelpAboutPictures()
  const [topicCode, setTopic] = useState('MOVE_IN')
  const [message, setMessage] = useState('')
  const [problem, setProblem] = useState('')
  const id = useId()
  const submit = () => {
    const short = message.trim().length < MESSAGE_MIN
    setProblem(short ? `Write at least ${MESSAGE_MIN} characters.` : '')
    if (!short) ask.mutate({ topicCode, message: message.trim() }, { onSuccess: () => setMessage('') })
  }
  return (
    <Read name="cases" read={getSupporterCases}>
      {(d) => (
        <>
          <Picture id="family-support-help" data={casesTimelinePicture(d.cases, supportCaseRowId)} points={[]} onAsk={picture} />
          <Section title="Ask the property team">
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
          </Section>
          <Section title="Your questions">
            {d.cases.length === 0 ? <p>You have not asked anything yet.</p> : (
              <ul className="plain" aria-live="polite">
                {d.cases.map((c) => (
                  <li key={c.reference} id={supportCaseRowId(c.reference)}>
                    <strong>{c.topicLabel}</strong> <span className={`badge badge--${c.status === 'ANSWERED' ? 'good' : 'neutral'}`}>{c.status === 'ANSWERED' ? 'Answered' : 'Waiting'}</span>
                    <p>{c.message}</p>
                    {c.answer && <p><strong>Answer:</strong> {c.answer}</p>}
                    <p className="muted">{c.reference}, asked {formatDay(c.createdAtUtc.slice(0, 10))}</p>
                  </li>
                ))}
              </ul>
            )}
          </Section>
        </>
      )}
    </Read>
  )
}

function Guides() {
  const { me } = useConstituent()
  const connect = useFamilyConnect(me?.relationship.id)
  return (
    <>
      {PUBLIC_GUIDES.map((g) => (
        <Section key={g.title} title={g.title}>
          <ul>{g.points.map((p) => <li key={p}>{p}</li>)}</ul>
        </Section>
      ))}
      {connect.data && <ConnectRelayView data={connect.data} idPrefix="sup-connect" />}
    </>
  )
}

function SupporterChoices({ d, relationshipId }: { d: FamilyContactData; relationshipId: string | undefined }) {
  return <Choices d={d} choose={useSupporterContactChoice(relationshipId)} />
}

/** The family supporter's pages (FAM7). Everything private is filtered by the server from what the resident shares. */
export function FamilySupporterPage({ view }: { view: SupporterView }) {
  const ask = useHelpAboutPictures()
  if (view === 'reminders' || view === 'checklist') return <Tasks view={view} />
  if (view === 'guides') return <Guides />
  if (view === 'help') return <Help />
  if (view === 'progress') {
    return (
      <Read name="progress" read={getSupporterProgress}>
        {(d) => (
          <>
          <Picture id="family-progress" data={progressJourneyPicture(d)} points={[]} onAsk={ask} />
          <Section title="Shared by the resident">
            {!d.shared ? <p>{d.note}</p> : (
              <>
                <dl>{d.milestones.map((m) => <div key={m.code}><dt>{m.title}</dt><dd>{m.state}</dd></div>)}</dl>
                <p className="muted">{d.note}</p>
              </>
            )}
          </Section>
          </>
        )}
      </Read>
    )
  }
  if (view === 'arrival') {
    return (
      <Read name="arrival" read={getSupporterArrival}>
        {(d) => (
          <>
            <Picture id="family-support-appointment" data={appointmentPicture(d.appointmentShared ? d.appointment : null)} points={[]} onAsk={ask} />
            <Section title="Arrival time">
              <p>{!d.appointmentShared ? 'The resident has not shared their arrival time with you.' : d.appointment ? appointmentText(d.appointment.date, d.appointment.startMinute) : 'No arrival time has been booked yet.'}</p>
              {d.appointment && <p className="muted">Shared by the resident.</p>}
            </Section>
            <Section title={d.propertyName ? `Arriving at ${d.propertyName}` : 'Arriving'}>
              <Notices items={d.notices} empty="The property has not posted arrival details yet." />
              <p className="muted">{d.note}</p>
            </Section>
          </>
        )}
      </Read>
    )
  }
  if (view === 'answers') {
    return (
      <Read name="answers" read={getSupporterAnswers}>
        {(d) => (
          <Section title="Questions you can ask">
            {d.answers.map((a) => (
              <details key={a.code}>
                <summary>{a.question}</summary>
                <p>{a.answer}</p>
                <p className="muted">Based on: {a.basis}</p>
              </details>
            ))}
            <p className="muted">{d.note}</p>
          </Section>
        )}
      </Read>
    )
  }
  return (
    <Read name="contact" read={getSupporterContact}>
      {(d, relationshipId) => view === 'preferences' ? (
        <>
          <Picture id="family-preferences" data={contactTilesPicture(d)} points={[]} onAsk={ask} />
          <SupporterChoices d={d} relationshipId={relationshipId} />
          <Section title="What would be sent">
            {d.wouldSend.length === 0 ? <p>Nothing at the moment.</p> : <ul>{d.wouldSend.map((l) => <li key={l.text}>{l.text} <span className="muted">({l.channel})</span></li>)}</ul>}
          </Section>
        </>
      ) : (
        <>
          <Picture id="family-support-notices" data={noticeTimelinePicture(d.notices)} points={[]} onAsk={ask} />
          <Section title="Building notices">
            <Notices items={d.notices} empty="No current notice for what you follow. Turn on a kind below to see it here." />
          </Section>
          <SupporterChoices d={{ ...d, categories: d.categories.filter((c) => c.code !== 'SUPPORT_TASKS') }} relationshipId={relationshipId} />
        </>
      )}
    </Read>
  )
}
