import { useQuery } from '@tanstack/react-query'
import { Link, useLocation } from 'react-router'
import { getActionSummary } from '../../shared/api/endpoints'
import { queryKeys } from '../../shared/api/queryKeys'
import { sinceLine } from '../../shared/since/sinceModel'
import { useSince } from '../../shared/since/useSince'
import type { WinstonPageData } from '../../shared/api/types'
import { ArrowRight, Bell, ListChecks } from '../../shared/ui/icons'
import { useWorkspace } from '../../shared/workspace/useWorkspace'
import { railActionsLine, railStorageKey } from '../../shared/rail/railCard'
import { RailFrame } from '../../shared/rail/RailFrame'
import { RailPages } from '../../shared/rail/RailPages'
import { useRailPages } from '../../shared/rail/useRailPages'
import { relatedRows } from '../routes/relatedPages'
import { RailDefinitions } from './RailDefinitions'

/** The card under the left rail (wide screens only, by CSS): the open actions for the selected scope and what is new since the last visit, the definitions of the figures on screen, pin the current page and jump back to pinned and recent ones, kept on this device, and go on to related pages. */
export function RailCard({ page, pages, showActions }: { page: WinstonPageData | undefined; pages: readonly WinstonPageData[]; showActions: boolean }) {
  const { owner, usesContext, selection } = useWorkspace()
  const { pathname } = useLocation()
  const scope = { regionId: selection?.regionId, propertyId: selection?.propertyId }
  // Under the work key, so any change to an action refreshes the count.
  const counts = useQuery({
    queryKey: queryKeys.work(owner, 'action-summary', { regionId: scope.regionId ?? '', propertyId: scope.propertyId ?? '' }),
    queryFn: ({ signal }) => getActionSummary(scope, signal),
    enabled: showActions && usesContext && selection !== null,
  }).data?.data
  const entry = page ? { key: page.key, title: page.title, path: pathname } : null
  const recent = useRailPages(railStorageKey(owner.userId ?? '', owner.persona ?? ''), entry, new Set(pages.map((p) => p.key)))

  const since = useSince()
  // Home has the full list, so the line is left off there.
  const sinceWords = since.since && since.data && pathname !== '/' ? sinceLine(since.data) : null

  const related = relatedRows(page?.key ?? null, pages, new Set(recent.rows.map((r) => r.key)))
  if (recent.empty && !sinceWords && !(showActions && counts)) return null
  return (
    <RailFrame>
      {((showActions && counts) || sinceWords) && (
        <div className="rail-card__group">
          {showActions && counts && (
            <Link className="rail-card__link" to="/work?tab=actions&view=property">
              <ListChecks aria-hidden="true" />
              <span>{railActionsLine(counts.open, counts.overdue)}</span>
            </Link>
          )}
          {sinceWords && (
            <Link className="rail-card__link" to="/">
              <Bell aria-hidden="true" />
              <span>Since your last visit: {sinceWords}</span>
            </Link>
          )}
        </div>
      )}
      <RailPages pages={recent} />
      {usesContext && <RailDefinitions />}
      {related.length > 0 && (
        <div className="rail-card__group">
          <ul className="rail-card__list" aria-label="Related">
            {related.map((r) => (
              <li key={r.key}>
                <Link className="rail-card__link" to={r.path}>
                  <ArrowRight aria-hidden="true" />
                  <span>{r.title}</span>
                </Link>
              </li>
            ))}
          </ul>
        </div>
      )}
    </RailFrame>
  )
}
