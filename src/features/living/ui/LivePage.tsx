import { KEEP_SUBNAV } from '../../../shared/hooks/scrollMemory'
import type { ReactNode } from 'react'
import { titleCase } from '../../../shared/ui/titleCase'
import { Link } from 'react-router'
import type { LivingPageData, LivingTabData } from '../../../shared/api/types'
import { CalendarClock, CircleCheck, Eye } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { livingTabIcon } from '../shell/livingIcons'

const SUB_ICON = { LIVE: CircleCheck, PREVIEW: Eye, PLANNED: CalendarClock } as const

/** The row of a tab's pages under the header (phone and tablet). From 1024px the left rail shows the same pages, so this row is hidden by CSS. */
export function SubNav({ tab, current }: { tab: LivingTabData; current: string }) {
  if (tab.pages.length < 2) return null
  return (
    <nav aria-label={`${tab.label} pages`} className="subnav living-subnav">
      {tab.pages.map((p) => {
        const Icon = SUB_ICON[p.availability as keyof typeof SUB_ICON] ?? CalendarClock
        return <Link key={p.key} to={p.route} replace state={KEEP_SUBNAV} aria-current={p.route === current ? 'page' : undefined} className="subnav__link"><Icon aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(p.label)}</Link>
      })}
    </nav>
  )
}

/** The frame of a working phase page: header, the tab's page row, then the content. */
export function LivePage({ tab, page, subtext, children }: { tab: LivingTabData; page: LivingPageData; subtext: string; children: ReactNode }) {
  const landing = page.route === tab.route
  return (
    <>
      <PageHeader title={landing ? tab.label : page.label} subtext={subtext} icon={livingTabIcon(tab.key)} back={!landing} />
      <div className="page">
        <SubNav tab={tab} current={page.route} />
        {children}
      </div>
    </>
  )
}

export interface LiveProps { tab: LivingTabData; page: LivingPageData }
