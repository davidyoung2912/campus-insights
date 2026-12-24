import { useEffect, useState } from 'react'

const TIME = new Intl.DateTimeFormat(undefined, { hour: 'numeric', minute: '2-digit', second: '2-digit' })
const DATE = new Intl.DateTimeFormat(undefined, { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' })
/** mm/dd/yyyy, for the widths where the worded date would crowd the bar's buttons. */
const SHORT_DATE = new Intl.DateTimeFormat('en-US', { month: '2-digit', day: '2-digit', year: 'numeric' })

/**
 * The device's own date and time, ticking each second. The date has its own span so a stylesheet can show the time alone (tablet). Hidden from assistive technology:
 * a clock that announces every second would drown the page, and the time is a courtesy, not information the page depends on.
 */
export function LiveClock({ className }: { className?: string }) {
  const [now, setNow] = useState(() => new Date())
  useEffect(() => {
    const id = window.setInterval(() => setNow(new Date()), 1000)
    return () => window.clearInterval(id)
  }, [])
  return (
    <time className={className} dateTime={now.toISOString()} aria-hidden="true">
      <span className="clock__date">{DATE.format(now)}</span><span className="clock__date-short">{SHORT_DATE.format(now)}</span> <span className="clock__time">{TIME.format(now)}</span>
    </time>
  )
}
