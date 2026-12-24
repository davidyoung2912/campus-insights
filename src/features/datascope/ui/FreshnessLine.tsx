import type { DataScopeResult } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'

/** When the data was loaded and whether it can be relied on; a warning only where the feed is not current. */
export function FreshnessLine({ freshness }: { freshness?: DataScopeResult['freshness'] }) {
  if (!freshness) return null
  return freshness.status === 'CURRENT' || freshness.status === 'NOT_RECORDED'
    ? <p className="muted">{freshness.note}</p>
    : <Banner kind="warning" title="Check this data before relying on it"><p>{freshness.note}</p></Banner>
}
