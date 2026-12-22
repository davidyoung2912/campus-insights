import { Link } from 'react-router'
import type { ExceptionSummary } from '../../../shared/api/types'
import { formatAge, formatValue, isNumber } from '../../../shared/widgets/logic/format'
import { LevelBadge, StatusBadge } from './WorkParts'

export function ExceptionRow({ e, now }: { e: ExceptionSummary; now: number }) {
  return (
    <li className="item">
      <p className="item__title"><Link to={`/work/exceptions/${e.exceptionId}`}>{e.title}</Link></p>
      <p className="item__meta">
        <LevelBadge code={e.severityCode} />
        <StatusBadge code={e.statusCode} />
        {e.propertyName && <span>{e.propertyName}</span>}
        {e.ownerName ? <span>Owner: {e.ownerName}</span> : (e.statusCode === 'OPEN' || e.statusCode === 'IN_PROGRESS') && <span className="badge badge--watch">No owner</span>}
        {e.detectedAtUtc && <span className="muted">Found {formatAge(e.detectedAtUtc, now)}</span>}
        {isNumber(e.estimatedExposure) && <span>Exposure {formatValue(e.estimatedExposure, 'CURRENCY')}</span>}
      </p>
    </li>
  )
}
