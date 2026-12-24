import { useQuery } from '@tanstack/react-query'
import { Suspense, useState, useSyncExternalStore } from 'react'
import { useLocation } from 'react-router'
import { listAppTools, runAppTool } from '../../../shared/api/appToolEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'
import { useWide } from '../../../shared/hooks/useWide'
import { productForPath, PRODUCTS } from '../../../shared/product/product'
import { readAppPins, toggleAppPin } from '../../../shared/tools/appPins'
import { appToolRoute } from '../../../shared/tools/appToolRoute'
import { pageRows, pageTicked } from '../../../shared/tools/pageRows'
import { pageSubject } from '../../../shared/tools/pageSubject'
import type { ToolContext } from '../../../shared/tools/toolContext'
import type { ToolsDrawerProps } from '../../../shared/tools/toolsSlot'
import { appTools, calcTools, toolsFor } from '../../../shared/tools/toolModel'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { PencilRuler } from '../../../shared/ui/icons'
import { CopyResult } from './CopyResult'
import { FamilyNext } from './FamilyNext'
import { LeasingNext } from './LeasingNext'
import { LivingNext } from './LivingNext'
import { TeamNext } from './TeamNext'
import { ToolBrowser, ToolTop } from './ToolBrowser'
import { ToolHostContext } from './toolHost'
import { CALC_VIEW, TOOL_VIEWS } from './toolViews'
import { useOpenTool } from './useOpenTool'

/** Accounts whose results lead on to a page; everyone else only copies. */
const NEXT_STEPS: Readonly<Record<string, typeof CopyResult>> = { RESIDENT: LivingNext, HOUSEHOLD: TeamNext, LIVING_STAFF: TeamNext, FAMILY: FamilyNext, PROSPECT: LeasingNext, LEASING_STAFF: LeasingNext }

/**
 * The tools drawer of the apps that have no Insights workspace (Living, Family, Crew, Leasing, Connect and the proposed apps): the calculator, the term clock, the tools that work on
 * the list on screen, and the calculators on the account's own route. It reads no workspace; a row is only ever what the page has already drawn.
 */
export default function EverydayToolDrawer({ memory, onClose }: ToolsDrawerProps) {
  const Frame = useWide() ? DockPanel : Dialog
  const session = useSession()
  const { pathname } = useLocation()
  const app = productForPath(pathname)
  const route = appToolRoute(session?.user.accessDomain, app)
  const owner = { userId: session?.user.userId ?? 'visitor', persona: null }
  const listing = useQuery({ queryKey: queryKeys.tools(owner, route ?? ''), queryFn: ({ signal }) => listAppTools(route!, signal), enabled: !!route })
  const subject = useSyncExternalStore(pageSubject.subscribe, pageSubject.get)
  const hasRows = useSyncExternalStore(pageRows.subscribe, pageRows.get).length > 0
  const ticking = useSyncExternalStore(pageTicked.subscribe, pageTicked.get).length > 0
  const { openCode, show, heading, recent } = useOpenTool(memory)
  const [pinned, setPinned] = useState(() => readAppPins(app))

  // The address's last word is the app's page key ('home' for the app's front page).
  const parts = pathname.split('/').filter(Boolean)
  const pageKey = parts.length > 1 ? parts[parts.length - 1]! : 'home'
  const title = PRODUCTS[app].name
  const context: ToolContext = { app, pageKey, pageTitle: title, params: {}, subject: subject ?? undefined, line: title }

  // An app's calculators are for everyone in it, so they list with the everyday tools when the page does not claim them.
  const served = calcTools(listing.data?.data.items ?? []).map((t) => ({ ...t, personas: 'any' as const }))
  const offered = toolsFor([...served, ...appTools()], { rows: hasRows, row: !!subject?.row, ticking, history: false })
  const open = offered.find((t) => t.code === openCode)
  const View = open ? (TOOL_VIEWS[open.code] ?? (open.kind === 'CALC' ? CALC_VIEW : undefined)) : undefined

  return (
    <ToolHostContext value={{ owner, run: (code, body, signal) => runAppTool(route!, code, body, signal), Next: NEXT_STEPS[session?.user.accessDomain ?? ''] ?? (!session && app === 'leasing' ? LeasingNext : CopyResult) }}>
      <Frame title="Tools" subtext={`For ${title}`} icon={PencilRuler} compact onClose={onClose}>
        <div className="stack tool-drawer">
          {open && View ? (
            <section className="stack" aria-labelledby="tool-open-h">
              <ToolTop tool={open} headingRef={heading} pinned={pinned.includes(open.code)} pinDisabled={false} onPin={() => setPinned(toggleAppPin(app, open.code))} onBack={() => show(null)} />
              <Suspense fallback={<p className="muted">Loading the tool…</p>}><View key={open.code} context={context} memory={memory} tool={open} onOpenTool={show} /></Suspense>
            </section>
          ) : (
            <ToolBrowser offered={offered} memory={memory} failed={listing.isError} onOpen={show}
              groupOptions={{ pageKey, persona: null, pinned, recent, subject: subject?.type, rowSelected: !!subject?.row }} />
          )}
        </div>
      </Frame>
    </ToolHostContext>
  )
}
