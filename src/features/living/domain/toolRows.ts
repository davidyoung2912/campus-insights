import type { AmenityBookingData, ChargeLineData, EventData, PackageData, TouchpointItemData } from '../../../shared/api/types'
import type { ColumnInput, Row } from '../../../shared/widgets/logic/table'
import { CHARGE_LABELS } from './daily'

/** The resident's lists the tools drawer may work on. Only what the page shows; never a pickup, pass or check-in code, a shelf or another person's name. Framework-free. */
const col = (key: string, label: string, dataType: ColumnInput['dataType'] = 'TEXT'): ColumnInput => ({ key, label, dataType })

export const CHARGE_COLUMNS: readonly ColumnInput[] = [col('charge', 'Charge'), col('dueDate', 'Due', 'DATE'), col('open', 'Open', 'CURRENCY'), col('status', 'State')]
export const chargeRows = (lines: readonly ChargeLineData[]): Row[] =>
  lines.filter((l) => l.open > 0).map((l) => ({ charge: l.label, dueDate: l.dueDate, open: l.open, status: CHARGE_LABELS[l.status] ?? l.status }))

export const PARCEL_COLUMNS: readonly ColumnInput[] = [col('parcel', 'Parcel'), col('received', 'Arrived', 'DATE'), col('days', 'Days waiting', 'NUMBER')]
export const parcelRows = (items: readonly PackageData[]): Row[] => items.filter((p) => !p.pickedUp).map((p) => ({ parcel: p.carrier, received: p.received, days: p.daysWaiting }))

export const BOOKING_COLUMNS: readonly ColumnInput[] = [col('booking', 'Booking'), col('date', 'Date', 'DATE')]
export const bookingRows = (items: readonly AmenityBookingData[]): Row[] => items.map((b) => ({ booking: b.amenityLabel, date: b.date }))

export const EVENT_COLUMNS: readonly ColumnInput[] = [col('event', 'Event'), col('date', 'Date', 'DATE'), col('place', 'Place')]
export const eventRows = (items: readonly EventData[]): Row[] => items.filter((e) => e.status !== 'PAST').map((e) => ({ event: e.title, date: e.date, place: e.place }))

export const UPDATE_COLUMNS: readonly ColumnInput[] = [col('update', 'Update'), col('issued', 'Issued', 'DATE'), col('dueDate', 'Due', 'DATE')]
export const updateRows = (items: readonly TouchpointItemData[]): Row[] => items.map((u) => ({ update: u.title, issued: u.issuedOn, dueDate: u.dueOn ?? null }))
