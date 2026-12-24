import { Link } from 'react-router'
import { Telescope } from '../ui/icons'
import type { DigPlace } from './digIn'
import { useDigIn } from './useDigIn'

/** A "Break Down" link beside a figure, or nothing where DataScope does not hold it. Render it only inside a signed-in workspace. */
export function DigInLink({ metricCode, place, about, className }: { metricCode: string; place: DigPlace; about: string; className?: string }) {
  const to = useDigIn()(metricCode, place)
  if (!to) return null
  return (
    <Link className={className ? `chip chip--dig ${className}` : 'chip chip--dig'} to={to}>
      <Telescope aria-hidden="true" focusable="false" className="btn__icon" />Break Down<span className="visually-hidden"> {about}</span>
    </Link>
  )
}
