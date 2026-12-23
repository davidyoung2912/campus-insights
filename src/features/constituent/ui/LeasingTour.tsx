import { useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { bookedRowId, slotCalendarPicture, tourTimelinePicture } from '../domain/leasingPictures'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useSearchParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { TourBookingData, TourSlotData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { ArrowRight, Ban, CalendarCheck, CalendarClock, CalendarPlus, Download, RefreshCw, Search } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { saveBlob } from '../../../shared/ui/download'
import { FOLLOW_UPS } from '../domain/leasingBrowse'
import { tourCalendar } from '../domain/leasingCalendar'
import { findTab, pagesFor, tabRoute } from '../domain/apps'
import { useConstituent } from '../hooks/constituentContext'
import { useLeasingProspectTours } from '../hooks/useLeasingProspect'
import {
  ACCESS_CHOICES, PARTY_CHOICES, askAboutVisit, bookingTone, bookingWhen, changeNote, EMPTY_FIND, EMPTY_TOUR, findSchema, groupByDay, offerSummary, placesText, serverTourErrors, slotKey, splitSlotKey, tourSchema,
  type FindValues, type TourValues,
} from '../domain/leasingTour'
import { useBookTour, useCancelTour, useFindTour, useLeadChallenge, useLeasingProperties, useRescheduleTour, useTourSlots } from '../hooks/useLeasingPublic'

function Failed({ retry, what }: { retry: () => void; what: string }) {
  return (
    <Banner kind="warning" title={`${what} could not load`} action={<Button icon={RefreshCw} variant="secondary" onClick={retry}>Try again</Button>}>
      <p>The server could not be reached. Nothing was changed.</p>
    </Banner>
  )
}

/** The offered times as one choice, grouped by day. A radio group, so a keyboard and a screen reader reach every time. */
function SlotPicker({ slots, value, onChange, error }: { slots: readonly TourSlotData[]; value: string; onChange: (key: string) => void; error?: string }) {
  return (
    <fieldset className="tour-slots" aria-describedby={error ? 'tour-slot-error' : undefined}>
      <legend>Tour time</legend>
      {groupByDay(slots).map((day) => (
        <div key={day.date} role="group" aria-label={day.dayLabel}>
          <h4>{day.dayLabel}</h4>
          <div className="row">
            {day.slots.map((s) => {
              const key = slotKey({ date: s.date, startTime: s.startTime })
              return (
                <label key={key} className="choice">
                  <input type="radio" name="tour-slot" value={key} checked={value === key} onChange={() => onChange(key)} />
                  <span>{s.timeLabel}<small>{placesText(s.placesLeft)}</small></span>
                </label>
              )
            })}
          </div>
        </div>
      ))}
      {error && <p id="tour-slot-error" role="alert" className="field__error">{error}</p>}
    </fieldset>
  )
}

function CalendarButton({ booking }: { booking: TourBookingData }) {
  return (
    <Button icon={Download} variant="secondary" aria-label={`Calendar file for ${booking.propertyName}, ${bookingWhen(booking)}`}
      onClick={() => saveBlob(new Blob([tourCalendar(booking)], { type: 'text/calendar' }), 'campus-leasing-tour.ics')}>Calendar file</Button>
  )
}

/** A verified prospect's own tours (LSG9). */
function MyTours() {
  const q = useLeasingProspectTours(true)
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="6rem" />
  if (q.isError || !q.data) return <Failed what="Your tours" retry={() => void q.refetch()} />
  const d = q.data.data
  return (
    <>
    <Picture id="leasing-my-tours" data={tourTimelinePicture(d.tours)} points={[]} onAsk={ask} />
    <Card labelledBy="ls-mine-h">
      <h2 id="ls-mine-h">Your tours</h2>
      <p className="muted">{d.note}</p>
      {d.verified && d.tours.length === 0 && <p>No tour is booked with your address.</p>}
      <ul className="family-tasks">
        {d.tours.map((t) => (
          <li key={t.reference} id={bookedRowId(t.reference)} className="family-task">
            <div>
              <strong>{t.propertyName}</strong>
              <p>{bookingWhen(t)}. {t.statusLabel}{t.hostName ? `. With ${t.hostName}` : ''}</p>
              <p className="muted">Reference <code>{t.reference}</code></p>
            </div>
            {t.status === 'BOOKED' && <div className="family-task__when"><CalendarButton booking={t} /></div>}
          </li>
        ))}
      </ul>
    </Card>
    </>
  )
}

/** A booking as its owner sees it: when, the reference to keep, the reminders that would be sent, and (while it can change) move or cancel. The email stays in memory only. */
function BookingCard({ booking, email, onUpdate }: { booking: TourBookingData; email: string; onUpdate: (b: TourBookingData) => void }) {
  const [moving, setMoving] = useState(false)
  const [confirming, setConfirming] = useState(false)
  const [pick, setPick] = useState('')
  const slots = useTourSlots(moving ? booking.propertyId : null)
  const move = useRescheduleTour()
  const cancel = useCancelTour()
  const tone = bookingTone(booking.status)
  const failure = (e: unknown, fallback: string) => (isApiError(e) ? e.message : fallback)
  const doMove = () => {
    const ref = splitSlotKey(pick)
    if (!ref) return
    move.mutate({ reference: booking.reference, body: { email, slotDate: ref.date, startTime: ref.startTime } }, { onSuccess: (r) => { onUpdate(r.data); setMoving(false); setPick('') } })
  }
  const doCancel = () => cancel.mutate({ reference: booking.reference, email }, { onSuccess: (r) => { onUpdate(r.data); setConfirming(false) } })
  return (
    <Card labelledBy="ls-booking-h">
      <h2 id="ls-booking-h"><CalendarCheck className="btn__icon" aria-hidden="true" /> {booking.propertyName}</h2>
      <Banner kind={tone} title={`${booking.statusLabel.split('.')[0]}: ${bookingWhen(booking)}`}>
        {booking.message ? <p>{booking.message}</p> : null}
        <p>About {booking.minutes} minutes, with a person from the property. Times are local to the property.</p>
      </Banner>
      <p>Reference to keep: <code>{booking.reference}</code></p>
      <p>{booking.partySize === 1 ? 'One person' : `${booking.partySize} people`}{booking.hostName ? `, with ${booking.hostName}` : ''}{booking.accessNeed ? `. Access need: ${booking.accessNeed}` : ''}.</p>
      {booking.status === 'BOOKED' && <p><CalendarButton booking={booking} /></p>}
      <p className="muted">Booked with {booking.emailMasked}. {changeNote(booking)}</p>
      {booking.reminders.length > 0 && (
        <>
          <h3>Reminders</h3>
          <ul>{booking.reminders.map((r) => <li key={r.when}>{r.when}, {r.how}</li>)}</ul>
          <p className="muted">{booking.reminderNote}</p>
        </>
      )}
      {booking.canChange && !moving && !confirming && (
        <p className="row">
          <Button icon={CalendarClock} variant="secondary" disabled={booking.reschedulesLeft === 0} onClick={() => setMoving(true)}>Change the time</Button>
          <Button icon={Ban} variant="secondary" onClick={() => setConfirming(true)}>Cancel this tour</Button>
        </p>
      )}
      {moving && (
        <div>
          {slots.isPending && <Skeleton height="6rem" />}
          {slots.isError && <Failed what="The times" retry={() => void slots.refetch()} />}
          {slots.data && (slots.data.data.slots.length === 0
            ? <Banner kind="info" title="No other times are open"><p>{offerSummary([])}</p></Banner>
            : <SlotPicker slots={slots.data.data.slots} value={pick} onChange={setPick} />)}
          {move.isError && <Banner kind="warning" title="That did not change">{<p>{failure(move.error, 'Nothing was changed. Try again.')}</p>}</Banner>}
          <p className="row">
            <Button icon={CalendarCheck} disabled={pick === '' || move.isPending} onClick={doMove}>{move.isPending ? 'Moving…' : 'Move my tour'}</Button>
            <Button icon={Ban} variant="tertiary" onClick={() => { setMoving(false); setPick('') }}>Keep the current time</Button>
          </p>
        </div>
      )}
      {confirming && (
        <div role="group" aria-label="Confirm cancelling">
          <p><strong>Cancel this tour?</strong> The place is freed for someone else. You can book again.</p>
          {cancel.isError && <Banner kind="warning" title="That did not change"><p>{failure(cancel.error, 'Nothing was changed. Try again.')}</p></Banner>}
          <p className="row">
            <Button icon={Ban} variant="danger" disabled={cancel.isPending} onClick={doCancel}>{cancel.isPending ? 'Cancelling…' : 'Yes, cancel it'}</Button>
            <Button icon={CalendarCheck} variant="secondary" onClick={() => setConfirming(false)}>No, keep it</Button>
          </p>
        </div>
      )}
      {!booking.canChange && booking.status === 'CANCELLED' && <p><LinkButton icon={CalendarPlus} to="/leasing/tour">Book another time</LinkButton></p>}
    </Card>
  )
}

/** Book a staffed tour (LSG4): pick a property, pick an offered time, leave details with consent. Nothing is sent; reminders are shown, not delivered. */
function BookForm({ onBooked }: { onBooked: (b: TourBookingData, email: string) => void }) {
  const [params] = useSearchParams()
  const props = useLeasingProperties()
  const [propertyId, setPropertyId] = useState(params.get('property') ?? '')
  const slots = useTourSlots(propertyId || null)
  const challenge = useLeadChallenge(true)
  const book = useBookTour()
  const [trap, setTrap] = useState('')
  const ask = useHelpAboutPictures()
  const { register, handleSubmit, setError, setValue, control, formState: { errors } } = useForm<TourValues>({ resolver: zodResolver(tourSchema), defaultValues: EMPTY_TOUR })
  const slot = useWatch({ control, name: 'slot' })
  const followUp = useWatch({ control, name: 'followUp' })
  const partySize = useWatch({ control, name: 'partySize' })
  const accessNeed = useWatch({ control, name: 'accessNeed' })
  const c = challenge.data?.data
  if (props.isPending) return <Skeleton height="10rem" />
  if (props.isError || !props.data) return <Failed what="The properties" retry={() => void props.refetch()} />
  const offer = slots.data?.data
  const send = (v: TourValues) => {
    const ref = splitSlotKey(v.slot)
    if (!c || !ref || !propertyId) return
    book.mutate({
      propertyId, slotDate: ref.date, startTime: ref.startTime, givenName: v.givenName, email: v.email, phone: v.phone === '' ? null : v.phone, followUp: v.followUp,
      consent: v.consent, consentVersion: c.consentVersion, challenge: c.token, website: trap, partySize: Number(v.partySize), accessNeed: v.accessNeed === '' ? null : v.accessNeed,
    }, {
      onSuccess: (r) => onBooked(r.data, v.email.trim()),
      onError: (e) => {
        for (const [field, message] of Object.entries(serverTourErrors(isApiError(e) ? e.fieldErrors : undefined))) if (field !== 'challenge' && field !== 'propertyId') setError(field as keyof TourValues, { message })
        if (isApiError(e) && e.code === 'conflict') setValue('slot', '')
        void challenge.refetch()
      },
    })
  }
  const problems = [errors.slot?.message, errors.givenName?.message, errors.email?.message, errors.phone?.message, errors.followUp?.message, errors.consent?.message].filter((x): x is string => !!x)
  const sv = book.isError ? (isApiError(book.error) ? (serverTourErrors(book.error.fieldErrors).challenge ?? (book.error.code === 'invalid' ? '' : book.error.message)) : 'That did not work and nothing was booked. Try again.') : ''
  return (
    <>
    {offer && offer.slots.length > 0 && <Picture id="leasing-slots" data={slotCalendarPicture(offer)} points={[]} onAsk={ask} />}
    <Card labelledBy="ls-tour-h">
      <h2 id="ls-tour-h"><CalendarPlus className="btn__icon" aria-hidden="true" /> Book a staffed tour</h2>
      <p className="muted">{offer?.note ?? 'A staffed tour is a visit with a person at the property. Choose a property to see its times.'}</p>
      <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" options={props.data.data.properties.map((p) => ({ value: p.id, label: p.name }))}
        onChange={(v) => { setPropertyId(v); setValue('slot', '') }} />
      {propertyId !== '' && slots.isPending && <Skeleton height="6rem" />}
      {propertyId !== '' && slots.isError && <Failed what="The times" retry={() => void slots.refetch()} />}
      {offer && (
        <>
          <p role="status" aria-live="polite">{offerSummary(offer.slots)}</p>
          {offer.slots.length === 0 && (
            <Banner kind="info" title="No staffed times to book here">
              <p>{offer.fallbackNote}</p>
              <p><LinkButton icon={ArrowRight} to={askAboutVisit(propertyId)}>Ask about a visit</LinkButton></p>
            </Banner>
          )}
        </>
      )}
      {offer && offer.slots.length > 0 && (
        <>
          <ErrorSummary title="Please fix the following" errors={[...problems, ...(sv ? [sv] : [])]} />
          <form onSubmit={(e) => void handleSubmit(send)(e)} noValidate>
            <SlotPicker slots={offer.slots} value={slot} onChange={(k) => setValue('slot', k, { shouldValidate: true })} error={errors.slot?.message} />
            <SelectField label="How many are coming?" value={partySize} options={PARTY_CHOICES} onChange={(v) => setValue('partySize', v)} />
            <SelectField label="Access need (optional)" value={accessNeed} emptyLabel="None" options={ACCESS_CHOICES} onChange={(v) => setValue('accessNeed', v)} />
            <Field label="First name" autoComplete="given-name" error={errors.givenName?.message} {...register('givenName')} />
            <Field label="Email address" inputMode="email" autoComplete="email" autoCapitalize="none" spellCheck={false} error={errors.email?.message} {...register('email')} />
            <SelectField label="How should we remind you?" value={followUp} options={FOLLOW_UPS} onChange={(v) => setValue('followUp', v as TourValues['followUp'])} />
            {followUp === 'PHONE' && <Field label="Phone number" inputMode="tel" autoComplete="tel" error={errors.phone?.message} {...register('phone')} />}
            <div aria-hidden="true" style={{ position: 'absolute', left: '-10000px', width: 1, height: 1, overflow: 'hidden' }}>
              <label>Leave this empty<input type="text" aria-label="Leave this empty" tabIndex={-1} autoComplete="off" value={trap} onChange={(e) => setTrap(e.target.value)} /></label>
            </div>
            <label className="choice"><input type="checkbox" {...register('consent')} /><span>{c?.consentText ?? 'Loading the wording…'}</span></label>
            {errors.consent?.message && <p role="alert" className="field__error">{errors.consent.message}</p>}
            <p className="muted">A simulated check keeps automated forms out. It stays quiet for a person who waits a few seconds before sending.</p>
            <Button icon={CalendarCheck} type="submit" block disabled={book.isPending || !c}>{book.isPending ? 'Booking…' : 'Book this tour'}</Button>
          </form>
        </>
      )}
    </Card>
    </>
  )
}

/** Open a booking again from its reference and the email it was made with, to move or cancel it. */
function FindForm({ onFound }: { onFound: (b: TourBookingData, email: string) => void }) {
  const find = useFindTour()
  const { register, handleSubmit, formState: { errors } } = useForm<FindValues>({ resolver: zodResolver(findSchema), defaultValues: EMPTY_FIND })
  const problems = [errors.reference?.message, errors.email?.message].filter((x): x is string => !!x)
  const sv = find.isError ? (isApiError(find.error) ? find.error.message : 'That did not work. Try again.') : ''
  return (
    <Card labelledBy="ls-find-h">
      <h2 id="ls-find-h"><Search className="btn__icon" aria-hidden="true" /> Change or cancel a booking</h2>
      <p className="muted">Enter the reference you were given and the email address you booked with. Nothing is kept on this device.</p>
      <ErrorSummary title="Please fix the following" errors={[...problems, ...(sv ? [sv] : [])]} />
      <form onSubmit={(e) => void handleSubmit((v) => find.mutate({ reference: v.reference.trim(), email: v.email.trim() }, { onSuccess: (r) => onFound(r.data, v.email.trim()) }))(e)} noValidate>
        <Field label="Reference" autoCapitalize="none" spellCheck={false} error={errors.reference?.message} {...register('reference')} />
        <Field label="Email address" inputMode="email" autoComplete="email" autoCapitalize="none" spellCheck={false} error={errors.email?.message} {...register('email')} />
        <Button icon={Search} type="submit" variant="secondary" disabled={find.isPending}>{find.isPending ? 'Looking…' : 'Find my booking'}</Button>
      </form>
    </Card>
  )
}

export function LeasingTourPage() {
  const [shown, setShown] = useState<{ booking: TourBookingData; email: string } | null>(null)
  const { app, signedIn, profile } = useConstituent()
  const tourTab = findTab(app, 'tour')
  const selfGuided = !!tourTab && pagesFor(profile, tourTab).some((p) => p.key === 'self')
  if (shown) {
    return (
      <>
        <BookingCard booking={shown.booking} email={shown.email} onUpdate={(b) => setShown({ booking: b, email: shown.email })} />
        <p><Button icon={CalendarPlus} variant="secondary" onClick={() => setShown(null)}>Back to booking</Button></p>
      </>
    )
  }
  const open = (b: TourBookingData, email: string) => setShown({ booking: b, email })
  return (
    <>
      {signedIn && (profile.code === 'verified' || profile.code === 'applicant') && <MyTours />}
      <BookForm onBooked={open} />
      <FindForm onFound={open} />
      <Banner kind="info" title="Self-guided tours">
        <p>Only some properties support a self-guided tour, and a staffed tour is always offered instead. Access is simulated and opens no door.</p>
        {selfGuided && <p><LinkButton icon={ArrowRight} to={tabRoute(app, tourTab, 'self')} variant="secondary">Check a booked tour</LinkButton></p>}
      </Banner>
    </>
  )
}
