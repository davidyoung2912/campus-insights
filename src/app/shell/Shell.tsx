import { Suspense, lazy, useCallback, useEffect, useRef, useState, useMemo } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigationType } from 'react-router'
import { useWorkspace } from '../../shared/workspace/useWorkspace'
import { useLatest } from '../../shared/hooks/useLatest'
import { useWinstonPages } from '../../features/assistant/hooks/useAssistant'
import { pageFor } from '../../shared/pages/pageFor'
import { AskWinstonContext, type AskRequest } from '../../shared/winston/askContext'
import { useWide } from '../../shared/hooks/useWide'
import { createToolMemory } from '../../shared/tools/toolMemory'
import { OpenToolContext } from '../../shared/tools/openToolContext'
import { isToolsShortcut, visiblePanel, type RightPanel } from '../routes/rightPanel'
import { sessionStore } from '../../shared/data/deviceStorage'
import { Banner } from '../../shared/ui/Banner'
import { Button } from '../../shared/ui/Button'
import { ContextBar } from '../../shared/ui/ContextBar'
import { HelpSheet } from '../../shared/ui/HelpSheet'
import { Bell, CircleHelp, CircleUser, Compass, PencilRuler, Search, RotateCcw } from '../../shared/ui/icons'
import { useUnreadCount } from '../../shared/notifications/useNotifications'
import { unreadBadge } from '../../shared/notifications/notificationLink'
import { Logo } from '../../shared/ui/Logo'
import { OfflineNote } from '../../shared/ui/OfflineNote'
import { ServiceNotices } from '../../shared/ui/ServiceNotices'
import { DemoDateNote } from '../../shared/demo/DemoDateNote'
import { UpdateBanner } from '../../shared/ui/UpdateBanner'
import { APP_NAME, FALLBACK_TABS, areaAttribute, pageTitle, tabFor, tabsFromNavigation } from '../routes/tabs'
import { canReach, rememberScroll, scrollTarget, staysOnPage } from '../routes/scrollMemory'
import { TAB_ICONS } from './icons'
import { CommandBar } from './CommandBar'
import { isCommandShortcut } from '../routes/commandBar'
import { OPEN_WINSTON_EVENT } from '../../shared/winston/openWinston'
import { useRecordTrail } from '../../shared/winston/useRecordTrail'

const WinstonSheet = lazy(() => import('../../features/assistant/ui/WinstonSheet'))
const ToolDrawer = lazy(() => import('../../features/tools/ui/ToolDrawer'))

/**
 * The app frame: skip link, sticky top bar, context bar, notes, the page (which takes focus on each route change), and the tabs.
 * Tabs come from the workspace navigation, so a tab the persona does not have does not exist for them. Phone: bottom tab bar; from 1024px: left rail.
 */
export function Shell() {
  const { workspace, roles, activePersona, setPersona, status, refetch, user } = useWorkspace()
  const location = useLocation()
  const unread = useUnreadCount()
  const navType = useNavigationType()
  const main = useRef<HTMLElement>(null)
  const shownPath = useRef<string | null>(null)
  const [announce, setAnnounce] = useState('')
  const [help, setHelp] = useState(false)
  const [commands, setCommands] = useState(false)
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      // Not over an open dialog: two modals would fight for the focus.
      if (!isCommandShortcut(e) || document.querySelector('[aria-modal="true"]')) return
      e.preventDefault()
      setCommands(true)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])
  // One right-hand slot for Tools and Winston (see rightPanel.ts for what follows the person from page to page).
  const [panel, setPanel] = useState<RightPanel | null>(null)
  const shown = visiblePanel(panel, location.key, useWide())
  // What the tools remember lives only as long as this persona's session.
  const [toolMemory, setToolMemory] = useState(() => createToolMemory(activePersona))
  if (toolMemory.owner !== activePersona) setToolMemory(createToolMemory(activePersona))
  // Every signed-in person gets page help; whether they may also ask questions comes from the server (`canAsk`).
  const winstonPages = useWinstonPages(!!user)
  const winstonPage = pageFor(location.pathname, winstonPages.data?.data.pages ?? [])
  useRecordTrail(winstonPage ?? null, winstonPages.data?.data.destinations ?? [], !!user)
  const showWinston = !!winstonPage && winstonPage.key !== 'assistant'
  const canAsk = winstonPages.data?.data.canAsk ?? false
  // An "Ask Winston" button on the page opens the sheet (or reuses the docked one) with its question.
  const [asked, setAsked] = useState<(AskRequest & { n: number; at: string }) | null>(null)
  const pageKey = location.key
  const askWinston = useMemo(() => (canAsk && showWinston ? (r: AskRequest) => { setAsked((last) => ({ ...r, n: (last?.n ?? 0) + 1, at: pageKey })); setPanel({ kind: 'winston', at: pageKey }) } : null), [canAsk, showWinston, pageKey])
  // A page's "Back to Winston" (shared/winston/openWinston) reopens the sheet on the page the person is now on.
  useEffect(() => {
    if (!showWinston) return
    const open = () => setPanel({ kind: 'winston', at: location.key })
    window.addEventListener(OPEN_WINSTON_EVENT, open)
    return () => window.removeEventListener(OPEN_WINSTON_EVENT, open)
  }, [showWinston, location.key])
  const toolsOpen = shown === 'tools'
  // Leaving Winston forgets the question a page button handed it, so coming back does not ask it again.
  const toggleTools = () => { setAsked(null); setPanel(toolsOpen ? null : { kind: 'tools', at: location.key }) }
  const shortcut = useLatest(toggleTools)
  // A quick task on a page opens the drawer on its tool. A drawer already open is drawn afresh, so it reads the choice.
  const [toolAsked, setToolAsked] = useState(0)
  const openTool = useCallback((code: string) => {
    toolMemory.set('open', code)
    setToolAsked((n) => n + 1)
    setAsked(null)
    setPanel({ kind: 'tools', at: pageKey })
  }, [toolMemory, pageKey])
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      const typing = e.target instanceof HTMLElement && (e.target.isContentEditable || e.target.matches('input, textarea, select'))
      // A dialog on screen has the keyboard; the shortcut does not open a second thing behind or over it.
      if (!isToolsShortcut(e, typing) || document.querySelector('[aria-modal="true"]')) return
      e.preventDefault()
      shortcut()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [shortcut])

  const tabs = workspace ? tabsFromNavigation(workspace.navigation) : FALLBACK_TABS
  const area = areaAttribute(tabFor(location.pathname, tabs))

  // On each route change: move focus to the page, name it for screen readers and the browser tab, and restore or reset the scroll position.
  useEffect(() => {
    const store = sessionStore()
    if (staysOnPage(shownPath.current, location.pathname, navType)) {
      rememberScroll(store, location.key, window.scrollY)
      return
    }
    const y = scrollTarget(store, location.key, navType)
    const frame = requestAnimationFrame(() => {
      shownPath.current = location.pathname
      main.current?.focus({ preventScroll: true })
      const heading = main.current?.querySelector('h1')?.textContent?.trim()
      document.title = pageTitle(heading)
      setAnnounce(heading ? `${heading} page` : '')
      // A list that is still loading may not be tall enough yet; Back then opens as far down as it can.
      window.scrollTo(0, canReach(y, document.documentElement.scrollHeight, window.innerHeight) ? y : Math.max(0, document.documentElement.scrollHeight - window.innerHeight))
    })
    return () => cancelAnimationFrame(frame)
  }, [location.key, location.pathname, navType])

  useEffect(() => {
    const store = sessionStore()
    let timer = 0
    const onScroll = () => { window.clearTimeout(timer); timer = window.setTimeout(() => rememberScroll(store, location.key, window.scrollY), 150) }
    window.addEventListener('scroll', onScroll, { passive: true })
    return () => { window.removeEventListener('scroll', onScroll); window.clearTimeout(timer); rememberScroll(store, location.key, window.scrollY) }
  }, [location.key])

  return (
    <AskWinstonContext value={askWinston}>
    <OpenToolContext value={openTool}>
    <div className="shell" data-area={area} style={{ ['--tab-count' as string]: tabs.length }}>
      <a className="skip-link" href="#main">Skip to main content</a>
      <div className="shell__top">
        <header className="topbar">
          <div className="topbar__brand"><Link to="/about" aria-label="About Campus Insights"><Logo className="topbar__logo" size={40} decorative small /></Link> <Link className="brand__text" to="/">{APP_NAME}</Link></div>
          <div className="topbar__actions">
            {roles.length > 1 && (
              <select className="topbar__persona" aria-label="Persona" value={activePersona ?? ''} onChange={(e) => setPersona(e.target.value)}>
                {roles.map((r) => <option key={r.roleId} value={r.personaCode ?? r.roleCode}>{r.roleName}</option>)}
              </select>
            )}
            {showWinston && <button type="button" className="topbar__btn topbar__btn--text topbar__btn--compact" aria-label="Winston" aria-haspopup="dialog" onClick={() => { setAsked(null); setPanel({ kind: 'winston', at: location.key }) }}><Compass aria-hidden="true" /> <span>Winston</span></button>}
            <button type="button" className="topbar__btn topbar__btn--text topbar__btn--tools" aria-label="Tools" aria-expanded={toolsOpen} aria-keyshortcuts="Alt+T" onClick={toggleTools}><PencilRuler aria-hidden="true" /> <span>Tools</span></button>
            <Link className="topbar__btn" to="/alerts" aria-label={unread > 0 ? `Alerts: ${unread} unread` : 'Alerts'}>
              <Bell aria-hidden="true" />
              {unreadBadge(unread) && <span className="topbar__count" aria-hidden="true">{unreadBadge(unread)}</span>}
            </Link>
            <Link className="topbar__btn" to="/search" aria-label="Search"><Search aria-hidden="true" /></Link>
            <button type="button" className="topbar__btn topbar__btn--text topbar__btn--compact" aria-label="Help" aria-haspopup="dialog" onClick={() => setHelp(true)}><CircleHelp aria-hidden="true" /> <span>Help</span></button>
            <Link className="topbar__btn" to="/me" aria-label="Me: profile and settings"><CircleUser aria-hidden="true" /></Link>
          </div>
        </header>
        <ContextBar />
      </div>
      <nav className="tabs" aria-label="Main">
        <div className="tabs__brand"><Link to="/about" aria-label="About Campus Insights"><Logo className="tabs__logo" size={48} decorative small /></Link> <Link className="brand__text" to="/">{APP_NAME}</Link></div>
        {tabs.map((t) => {
          const Icon = TAB_ICONS[t.icon]
          return (
            <NavLink key={t.key} to={t.route} end={t.route === '/'} className="tabs__item" data-area={t.area === 'blue' ? undefined : t.area}>
              <Icon aria-hidden="true" />
              <span>{t.label}</span>
            </NavLink>
          )
        })}
      </nav>
      <main id="main" ref={main} tabIndex={-1} className="shell__main">
        <div className="shell__notes">
          <OfflineNote />
          <UpdateBanner />
          <ServiceNotices />
          <DemoDateNote />
          {status.workspace === 'error' && (
            <Banner kind="warning" title="Your workspace could not load" action={<Button icon={RotateCcw} variant="secondary" onClick={refetch}>Try again</Button>}>
              Only Home and Me are shown until it loads. Nothing was changed.
            </Banner>
          )}
        </div>
        <Outlet />
      </main>
      {/* The pull tab on the right edge, from 1024px (hidden below, and while the slot is in use). The top-bar button does the same. */}
      <button type="button" className="tool-tab" aria-expanded={toolsOpen} onClick={toggleTools}><PencilRuler aria-hidden="true" /> <span>Tools</span></button>
      <div className="visually-hidden" role="status" aria-live="polite">{announce}</div>
      {commands && <CommandBar onClose={() => setCommands(false)} />}
      {help && <HelpSheet onClose={() => setHelp(false)} />}
      {toolsOpen && <Suspense fallback={null}><ToolDrawer key={`${activePersona ?? ''}:${toolAsked}`} pages={winstonPages.data?.data.pages ?? []} memory={toolMemory} onClose={() => setPanel(null)} /></Suspense>}
      {shown === 'winston' && winstonPage && <Suspense fallback={null}><WinstonSheet key={winstonPage.key} page={winstonPage} canAsk={canAsk} jobs={winstonPages.data?.data.jobs ?? []} destinations={winstonPages.data?.data.destinations ?? []} request={asked?.at === location.key ? asked : null} onClose={() => { setAsked(null); setPanel(null) }} /></Suspense>}
    </div>
    </OpenToolContext>
    </AskWinstonContext>
  )
}
