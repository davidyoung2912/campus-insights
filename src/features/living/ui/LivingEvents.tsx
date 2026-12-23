import { useMutation } from '@tanstack/react-query'
import { useId, useState } from 'react'
import { checkInLivingEvent } from '../../../shared/api/livingAssistantEndpoints'
import { isApiError } from '../../../shared/api/errors'
import type { EventData, EventsData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { CalendarCheck, Check, X } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { eventCalendarPicture, eventPlacesPicture, eventRowId, pointAt } from '../domain/residentLaterPictures'
import { EVENT_STATUS_LABELS, EVENT_STATUS_TONES, eventWhen, groupByDate, labelsOf, spotsText, toggleDiet } from '../domain/communityLife'
import { longDate } from '../domain/livingNav'
import { useCancelRsvp, useEventInterests, useEvents, useRsvp } from '../hooks/useCommunityLife'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { EVENT_COLUMNS, eventRows } from '../domain/toolRows'
import { LivePage, type LiveProps } from './LivePage'

const problemOf = (e: unknown) => (e ? (isApiError(e) ? e.message : 'That did not go through. Nothing was changed.') : '')

function EventItem({ e, data, busy, onRsvp, onCancel }: { e: EventData; data: EventsData; busy: boolean; onRsvp: (id: string, diet: string[]) => void; onCancel: (id: string) => void }) {
  const id = useId()
  const [diet, setDiet] = useState<string[]>([...e.myDiet])
  const going = e.status === 'GOING'
  const offered = labelsOf(e.dietOffered, data.diets)
  return (
    <li id={eventRowId(e.id)} className="living-check">
      <div className="living-check__head">
        <strong>{e.title}</strong>
        <span className="badge badge--neutral">{e.kindLabel}</span>
        {e.interested && <span className="badge badge--info">Matches your interests</span>}
        <span className={`badge badge--${EVENT_STATUS_TONES[e.status] ?? 'neutral'}`}>{EVENT_STATUS_LABELS[e.status] ?? e.status}</span>
      </div>
      <p>{eventWhen(e)}. {e.place}.</p>
      <p>{e.detail}</p>
      <p className="muted">{e.status === 'PAST' ? 'This event is over.' : spotsText(e.spotsLeft)}{offered.length > 0 ? `. Food offered for: ${offered.join(', ')}` : ''}</p>
      {e.canRsvp && (
        <form className="stack" noValidate onSubmit={(ev) => { ev.preventDefault(); onRsvp(e.id, diet) }}>
          <fieldset className="field">
            <legend>Dietary needs (optional, up to {data.maxDiet})</legend>
            <div className="row">
              {data.diets.map((d) => (
                <label key={d.code} className="check" htmlFor={`${id}-${d.code}`}><input id={`${id}-${d.code}`} type="checkbox" checked={diet.includes(d.code)} onChange={() => setDiet(toggleDiet(diet, d.code, data.maxDiet))} /> {d.label}</label>
              ))}
            </div>
          </fieldset>
          <div className="row">
            <Button icon={CalendarCheck} type="submit" disabled={busy}>{going ? 'Update my needs' : 'Take a place'}</Button>
            {going && <Button icon={X} variant="tertiary" disabled={busy} onClick={() => onCancel(e.id)}>Give up my place</Button>}
          </div>
        </form>
      )}
      {e.date === data.today && <CheckIn e={e} />}
    </li>
  )
}

/** The code staff show at today's event. Each person is counted once; staff see the count only. */
function CheckIn({ e }: { e: EventData }) {
  const check = useMutation({ mutationFn: (code: string) => checkInLivingEvent(e.id, code) })
  const [code, setCode] = useState('')
  return (
    <form className="form-flow" onSubmit={(ev) => { ev.preventDefault(); check.mutate(code, { onSuccess: () => setCode('') }) }}>
      <Field label={`Check-in code for ${e.title}`} value={code} maxLength={6} onChange={(ev) => setCode(ev.target.value)} />
      <Button icon={Check} type="submit" variant="secondary" disabled={code.trim().length !== 6 || check.isPending}>Check in</Button>
      {check.data && <p role="status">{check.data.data.message}</p>}
      {check.error && <p role="alert" className="field__error">{(isApiError(check.error) ? Object.values(check.error.fieldErrors ?? {})[0]?.[0] : undefined) ?? 'That did not go through.'}</p>}
    </form>
  )
}

/** Events at the resident's property with RSVP and dietary needs (CL10b). The server decides what is open, full or over and keeps each person's needs private. */
export default function LivingEvents({ tab, page }: LiveProps) {
  const q = useEvents(), rsvp = useRsvp(), cancel = useCancelRsvp(), interests = useEventInterests()
  const ask = useHelpAboutPictures()
  useReportRows('Events', EVENT_COLUMNS, eventRows(q.data?.items ?? []))
  const subtext = 'What is on at your building'
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="This page could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const d = q.data
  const problem = problemOf(rsvp.error ?? cancel.error ?? interests.error)
  const busy = rsvp.isPending || cancel.isPending
  const mine = d.items.filter((e) => e.status === 'GOING')
  const calendar = eventCalendarPicture(d)
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      <Banner kind="info" title="Your needs stay private"><p>{d.note} You can hold {d.maxUpcoming} places at a time.</p></Banner>
      <Picture id="living-events" data={calendar} points={pointAt(calendar, 'current', (m) => `You have a place at ${m.label}.`)} onAsk={ask} />
      <Picture id="living-event-places" data={eventPlacesPicture(d)} points={[]} onAsk={ask} />
      <Card>
        <details>
          <summary>Your interests{d.interests.length > 0 ? ` (${d.interests.length})` : ''}</summary>
          <fieldset className="field">
            <legend>Mark events of these kinds for me</legend>
            <div className="row">
              {d.kinds.map((k) => (
                <label key={k.code} className="check"><input type="checkbox" checked={d.interests.includes(k.code)} disabled={interests.isPending}
                  onChange={() => interests.mutate({ kinds: d.interests.includes(k.code) ? d.interests.filter((x) => x !== k.code) : [...d.interests, k.code] })} /> {k.label}</label>
              ))}
            </div>
          </fieldset>
        </details>
      </Card>
      {mine.length > 0 && (
        <Card labelledBy="lv-ev-mine"><h2 id="lv-ev-mine">Your places</h2>
          <ul className="living-checks">{mine.map((e) => <li key={e.id} className="living-check"><strong>{e.title}</strong><p>{eventWhen(e)}</p></li>)}</ul>
        </Card>
      )}
      {groupByDate(d.items).map((g) => (
        <Card key={g.date} labelledBy={`lv-ev-${g.date}`}>
          <h2 id={`lv-ev-${g.date}`}>{longDate(g.date)}{g.date < d.today ? ' (over)' : g.date === d.today ? ' (today)' : ''}</h2>
          <ul className="living-checks">
            {g.items.map((e) => <EventItem key={`${e.id}|${e.myDiet.join()}`} e={e} data={d} busy={busy} onRsvp={(id, diet) => rsvp.mutate({ id, body: { diet } })} onCancel={(id) => cancel.mutate(id)} />)}
          </ul>
        </Card>
      ))}
      {d.items.length === 0 && <Card><p>No events are planned yet.</p></Card>}
    </LivePage>
  )
}
