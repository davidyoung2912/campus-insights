import { Suspense, lazy, startTransition, useCallback, useEffect, useRef, useState, useMemo } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { useQueryClient } from '@tanstack/react-query'
import { authProvider } from '../../shared/auth/instance'
import { MycroftLive } from '../../shared/mycroft/MycroftLive'
import { LiveUpdates } from '../../shared/live/LiveUpdates'
import { useWorkspace } from '../../shared/workspace/useWorkspace'
import { useLatest } from '../../shared/hooks/useLatest'
import { useWinstonPages } from '../../features/assistant/hooks/useAssistant'
import { pageFor } from '../../shared/pages/pageFor'
import { AskWinstonContext, type AskRequest } from '../../shared/winston/askContext'
import { useWide } from '../../shared/hooks/useWide'
import { createToolMemory } from '../../shared/tools/toolMemory'
import { OpenToolContext, RightSlotContext } from '../../shared/tools/openToolContext'
import { isToolsShortcut, visiblePanel, type RightPanel } from '../routes/rightPanel'
import type { BenchDrawer } from '../../features/workbench/domain/sample'
import { keepLastDrawer, readLastDrawer } from '../../features/workbench/domain/lastDrawer'
import { useRouteFocus } from '../../shared/hooks/useRouteFocus'
import { useCardTilt } from '../../shared/hooks/useCardTilt'
import { Banner } from '../../shared/ui/Banner'
import { Button } from '../../shared/ui/Button'
import { ContextBar } from '../../shared/ui/ContextBar'
import { HelpSheet } from '../../shared/ui/HelpSheet'
import { X, Bell, CircleHelp, CircleUser, Compass, LayoutGrid, LogOut, PencilRuler, Search, RotateCcw } from '../../shared/ui/icons'
import { useUnreadCount } from '../../shared/notifications/useNotifications'
import { unreadBadge } from '../../shared/notifications/notificationLink'
import { LiveClock } from '../../shared/ui/LiveClock'
import { Logo } from '../../shared/ui/Logo'
import { OfflineNote } from '../../shared/ui/OfflineNote'
import { ServiceNotices } from '../../shared/ui/ServiceNotices'
import { useIncomingShare } from '../../shared/share/useIncomingShare'
import { DemoDateNote } from '../../shared/demo/DemoDateNote'
import { SeasonNote } from '../../shared/demo/SeasonNote'
import { UpdateBanner } from '../../shared/ui/UpdateBanner'
import { APP_NAME, FALLBACK_TABS, areaAttribute, tabFor, tabsFromNavigation } from '../routes/tabs'
import { TAB_ICONS } from './icons'
import { RailCard } from './RailCard'
import { CommandBar } from './CommandBar'
import { isCommandShortcut } from '../routes/commandBar'
import { OPEN_WINSTON_EVENT } from '../../shared/winston/openWinston'
import { useRecordTrail } from '../../shared/winston/useRecordTrail'

const WinstonSheet = lazy(() => import('../../features/assistant/ui/WinstonSheet'))
const ToolDrawer = lazy(() => import('../../features/tools/ui/ToolDrawer'))
const Workbench = lazy(() => import('../../features/workbench/ui/Workbench'))

/**
 * The app frame: skip link, sticky top bar, context bar, notes, the page (which takes focus on each route change), and the tabs.
 * Tabs come from the workspace navigation, so a tab the persona does not have does not exist for them. Phone: bottom tab bar; from 1024px: left rail.
 */
export function Shell() {
  const { workspace, roles, activePersona, setPersona, status, refetch, user } = useWorkspace()
  const location = useLocation()
  const sent = useIncomingShare()
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const signOut = async () => { await authProvider.signOut(); queryClient.clear(); void navigate('/sign-in') }
  const unread = useUnreadCount()
  const main = useRef<HTMLElement>(null)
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
  // One right-hand slot for Tools, Winston and the Workbench (see rightPanel.ts for what follows the person from page to page).
  const [panel, setPanelNow] = useState<RightPanel | null>(null)
  // A transition, so the panel on screen stays until the next one has downloaded; otherwise the slot empties for a moment and the page resizes twice.
  const setPanel = useCallback((next: RightPanel | null) => startTransition(() => setPanelNow(next)), [])
  const shown = visiblePanel(panel, location.key, useWide())
  // The Workbench's open mock drawer (null is its picker), kept on the device so it reopens where it was left.
  const [benchDrawer, setBenchDrawer] = useState<BenchDrawer | null>(() => readLastDrawer())
  const pickDrawer = (drawer: BenchDrawer | null) => { setBenchDrawer(drawer); keepLastDrawer(drawer) }
  const benchOpen = shown === 'bench'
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
  const askWinston = useMemo(() => (canAsk && showWinston ? (r: AskRequest) => { setAsked((last) => ({ ...r, n: (last?.n ?? 0) + 1, at: pageKey })); setPanel({ kind: 'winston', at: pageKey }) } : null), [canAsk, showWinston, pageKey, setPanel])
  // A page's "Back to Winston" (shared/winston/openWinston) reopens the sheet on the page the person is now on.
  useEffect(() => {
    if (!showWinston) return
    const open = () => setPanel({ kind: 'winston', at: location.key })
    window.addEventListener(OPEN_WINSTON_EVENT, open)
    return () => window.removeEventListener(OPEN_WINSTON_EVENT, open)
  }, [showWinston, location.key, setPanel])
  const toolsOpen = shown === 'tools'
  // Leaving Winston forgets the question a page button handed it, so coming back does not ask it again.
  const toggleTools = () => { setAsked(null); setPanel(toolsOpen ? null : { kind: 'tools', at: location.key }) }
  const toggleBench = () => { setAsked(null); setPanel(benchOpen ? null : { kind: 'bench', at: location.key }) }
  // A rail card's link opens the Workbench on the drawer that completes it.
  const openDrawer = (drawer: BenchDrawer) => { pickDrawer(drawer); setAsked(null); setPanel({ kind: 'bench', at: location.key }) }
  const shortcut = useLatest(toggleTools)
  // A quick task on a page opens the drawer on its tool. A drawer already open is drawn afresh, so it reads the choice.
  const [toolAsked, setToolAsked] = useState(0)
  const openTool = useCallback((code: string) => {
    toolMemory.set('open', code)
    setToolAsked((n) => n + 1)
    setAsked(null)
    setPanel({ kind: 'tools', at: pageKey })
  }, [toolMemory, pageKey, setPanel])
  // A page with a side panel of its own (a review's row) shares the slot: it steps aside for these, and clears them when a row is opened.
  const taken = shown !== null
  const rightSlot = useMemo(() => ({
    taken,
    release: () => { setAsked(null); setPanel(null) },
    openTools: () => { toolMemory.set('open', null); setToolAsked((n) => n + 1); setAsked(null); setPanel({ kind: 'tools' as const, at: pageKey }) },
  }), [taken, toolMemory, pageKey, setPanel])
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

  // On each route change: move focus to the page, name it, and restore or reset the scroll position (shared with the Campus Living frame).
  useCardTilt()
  const announce = useRouteFocus(main, APP_NAME)

  return (
    <AskWinstonContext value={askWinston}>
    <OpenToolContext value={openTool}>
    <RightSlotContext value={rightSlot}>
    <div className="shell" data-area={area} style={{ ['--tab-count' as string]: tabs.length }}>
      <a className="skip-link" href="#main">Skip to main content</a>
      <div className="shell__top">
        <header className="topbar">
          <div className="topbar__brand"><Link to="/about" aria-label="About Campus Insights"><Logo className="topbar__logo" size={40} decorative small /></Link> <Link className="brand__text" to="/">{APP_NAME}</Link></div>
          <LiveClock className="topbar__clock" />
          <div className="topbar__actions">
            {roles.length > 1 && (
              <select className="topbar__persona" aria-label="Persona" value={activePersona ?? ''} onChange={(e) => setPersona(e.target.value)}>
                {roles.map((r) => <option key={r.roleId} value={r.personaCode ?? r.roleCode}>{r.roleName}</option>)}
              </select>
            )}
            {showWinston && <button type="button" className="topbar__btn topbar__btn--text topbar__btn--compact" aria-label="Winston" aria-haspopup="dialog" onClick={() => { setAsked(null); setPanel({ kind: 'winston', at: location.key }) }}><Compass aria-hidden="true" /> <span>Winston</span></button>}
            <button type="button" className="topbar__btn topbar__btn--text topbar__btn--tools" aria-label="Tools" aria-expanded={toolsOpen} aria-keyshortcuts="Alt+T" onClick={toggleTools}><PencilRuler aria-hidden="true" /> <span>Tools</span></button>
            <button type="button" className="topbar__btn topbar__btn--text topbar__btn--compact" aria-label="Workbench" aria-expanded={benchOpen} onClick={toggleBench}><LayoutGrid aria-hidden="true" /> <span>Workbench</span></button>
            <Link className="topbar__btn" to="/alerts" aria-label={unread > 0 ? `Alerts: ${unread} unread` : 'Alerts'}>
              <Bell aria-hidden="true" />
              {unreadBadge(unread) && <span className="topbar__count" aria-hidden="true">{unreadBadge(unread)}</span>}
            </Link>
            <Link className="topbar__btn" to="/search" aria-label="Search"><Search aria-hidden="true" /></Link>
            <button type="button" className="topbar__btn topbar__btn--text topbar__btn--compact" aria-label="Help" aria-haspopup="dialog" onClick={() => setHelp(true)}><CircleHelp aria-hidden="true" /> <span>Help</span></button>
            <Link className="topbar__btn" to="/me" aria-label="Me: profile and settings"><CircleUser aria-hidden="true" /></Link>
            <button type="button" className="topbar__btn" aria-label="Sign out" title="Sign out" onClick={() => void signOut()}><LogOut aria-hidden="true" /></button>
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
        {user && <RailCard page={winstonPage} pages={winstonPages.data?.data.pages ?? []} showActions={tabs.some((t) => t.key === 'work')} onOpenDrawer={openDrawer} />}
      </nav>
      <main id="main" ref={main} tabIndex={-1} className="shell__main">
        <div className="shell__notes">
          <OfflineNote />
          <UpdateBanner />
          <ServiceNotices />
          <DemoDateNote />
          <SeasonNote />
          {sent.outside && (
            <Banner kind="warning" title="Part of what was sent is outside your access" action={<Button icon={X} variant="secondary" onClick={sent.dismiss}>Close</Button>}>
              The page shows your own choice instead.
            </Banner>
          )}
          {status.workspace === 'error' && (
            <Banner kind="warning" title="Your workspace could not load" action={<Button icon={RotateCcw} variant="secondary" onClick={refetch}>Try again</Button>}>
              Only Home and Me are shown until it loads. Nothing was changed.
            </Banner>
          )}
        </div>
        <Outlet />
      </main>
      {/* The pull tab on the right edge, from 1024px (hidden below, and while the slot is in use). The top-bar button does the same. */}
      <button type="button" className="tool-tab" aria-expanded={benchOpen} onClick={toggleBench}><LayoutGrid aria-hidden="true" /> <span>Workbench</span></button>
      <MycroftLive />
      <LiveUpdates />
      <div className="visually-hidden" role="status" aria-live="polite">{announce}</div>
      {commands && <CommandBar onClose={() => setCommands(false)} />}
      {help && <HelpSheet onClose={() => setHelp(false)} />}
      {/* One boundary for the three, mounted all the time: that is what lets a transition keep the old panel on screen. */}
      <Suspense fallback={null}>
        {toolsOpen && <ToolDrawer key={`${activePersona ?? ''}:${toolAsked}`} pages={winstonPages.data?.data.pages ?? []} memory={toolMemory} onClose={() => setPanel(null)} />}
        {benchOpen && <Workbench drawer={benchDrawer} onPick={pickDrawer} onTools={toggleTools}
          onWinston={showWinston ? () => { setAsked(null); setPanel({ kind: 'winston', at: location.key }) } : undefined} onClose={() => setPanel(null)} />}
        {shown === 'winston' && winstonPage && <WinstonSheet key={winstonPage.key} page={winstonPage} canAsk={canAsk} jobs={winstonPages.data?.data.jobs ?? []} destinations={winstonPages.data?.data.destinations ?? []} request={asked?.at === location.key ? asked : null} onClose={() => { setAsked(null); setPanel(null) }} />}
      </Suspense>
    </div>
    </RightSlotContext>
    </OpenToolContext>
    </AskWinstonContext>
  )
}
