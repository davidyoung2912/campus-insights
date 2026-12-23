import { useEffect, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { ArrivalData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { AlarmClock, CalendarCheck, CalendarPlus, Check, ListChecks, Truck, X } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { longDate } from '../domain/livingNav'
import { clock, countdownLine, parkingState, slotDays, slotTimes } from '../domain/moveIn'
import { useArrival, useBookArrival, useCancelArrival } from '../hooks/useMoveIn'
import { LivePage, type LiveProps } from './LivePage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { countdownPicture, fastPassPicture, parkingPicture, slotCalendarPicture } from '../domain/residentPictures'

const SUBTEXT: Readonly<Record<string, string>> = {
  'move-in-slot': 'Pick the hour you arrive',
  'fast-pass': 'Your code for the front desk',
  parking: 'Your loading-zone window',
  countdown: 'Days until move-in',
}

/** The minute of the day on this device, kept fresh every 20 seconds while a page that shows a countdown is open. */
function useMinuteOfDay(): number {
  const read = () => { const n = new Date(); return n.getHours() * 60 + n.getMinutes() }
  const [m, setM] = useState(read)
  useEffect(() => {
    const t = window.setInterval(() => setM(read()), 20_000)
    return () => window.clearInterval(t)
  }, [])
  return m
}

function SlotPicker({ d, busy, onBook }: { d: ArrivalData; busy: boolean; onBook: (id: string) => void }) {
  const days = slotDays(d.slots)
  if (days.length === 0) return <Card><p>No arrival slots are open at the moment. The building will add more as move-in gets closer.</p></Card>
  return (
    <>
      {days.map((day) => (
        <Card key={day.date} labelledBy={`lv-slot-${day.date}`}>
          <h2 id={`lv-slot-${day.date}`}>{day.label}</h2>
          <ul className="living-slots">
            {day.slots.map((s) => (
              <li key={s.id} className="living-slot" data-mine={s.mine ? 'true' : undefined}>
                <span><strong>{slotTimes(s)}</strong> <span className="muted">{s.full ? 'Full' : s.mine ? 'Your slot' : `${s.remaining} left`}</span></span>
                {s.mine ? <span className="badge badge--good">Booked</span>
                  : <Button icon={d.booking ? CalendarPlus : CalendarCheck} variant={d.booking ? 'secondary' : 'primary'} disabled={busy || s.full} onClick={() => onBook(s.id)}>{d.booking ? 'Change to this' : 'Book this'}</Button>}
              </li>
            ))}
          </ul>
        </Card>
      ))}
    </>
  )
}

/** The four arrival pages: pick a slot, the fast-pass code, the loading-zone window and the countdown. One data read serves all four. */
export default function LivingArrival({ tab, page }: LiveProps) {
  const q = useArrival()
  const book = useBookArrival()
  const cancel = useCancelArrival()
  const now = useMinuteOfDay()
  const ask = useHelpAboutPictures()
  const subtext = SUBTEXT[page.key] ?? ''
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading your arrival" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="Your arrival details could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const d = q.data
  const b = d.booking
  const failure = book.error ?? cancel.error
  const problem = failure ? (isApiError(failure) ? failure.message : 'That did not go through. Nothing was changed.') : ''
  const busy = book.isPending || cancel.isPending
  const bookingLine = b ? `${longDate(b.date)}, ${clock(b.startMinute)} to ${clock(b.endMinute)}` : ''

  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'move-in-slot' && (
        <>
          <Card labelledBy="lv-mine-h">
            <h2 id="lv-mine-h">Your arrival</h2>
            {b ? (
              <>
                <p role="status">You are booked for <strong>{bookingLine}</strong>.</p>
                <div className="row">
                  <Button icon={X} variant="secondary" disabled={busy} onClick={() => cancel.mutate()}>Cancel my booking</Button>
                  <LinkButton icon={Check} to="/living/pre-arrival/arrival/fast-pass" variant="tertiary">See my fast-pass</LinkButton>
                </div>
              </>
            ) : <p>You have not picked a time yet. Your move-in day is <strong>{longDate(d.moveInDate)}</strong>. Pick the hour that suits you; a limited number of people can arrive in each hour.</p>}
          </Card>
          <Picture id="living-slots" data={slotCalendarPicture(d)} points={[]} onAsk={ask} />
          <SlotPicker d={d} busy={busy} onBook={(id) => book.mutate(id)} />
        </>
      )}
      {page.key === 'fast-pass' && <Picture id="living-pass" data={fastPassPicture(d)} points={[]} onAsk={ask} />}
      {page.key === 'fast-pass' && (
        <Card labelledBy="lv-pass-h">
          <h2 id="lv-pass-h">Your fast-pass</h2>
          {b ? (
            <>
              <p className="living-pass" aria-label={`Your fast-pass code is ${b.passCode.split('').join(' ')}`}>{b.passCode}</p>
              <p>Valid for <strong>{bookingLine}</strong>.</p>
              <p className="muted">{d.passNote}</p>
            </>
          ) : (
            <>
              <p>You get a fast-pass code when you book a move-in slot.</p>
              <p className="row"><LinkButton icon={CalendarCheck} to="/living/pre-arrival/arrival">Pick a slot</LinkButton></p>
            </>
          )}
        </Card>
      )}
      {page.key === 'parking' && <Picture id="living-parking" data={parkingPicture(d, parkingState(d.booking, d.today, now).phase === 'open')} points={[]} onAsk={ask} />}
      {page.key === 'parking' && <ParkingCard d={d} now={now} />}
      {page.key === 'countdown' && <Picture id="living-countdown" data={countdownPicture(d)} points={[]} onAsk={ask} />}
      {page.key === 'countdown' && (
        <Card labelledBy="lv-count-h">
          <h2 id="lv-count-h">{countdownLine(d.daysToMoveIn)}</h2>
          <p className="living-bignum" aria-hidden="true">{d.daysToMoveIn}</p>
          <p>{d.daysToMoveIn === 1 ? 'day' : 'days'} to go. Your move-in day is {longDate(d.moveInDate)}.</p>
          <p>{b ? `You arrive on ${bookingLine}.` : 'You have not booked an arrival slot yet.'}</p>
          <div className="row">
            <LinkButton icon={ListChecks} to="/living/pre-arrival/get-ready" variant="secondary">My checklist</LinkButton>
            {!b && <LinkButton icon={CalendarCheck} to="/living/pre-arrival/arrival">Pick a slot</LinkButton>}
          </div>
        </Card>
      )}
    </LivePage>
  )
}

function ParkingCard({ d, now }: { d: ArrivalData; now: number }) {
  const state = parkingState(d.booking, d.today, now)
  const Icon = state.phase === 'open' ? Truck : AlarmClock
  return (
    <Card labelledBy="lv-park-h">
      <h2 id="lv-park-h">Loading zone</h2>
      <p className="living-park" data-phase={state.phase}><Icon aria-hidden="true" focusable="false" className="btn__icon" /> <span role="status">{state.text}</span></p>
      <p className="muted">The loading zone is held for {d.loadingMinutes} minutes from the start of your slot, so you can unload without moving the car. Parking for the rest of the day is first come, first served.</p>
      {state.phase === 'none' && <p className="row"><LinkButton icon={CalendarCheck} to="/living/pre-arrival/arrival">Pick a slot</LinkButton></p>}
    </Card>
  )
}
