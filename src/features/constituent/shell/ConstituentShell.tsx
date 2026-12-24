import { useRef } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { useRouteFocus } from '../../../shared/hooks/useRouteFocus'
import { HelperButton, HelperHost } from '../../../shared/helper/HelperButtons'
import { ToolsButton, ToolsHost } from '../../../shared/tools/ToolsButtons'
import { useToolsSlot } from '../../../shared/tools/toolsSlot'
import { HelpAskContext } from '../../../shared/helper/helpAsk'
import { PRODUCTS } from '../../../shared/product/product'
import { CircleUser, LogOut } from '../../../shared/ui/icons'
import { LiveClock } from '../../../shared/ui/LiveClock'
import { Logo } from '../../../shared/ui/Logo'
import { OfflineNote } from '../../../shared/ui/OfflineNote'
import { UpdateBanner } from '../../../shared/ui/UpdateBanner'
import { appBase, pageForPath, tabForPath, tabRoute, tabsFor, pagesFor } from '../domain/apps'
import { constituentHelp } from '../domain/helpTopics'
import { SearchAndHelp } from '../../../shared/helper/SearchAndHelp'
import { useConstituent } from '../hooks/constituentContext'
import { choosePersona, previewKey } from '../../../shared/constituent/personaChoice'
import { authProvider } from '../../../shared/auth/instance'
import { constituentTabIcon } from './constituentIcons'
import { AppRailCard } from '../../../shared/rail/AppRailCard'

/**
 * The frame of one of the four new apps, copied from the Campus Living frame: skip link, top bar (the mark, Me, Sign out), the tabs the relationship reaches (a bottom
 * bar on a phone, a left rail from 1024px) and the page. The preview strip says plainly that the pages are placeholders.
 */
export function ConstituentShell() {
  const { app, profile, signedIn, preview } = useConstituent()
  const queryClient = useQueryClient()
  const product = PRODUCTS[app.id]
  const { pathname } = useLocation()
  const navigate = useNavigate()
  const main = useRef<HTMLElement>(null)
  const announce = useRouteFocus(main, product.name)
  const tools = useToolsSlot()
  const tabs = tabsFor(app, profile)
  const tab = tabForPath(app, pathname)
  const page = pageForPath(app, profile, pathname)
  const help = constituentHelp(app, profile, pathname, product.name)
  const leave = async () => {
    if (signedIn) { await authProvider.signOut(); queryClient.clear() }
    if (preview) choosePersona(app.base ? previewKey(app.id) : app.id, null)
    void navigate(signedIn || preview ? product.signInPath : '/')
  }
  return (
    <div className="shell living-shell" data-area={tab && tab.area !== 'blue' ? tab.area : undefined} style={{ ['--tab-count' as string]: tabs.length }}>
      <a className="skip-link" href="#main">Skip to main content</a>
      <div className="shell__top">
        <header className="topbar">
          <div className="topbar__brand"><Link to={product.aboutPath} aria-label={`About ${product.name}`}><Logo className="topbar__logo" size={40} decorative small product={app.id} /></Link> <Link className="brand__text" to={appBase(app)}>{product.name}</Link></div>
          <LiveClock className="topbar__clock" />
          <div className="topbar__actions">
            <HelperButton slot={tools} />
            <ToolsButton slot={tools} />
            <SearchAndHelp appName={product.name} aboutPath={product.aboutPath} help={help} />
            <Link className="topbar__btn" to={`${appBase(app)}/me`} aria-label="Me: profile and settings"><CircleUser aria-hidden="true" /></Link>
            <button type="button" className="topbar__btn" aria-label={signedIn || preview ? 'Sign out' : 'Leave'} title={signedIn || preview ? 'Sign out' : 'Leave'} onClick={() => void leave()}><LogOut aria-hidden="true" /></button>
          </div>
        </header>
      </div>
      <nav className="tabs" aria-label="Main">
        <div className="tabs__brand"><Link to={product.aboutPath} aria-label={`About ${product.name}`}><Logo className="tabs__logo" size={48} decorative small product={app.id} /></Link> <Link className="brand__text" to={appBase(app)}>{product.name}</Link></div>
        {tabs.map((t) => {
          const Icon = constituentTabIcon(app.id, t.key)
          return (
            <div className="tabs__group" key={t.key}>
              <NavLink to={tabRoute(app, t)} end={t.key === 'home'} className="tabs__item" data-area={t.area === 'blue' ? undefined : t.area}>
                <Icon aria-hidden="true" />
                <span>{t.label}</span>
              </NavLink>
            </div>
          )
        })}
        <AppRailCard
          scope={`${app.id}:${profile.code}`}
          entry={page ? { ...page, path: pathname } : null}
          allowed={new Set(tabs.flatMap((t) => pagesFor(profile, t).map((p) => `${t.key}/${p.key}`)))}
        />
      </nav>
      <main id="main" ref={main} tabIndex={-1} className="shell__main">
        <div className="shell__notes">
          <OfflineNote />
          <UpdateBanner />
        </div>
        <HelpAskContext value={tools.openHelp}><Outlet /></HelpAskContext>
      </main>
      <ToolsHost slot={tools} />
      <HelperHost slot={tools} appName={product.name} help={help} />
      <div className="visually-hidden" role="status" aria-live="polite">{announce}</div>
    </div>
  )
}
