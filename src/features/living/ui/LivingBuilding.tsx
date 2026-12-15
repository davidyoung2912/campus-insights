import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { AmenitiesData, AmenityData, GuestsData, PackagesData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { CalendarCheck, Check, Trash2, UserPlus, X } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { BOOKING_LABELS, BOOKING_TONES, GUEST_LABELS, guestNameProblem, GUEST_NAME_MAX, nightsText, packageLine } from '../domain/daily'
import { longDate } from '../domain/livingNav'
import { clock } from '../domain/moveIn'
import { useAddGuest, useAmenities, useBookAmenity, useCancelAmenityBooking, useCancelGuest, useCollectPackage, useGuests, usePackages } from '../hooks/useDaily'
import { LivePage, type LiveProps } from './LivePage'

const SUBTEXT: Readonly<Record<string, string>> = {
  packages: 'Parcels waiting for you',
  guests: 'Codes for the front desk',
  amenities: 'Study rooms, the gym and more',
}

const problemOf = (e: unknown) => (e ? (isApiError(e) ? e.message : 'That did not go through. Nothing was changed.') : '')

function Packages({ d, busy, onCollect }: { d: PackagesData; busy: boolean; onCollect: (id: string) => void }) {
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
              <li key={p.id} className="living-check">
                <div className="living-check__head">
                  <strong>{p.carrier}</strong>
                  {p.collectSoon && <span className="badge badge--watch">Collect soon</span>}
                </div>
                <p>{packageLine(p.daysWaiting)}, arrived {longDate(p.received)}{p.shelf ? `. Shelf ${p.shelf}` : ''}</p>
                <p>Pickup code: <strong>{p.pickupCode}</strong></p>
                <div className="row"><Button icon={Check} variant="secondary" disabled={busy} onClick={() => onCollect(p.id)}>I collected it</Button></div>
              </li>
            ))}
          </ul>
        )}
      </Card>
      {done.length > 0 && (
        <Card labelledBy="lv-pkdone-h">
          <h2 id="lv-pkdone-h">Collected</h2>
          <ul className="living-checks">{done.map((p) => <li key={p.id} className="living-check"><strong>{p.carrier}</strong><p className="muted">Arrived {longDate(p.received)}{p.pickedUp ? `, collected ${longDate(p.pickedUp)}` : ''}</p></li>)}</ul>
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

function AmenityCard({ a, busy, onBook }: { a: AmenityData; busy: boolean; onBook: (date: string, start: number) => void }) {
  const [day, setDay] = useState(a.days[0]?.date ?? '')
  const current = a.days.find((x) => x.date === day) ?? a.days[0]
  return (
    <Card labelledBy={`lv-am-${a.code}`}>
      <h2 id={`lv-am-${a.code}`}>{a.label}</h2>
      <p className="muted">Holds {a.capacity === 1 ? '1 person' : `${a.capacity} people`} at a time.</p>
      <div className="row" role="group" aria-label={`${a.label} day`}>
        {a.days.map((x) => <Button key={x.date} icon={CalendarCheck} variant={x.date === current?.date ? 'primary' : 'secondary'} aria-pressed={x.date === current?.date} onClick={() => setDay(x.date)}>{longDate(x.date).replace(/ \d{4}$/, '')}</Button>)}
      </div>
      <ul className="living-slots">
        {(current?.slots ?? []).map((s) => (
          <li key={s.startMinute} className="living-slot" data-mine={s.mine ? 'true' : undefined}>
            <span><strong>{clock(s.startMinute)} to {clock(s.endMinute)}</strong> <span className="muted">{s.past ? 'Passed' : s.mine ? 'Your booking' : s.full ? 'Full' : `${s.remaining} left`}</span></span>
            {s.mine ? <span className="badge badge--good">Booked</span>
              : <Button icon={CalendarCheck} disabled={busy || s.full || s.past} onClick={() => onBook(current!.date, s.startMinute)}>Book</Button>}
          </li>
        ))}
      </ul>
    </Card>
  )
}

function Amenities({ d, busy, onBook, onCancel }: { d: AmenitiesData; busy: boolean; onBook: (id: string, date: string, start: number) => void; onCancel: (id: string) => void }) {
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
      {d.amenities.map((a) => <AmenityCard key={a.id} a={a} busy={busy} onBook={(date, start) => onBook(a.id, date, start)} />)}
    </>
  )
}

/** Packages, guest passes and amenity booking: three pages in the Building tab. Each reads its own list; the server enforces every limit. */
export default function LivingBuilding({ tab, page }: LiveProps) {
  const subtext = SUBTEXT[page.key] ?? ''
  const pk = usePackages(), collect = useCollectPackage()
  const gs = useGuests(), addG = useAddGuest(), cancelG = useCancelGuest()
  const am = useAmenities(), book = useBookAmenity(), cancelB = useCancelAmenityBooking()
  const q = page.key === 'packages' ? pk : page.key === 'guests' ? gs : am
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="This page could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const problem = problemOf(page.key === 'packages' ? collect.error : page.key === 'guests' ? (addG.error ?? cancelG.error) : (book.error ?? cancelB.error))
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'packages' && <Packages d={pk.data!} busy={collect.isPending} onCollect={(id) => collect.mutate(id)} />}
      {page.key === 'guests' && <Guests d={gs.data!} busy={addG.isPending || cancelG.isPending} onAdd={(x) => addG.mutate(x)} onCancel={(id) => cancelG.mutate(id)} />}
      {page.key === 'amenities' && <Amenities d={am.data!} busy={book.isPending || cancelB.isPending} onBook={(amenityId, date, startMinute) => book.mutate({ amenityId, date, startMinute })} onCancel={(id) => cancelB.mutate(id)} />}
    </LivePage>
  )
}
