import { Link } from 'react-router'
import { KEEP_SUBNAV } from '../../../shared/hooks/scrollMemory'
import { CalendarClock } from '../../../shared/ui/icons'
import { titleCase } from '../../../shared/ui/titleCase'
import { tabRoute, type AppDef, type PageDef, type TabDef } from '../domain/apps'

/** The row of a tab's pages, shown when it has more than one the person may open. */
export function SubNav({ app, tab, pages, current }: { app: AppDef; tab: TabDef; pages: readonly PageDef[]; current: string }) {
  if (pages.length < 2) return null
  return (
    <nav aria-label={`${tab.label} pages`} className="subnav">
      {pages.map((p) => (
        <Link key={p.key} to={tabRoute(app, tab, p.key)} replace state={KEEP_SUBNAV} aria-current={p.key === current ? 'page' : undefined} className="subnav__link">
          <CalendarClock aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(p.label)}
        </Link>
      ))}
    </nav>
  )
}
