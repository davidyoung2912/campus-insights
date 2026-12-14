import { Link } from 'react-router'
import { TriangleAlert } from '../ui/icons'
import { chipFinding } from './chipModel'
import { useMyOpenFindings } from './useFindings'

/**
 * "Mycroft found this": a small link on a card or page that has a live finding addressed to the person for that property (and, when given, that monitor). It shows nothing when there is none,
 * and nothing to someone who may not read findings, so a page never promises what the person cannot open.
 */
export function FoundByMycroft({ propertyId, ruleCode }: { propertyId?: string; ruleCode?: string }) {
  const found = useMyOpenFindings().data?.data.items
  const hit = chipFinding(found ?? [], propertyId, ruleCode)
  if (!hit) return null
  return (
    <Link className="chip no-print" to={`/findings/${hit.finding.id}`}>
      <TriangleAlert aria-hidden="true" focusable="false" className="btn__icon" />
      Mycroft Found This<span className="visually-hidden">: {hit.finding.title}{hit.more > 0 ? ` and ${hit.more} more` : ''}</span>
    </Link>
  )
}
