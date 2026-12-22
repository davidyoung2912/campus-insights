import type { TourBookingData } from '../../../shared/api/types'

/** A booked tour as a calendar file (LSG9), built on the device from what is on screen. The time is property-local with no zone, so it is written as a floating time. */
export function tourCalendar(b: Pick<TourBookingData, 'reference' | 'propertyName' | 'slotDate' | 'startTime' | 'minutes' | 'hostName'>): string {
  const pad = (n: number) => String(n).padStart(2, '0')
  const [y = 0, m = 1, d = 1] = b.slotDate.split('-').map(Number)
  const [h = 0, min = 0] = b.startTime.split(':').map(Number)
  const stamp = (t: Date) => `${t.getUTCFullYear()}${pad(t.getUTCMonth() + 1)}${pad(t.getUTCDate())}T${pad(t.getUTCHours())}${pad(t.getUTCMinutes())}00`
  const start = new Date(Date.UTC(y, m - 1, d, h, min))
  const end = new Date(start.getTime() + b.minutes * 60_000)
  const esc = (s: string) => s.replace(/\\/g, '\\\\').replace(/([,;])/g, '\\$1').replace(/\r?\n/g, '\\n')
  return [
    'BEGIN:VCALENDAR', 'VERSION:2.0', 'PRODID:-//Campus Leasing demonstration//EN', 'BEGIN:VEVENT',
    `UID:${b.reference}@campus-leasing.demo`, `DTSTAMP:${stamp(start)}Z`, `DTSTART:${stamp(start)}`, `DTEND:${stamp(end)}`,
    `SUMMARY:${esc(`Tour of ${b.propertyName}`)}`,
    `DESCRIPTION:${esc(`Staffed tour${b.hostName ? ` with ${b.hostName}` : ''}. Demonstration booking; nothing was sent.`)}`,
    'END:VEVENT', 'END:VCALENDAR', '',
  ].join('\r\n')
}
