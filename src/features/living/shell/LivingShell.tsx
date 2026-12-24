import { useRef } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { useQueryClient } from '@tanstack/react-query'
import { authProvider } from '../../../shared/auth/instance'
import { useRouteFocus } from '../../../shared/hooks/useRouteFocus'
import { HelperButton, HelperHost } from '../../../shared/helper/HelperButtons'
import { ToolsButton, ToolsHost } from '../../../shared/tools/ToolsButtons'
import { useToolsSlot } from '../../../shared/tools/toolsSlot'
import { HelpAskContext } from '../../../shared/helper/helpAsk'
import { PRODUCTS } from '../../../shared/product/product'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Bell, CircleUser, LogOut, RotateCcw } from '../../../shared/ui/icons'
import { LiveClock } from '../../../shared/ui/LiveClock'
import { Logo } from '../../../shared/ui/Logo'
import { OfflineNote } from '../../../shared/ui/OfflineNote'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { UpdateBanner } from '../../../shared/ui/UpdateBanner'
import { activeTab, areaAttribute, areaOf, FALLBACK_LIVING_TABS, findPage, HOME_ROUTE } from '../domain/livingNav'
import { bellLabel, countBadge, waitingLine } from '../domain/touchpointView'
import { useTouchpointSummary } from '../hooks/useTouchpoints'
import { useLiving } from '../hooks/livingContext'
import { livingHelp } from '../domain/livingHelpTopics'
import { SearchAndHelp } from '../../../shared/helper/SearchAndHelp'
import { LivingRecordSearch } from '../ui/LivingRecordSearch'
import { livingTabIcon } from './livingIcons'
import { AppRailCard } from '../../../shared/rail/AppRailCard'
const living = PRODUCTS.living

/**
 * The Campus Living frame: skip link, top bar (the mark, Help, Me), the tabs for the resident's current lease phase (a bottom bar on a phone, a left rail from 1024px
 * with the active tab's pages indented under it), and the page. The tabs come from the server, so a tab the phase does not have does not exist. It makes no Campus Insights
 * call: no workspace, context bar, notices or alerts (a resident account cannot reach them).
 */
export function LivingShell() {
  const { me, status, refetch } = useLiving()
  const { pathname } = useLocation()
  const queryClient = useQueryClient()
  const main = useRef<HTMLElement>(null)
  const announce = useRouteFocus(main, living.name)
  const tools = useToolsSlot()
  const summary = useTouchpointSummary().data
  const badge = countBadge(summary?.unseen ?? 0)
  const tabs = me?.tabs ?? FALLBACK_LIVING_TABS
  const tab = activeTab(pathname, tabs)
  const found = findPage(pathname, tabs)?.page
  const pageKey = found?.key
  const help = livingHelp({ tabs: [...tabs] }, pathname, pageKey)
  const navigate = useNavigate()
  const signOut = async () => { await authProvider.signOut(); queryClient.clear(); void navigate('/living/sign-in') }

  return (
    <div className="shell living-shell" data-area={areaAttribute(tab)} style={{ ['--tab-count' as string]: tabs.length }}>
      <a className="skip-link" href="#main">Skip to main content</a>
      <div className="shell__top">
        <header className="topbar">
          <div className="topbar__brand"><Link to={living.aboutPath} aria-label={`About ${living.name}`}><Logo className="topbar__logo" size={40} decorative small product="living" /></Link> <Link className="brand__text" to={HOME_ROUTE}>{living.name}</Link></div>
          <LiveClock className="topbar__clock" />
          <div className="topbar__actions">
            <HelperButton slot={tools} />
            <ToolsButton slot={tools} />
            <Link className="topbar__btn" to="/living/updates" aria-label={bellLabel(summary?.unseen ?? 0, summary?.needsYou ?? 0)}>
              <Bell aria-hidden="true" />
              {badge && <span className="topbar__count" aria-hidden="true">{badge}</span>}
            </Link>
            <SearchAndHelp appName={living.name} aboutPath={living.aboutPath} help={help} More={LivingRecordSearch} />
            <Link className="topbar__btn" to="/living/me" aria-label="Me: profile and settings"><CircleUser aria-hidden="true" /></Link>
            <button type="button" className="topbar__btn" aria-label="Sign out" title="Sign out" onClick={() => void signOut()}><LogOut aria-hidden="true" /></button>
          </div>
        </header>
      </div>
      <nav className="tabs" aria-label="Main">
        <div className="tabs__brand"><Link to={living.aboutPath} aria-label={`About ${living.name}`}><Logo className="tabs__logo" size={48} decorative small product="living" /></Link> <Link className="brand__text" to={HOME_ROUTE}>{living.name}</Link></div>
        {tabs.map((t) => {
          const Icon = livingTabIcon(t.key)
          const area = areaOf(t)
          return (
            <div className="tabs__group" key={t.key}>
              <NavLink to={t.route} end={t.route === HOME_ROUTE} className="tabs__item" data-area={area === 'blue' ? undefined : area}>
                <Icon aria-hidden="true" />
                <span>{t.label}</span>
              </NavLink>
              {tab?.key === t.key && t.pages.length > 1 && (
                <ul className="tabs__sub" aria-label={`${t.label} pages`} data-area={area === 'blue' ? undefined : area}>
                  {t.pages.map((p) => <li key={p.key}><NavLink to={p.route} end className="tabs__sub-link">{p.label}</NavLink></li>)}
                </ul>
              )}
            </div>
          )
        })}
        <AppRailCard
          scope="living"
          entry={found ? { key: found.key, title: found.key === tab?.pages[0]?.key ? tab.label : found.label, path: pathname } : null}
          allowed={new Set(tabs.flatMap((t) => t.pages.map((p) => p.key)))}
          waiting={summary && summary.needsYou > 0 ? { text: waitingLine(summary.needsYou), to: '/living/updates' } : undefined}
        />
      </nav>
      <main id="main" ref={main} tabIndex={-1} className="shell__main">
        <div className="shell__notes">
          <OfflineNote />
          <UpdateBanner />
          {status === 'error' && !me && (
            <Banner kind="warning" title="Your home could not load" action={<><Button icon={RotateCcw} variant="secondary" onClick={refetch}>Try again</Button> <Button icon={LogOut} variant="secondary" onClick={() => void signOut()}>Sign out</Button></>}>
              Only Home and Me are shown until it loads. Nothing was changed.
            </Banner>
          )}
        </div>
        {me || status === 'error' ? <HelpAskContext value={tools.openHelp}><Outlet /></HelpAskContext> : <PageLoading />}
      </main>
      <ToolsHost slot={tools} />
      <div className="visually-hidden" role="status" aria-live="polite">{announce}</div>
      <HelperHost slot={tools} appName={living.name} help={help} />
    </div>
  )
}
