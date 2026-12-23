import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { AmenitiesData, AmenityData, GuestsData, PackagesData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { CalendarCheck, Check, ListPlus, Send, Trash2, UserPlus, X } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { BOOKING_LABELS, BOOKING_TONES, GUEST_LABELS, guestNameProblem, GUEST_NAME_MAX, nightsText, packageLine } from '../domain/daily'
import { longDate } from '../domain/livingNav'
import { clock } from '../domain/moveIn'
import { useAddGuest, useAmenities, useBookAmenity, useCancelAmenityBooking, useCancelGuest, useCollectPackage, useGuests, usePackages, useJoinWaitlist, useLeaveWaitlist, useReportPackage } from '../hooks/useDaily'
import { LivePage, type LiveProps } from './LivePage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { amenityDayPicture, guestRingPicture, guestStaysPicture, parcelPoints, parcelRowId, parcelsPicture } from '../domain/residentPictures'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { BOOKING_COLUMNS, bookingRows, PARCEL_COLUMNS, parcelRows } from '../domain/toolRows'

const SUBTEXT: Readonly<Record<string, string>> = {
  packages: 'Parcels waiting for you',
  guests: 'Codes for the front desk',
  amenities: 'Study rooms, the gym and more',
}

const problemOf = (e: unknown) => (e ? (isApiError(e) ? e.message : 'That did not go through. Nothing was changed.') : '')

type Report = (id: string, code: string, note?: string) => void

function Problem({ p, d, busy, onReport }: { p: PackagesData['items'][number]; d: PackagesData; busy: boolean; onReport: Report }) {
  const id = useId()
  const [code, setCode] = useState('')
  const [note, setNote] = useState('')
  return (
    <>
      {p.issue && <p><span className={`badge badge--${p.issue.status === 'OPEN' ? 'watch' : 'good'}`}>{p.issue.status === 'OPEN' ? 'Problem reported' : 'Resolved'}</span> {p.issue.label}.{p.issue.reply ? ` ${p.issue.reply}` : ''}</p>}
      {p.canReport && (
        <details>
          <summary>Something wrong with this parcel?</summary>
          <form className="form-flow" noValidate onSubmit={(e) => { e.preventDefault(); if (code) onReport(p.id, code, note.trim() || undefined) }}>
            <div className="field">
              <div className="field__top"><label htmlFor={`${id}-c`}>What went wrong?</label></div>
              <select id={`${id}-c`} className="field__input" value={code} onChange={(e) => setCode(e.target.value)}>
                <option value="">Pick one</option>
                {d.issueTypes.map((t) => <option key={t.code} value={t.code}>{t.label}</option>)}
              </select>
            </div>
            <div className="field">
              <div className="field__top"><label htmlFor={`${id}-n`}>A note (optional)</label></div>
              <input id={`${id}-n`} className="field__input" type="text" maxLength={200} autoComplete="off" value={note} onChange={(e) => setNote(e.target.value)} />
            </div>
            <Button icon={Send} type="submit" variant="secondary" disabled={busy || !code}>Report it</Button>
          </form>
        </details>
      )}
    </>
  )
}

function Packages({ d, busy, onCollect, onReport }: { d: PackagesData; busy: boolean; onCollect: (id: string) => void; onReport: Report }) {
  const waiting = d.items.filter((p) => p.status === 'WAITING')
  const done = d.items.filter((p) => p.status !== 'WAITING')
  return (
    <>
      <Banner kind="info" title="At the front desk"><p>{d.note}</p></Banner>
      <Card labelledBy="lv-pk-h">
        <h2 id="lv-pk-h">Waiting for you</h2>
        {waiting.length === 0 ? <p>Nothing is waiting for you.</p> : (
          <ul className="living-checks">
            {waiting.map((p) => (
              <li key={p.id} className="living-check" id={parcelRowId(p.id)}>
                <div className="living-check__head">
                  <strong>{p.carrier}</strong>
                  {p.collectSoon && <span className="badge badge--watch">Collect soon</span>}
                </div>
                <p>{packageLine(p.daysWaiting)}, arrived {longDate(p.received)}{p.shelf ? `. Shelf ${p.shelf}` : ''}</p>
                <p>Pickup code: <strong>{p.pickupCode}</strong></p>
                <div className="row"><Button icon={Check} variant="secondary" disabled={busy} onClick={() => onCollect(p.id)}>I collected it</Button></div>
                <Problem p={p} d={d} busy={busy} onReport={onReport} />
              </li>
            ))}
          </ul>
        )}
      </Card>
      {done.length > 0 && (
        <Card labelledBy="lv-pkdone-h">
          <h2 id="lv-pkdone-h">Collected</h2>
          <ul className="living-checks">{done.map((p) => <li key={p.id} className="living-check"><strong>{p.carrier}</strong><p className="muted">Arrived {longDate(p.received)}{p.pickedUp ? `, collected ${longDate(p.pickedUp)}` : ''}</p><Problem p={p} d={d} busy={busy} onReport={onReport} /></li>)}</ul>
        </Card>
      )}
    </>
  )
}

function GuestForm({ d, busy, onAdd }: { d: GuestsData; busy: boolean; onAdd: (x: { guestName: string; visitDate: string; nights: number }) => void }) {
  const id = useId()
  const [name, setName] = useState('')
  const [date, setDate] = useState(d.today)
  const [nights, setNights] = useState(1)
  const [touched, setTouched] = useState(false)
  const problem = guestNameProblem(name)
  const max = new Date(`${d.today}T00:00:00`)
  max.setDate(max.getDate() + d.advanceDays)
  const maxIso = `${max.getFullYear()}-${String(max.getMonth() + 1).padStart(2, '0')}-${String(max.getDate()).padStart(2, '0')}`
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); setTouched(true); if (!problem) { onAdd({ guestName: name.trim(), visitDate: date, nights }); setName('') } }}>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-n`}>Your guest's first name</label></div>
        <input id={`${id}-n`} className="field__input" type="text" autoComplete="off" maxLength={GUEST_NAME_MAX} value={name} aria-invalid={touched && problem ? true : undefined} aria-describedby={`${id}-e`} onChange={(e) => setName(e.target.value)} />
        <p id={`${id}-e`} className="field__error" role={touched && problem ? 'alert' : undefined}>{touched && problem ? problem : ''}</p>
      </div>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-d`}>Arrival date</label></div>
        <input id={`${id}-d`} className="field__input" type="date" min={d.today} max={maxIso} value={date} onChange={(e) => setDate(e.target.value)} />
      </div>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-nt`}>Nights</label></div>
        <select id={`${id}-nt`} className="field__input" value={nights} onChange={(e) => setNights(Number(e.target.value))}>
          {Array.from({ length: d.maxNights }, (_, i) => i + 1).map((n) => <option key={n} value={n}>{nightsText(n)}</option>)}
        </select>
      </div>
      <div className="row"><Button icon={UserPlus} type="submit" disabled={busy || d.active >= d.maxActive}>Make a guest pass</Button></div>
    </form>
  )
}

function Guests({ d, busy, onAdd, onCancel }: { d: GuestsData; busy: boolean; onAdd: (x: { guestName: string; visitDate: string; nights: number }) => void; onCancel: (id: string) => void }) {
  return (
    <>
      <Banner kind="info" title="A code, not a key"><p>{d.note}</p></Banner>
      <Card labelledBy="lv-gp-h">
        <h2 id="lv-gp-h">Your guest passes</h2>
        <p className="muted">{d.active} of {d.maxActive} active passes in use.</p>
        {d.items.length === 0 ? <p>You have not made a guest pass yet.</p> : (
          <ul className="living-checks">
            {d.items.map((g) => (
              <li key={g.id} className="living-check">
                <div className="living-check__head"><strong>{g.guestName}</strong><span className={`badge badge--${g.status === 'ACTIVE' ? 'good' : 'neutral'}`}>{GUEST_LABELS[g.status] ?? g.status}</span></div>
                <p>{longDate(g.visitDate)}, {nightsText(g.nights)}</p>
                {g.status === 'ACTIVE' && <p>Pass code: <strong>{g.code}</strong></p>}
                {g.status === 'ACTIVE' && <div className="row"><Button icon={X} variant="tertiary" disabled={busy} onClick={() => onCancel(g.id)}>Cancel this pass</Button></div>}
              </li>
            ))}
          </ul>
        )}
      </Card>
      <Card labelledBy="lv-gpnew-h">
        <h2 id="lv-gpnew-h">New guest pass</h2>
        <GuestForm d={d} busy={busy} onAdd={onAdd} />
      </Card>
    </>
  )
}

function AmenityCard({ a, busy, onBook, onWait }: { a: AmenityData; busy: boolean; onBook: (date: string, start: number) => void; onWait: (date: string, start: number) => void }) {
  const [day, setDay] = useState(a.days[0]?.date ?? '')
  const current = a.days.find((x) => x.date === day) ?? a.days[0]
  return (
    <Card labelledBy={`lv-am-${a.code}`}>
      <h2 id={`lv-am-${a.code}`}>{a.label}</h2>
      <p className="muted">Holds {a.capacity === 1 ? '1 person' : `${a.capacity} people`} at a time.</p>
      {a.rules && <p><strong>Rules:</strong> {a.rules}</p>}
      {a.accessibility && <p><strong>Accessibility:</strong> {a.accessibility}</p>}
      <div className="row" role="group" aria-label={`${a.label} day`}>
        {a.days.map((x) => <Button key={x.date} icon={CalendarCheck} variant={x.date === current?.date ? 'primary' : 'secondary'} aria-pressed={x.date === current?.date} onClick={() => setDay(x.date)}>{longDate(x.date).replace(/ \d{4}$/, '')}</Button>)}
      </div>
      <ul className="living-slots">
        {(current?.slots ?? []).map((s) => (
          <li key={s.startMinute} className="living-slot" data-mine={s.mine ? 'true' : undefined}>
            <span><strong>{clock(s.startMinute)} to {clock(s.endMinute)}</strong> <span className="muted">{s.past ? 'Passed' : s.mine ? 'Your booking' : s.full ? 'Full' : `${s.remaining} left`}</span></span>
            {s.mine ? <span className="badge badge--good">Booked</span>
              : s.full && !s.past ? (s.waiting ? <span className="badge badge--info">On the waitlist</span> : <Button icon={ListPlus} variant="secondary" disabled={busy} onClick={() => onWait(current!.date, s.startMinute)}>Join waitlist</Button>)
              : <Button icon={CalendarCheck} disabled={busy || s.past} onClick={() => onBook(current!.date, s.startMinute)}>Book</Button>}
          </li>
        ))}
      </ul>
    </Card>
  )
}

function Amenities({ d, busy, onBook, onCancel, onWait, onLeave }: { d: AmenitiesData; busy: boolean; onBook: (id: string, date: string, start: number) => void; onCancel: (id: string) => void; onWait: (id: string, date: string, start: number) => void; onLeave: (id: string) => void }) {
  const mine = d.bookings.filter((b) => b.status === 'BOOKED' || b.status === 'CHECKED_IN' || b.status === 'RELEASED')
  return (
    <>
      <Banner kind="info" title="How booking works"><p>{d.note} You can hold {d.maxUpcoming} upcoming bookings.</p></Banner>
      <Card labelledBy="lv-mine-h">
        <h2 id="lv-mine-h">Your bookings</h2>
        {mine.length === 0 ? <p>You have no bookings.</p> : (
          <ul className="living-checks">
            {mine.map((b) => (
              <li key={b.id} className="living-check">
                <div className="living-check__head"><strong>{b.amenityLabel}</strong><span className={`badge badge--${BOOKING_TONES[b.status] ?? 'neutral'}`}>{BOOKING_LABELS[b.status] ?? b.status}</span></div>
                <p>{longDate(b.date)}, {clock(b.startMinute)} to {clock(b.endMinute)}</p>
                {b.status === 'BOOKED' && <div className="row"><Button icon={Trash2} variant="tertiary" disabled={busy} onClick={() => onCancel(b.id)}>Cancel booking</Button></div>}
              </li>
            ))}
          </ul>
        )}
      </Card>
      {d.waitlist.length > 0 && (
        <Card labelledBy="lv-wait-h">
          <h2 id="lv-wait-h">Your waitlist</h2>
          <p className="muted">Nothing is booked for you. When a place opens it shows here. You can wait for {d.maxWaitlist} times at once.</p>
          <ul className="living-checks">
            {d.waitlist.map((w) => (
              <li key={w.id} className="living-check">
                <div className="living-check__head"><strong>{w.amenityLabel}</strong>{w.placeOpen && <span className="badge badge--good">A place is open</span>}</div>
                <p>{longDate(w.date)}, {clock(w.startMinute)} to {clock(w.endMinute)}</p>
                <div className="row">
                  {w.placeOpen && <Button icon={CalendarCheck} disabled={busy} onClick={() => onBook(w.amenityId, w.date, w.startMinute)}>Book it</Button>}
                  <Button icon={X} variant="tertiary" disabled={busy} onClick={() => onLeave(w.id)}>Leave the waitlist</Button>
                </div>
              </li>
            ))}
          </ul>
        </Card>
      )}
      {d.amenities.map((a) => <AmenityCard key={a.id} a={a} busy={busy} onBook={(date, start) => onBook(a.id, date, start)} onWait={(date, start) => onWait(a.id, date, start)} />)}
    </>
  )
}

/** Packages, guest passes and amenity booking: three pages in the Building tab. Each reads its own list; the server enforces every limit. */
export default function LivingBuilding({ tab, page }: LiveProps) {
  const subtext = SUBTEXT[page.key] ?? ''
  const pk = usePackages(), collect = useCollectPackage()
  const gs = useGuests(), addG = useAddGuest(), cancelG = useCancelGuest()
  const am = useAmenities(), book = useBookAmenity(), cancelB = useCancelAmenityBooking()
  const report = useReportPackage(), wait = useJoinWaitlist(), leave = useLeaveWaitlist()
  const ask = useHelpAboutPictures()
  const parcels = pk.data ? parcelsPicture(pk.data) : null
  // Guest passes are a list of people, so they are never reported.
  useReportRows('Waiting parcels', PARCEL_COLUMNS, page.key === 'packages' ? parcelRows(pk.data?.items ?? []) : [])
  useReportRows('Your bookings', BOOKING_COLUMNS, page.key === 'amenities' ? bookingRows(am.data?.bookings ?? []) : [])
  const q = page.key === 'packages' ? pk : page.key === 'guests' ? gs : am
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="This page could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const problem = problemOf(page.key === 'packages' ? (collect.error ?? report.error) : page.key === 'guests' ? (addG.error ?? cancelG.error) : (book.error ?? cancelB.error ?? wait.error ?? leave.error))
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'packages' && parcels && <Picture id="living-parcels" data={parcels} points={parcelPoints(parcels)} onAsk={ask} />}
      {page.key === 'guests' && <Picture id="living-guest-stays" data={guestStaysPicture(gs.data!)} points={[]} onAsk={ask} />}
      {page.key === 'guests' && <Picture id="living-guest-passes" data={guestRingPicture(gs.data!)} points={[]} onAsk={ask} />}
      {page.key === 'amenities' && <Picture id="living-amenities" data={amenityDayPicture(am.data!)} points={[]} onAsk={ask} />}
      {page.key === 'packages' && <Packages d={pk.data!} busy={collect.isPending || report.isPending} onCollect={(id) => collect.mutate(id)} onReport={(id, code, note) => report.mutate({ id, code, note })} />}
      {page.key === 'guests' && <Guests d={gs.data!} busy={addG.isPending || cancelG.isPending} onAdd={(x) => addG.mutate(x)} onCancel={(id) => cancelG.mutate(id)} />}
      {page.key === 'amenities' && <Amenities d={am.data!} busy={book.isPending || cancelB.isPending || wait.isPending || leave.isPending} onWait={(amenityId, date, startMinute) => wait.mutate({ amenityId, date, startMinute })} onLeave={(id) => leave.mutate(id)} onBook={(amenityId, date, startMinute) => book.mutate({ amenityId, date, startMinute })} onCancel={(id) => cancelB.mutate(id)} />}
    </LivePage>
  )
}
