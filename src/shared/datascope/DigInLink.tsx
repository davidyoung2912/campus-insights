import { Link } from 'react-router'
import { Compass } from '../ui/icons'
import type { DigPlace } from './digIn'
import { useDigIn } from './useDigIn'

/** A "Dig in" link beside a figure, or nothing where DataScope does not hold it. Render it only inside a signed-in workspace. */
export function DigInLink({ metricCode, place, about, className }: { metricCode: string; place: DigPlace; about: string; className?: string }) {
  const to = useDigIn()(metricCode, place)
  if (!to) return null
  return (
    <Link className={className} to={to}>
      <Compass aria-hidden="true" focusable="false" className="btn__icon" />Dig in<span className="visually-hidden"> to {about}</span>
    </Link>
  )
}
