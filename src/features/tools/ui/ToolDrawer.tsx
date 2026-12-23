import { useQuery } from '@tanstack/react-query'
import { Suspense, useSyncExternalStore } from 'react'
import { useLocation } from 'react-router'
import { listTools, runTool } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { WinstonPageData } from '../../../shared/api/types'
import { useWide } from '../../../shared/hooks/useWide'
import { pageReadings } from '../../../shared/tools/pageReadings'
import { pageRows, pageTicked } from '../../../shared/tools/pageRows'
import { pageSubject } from '../../../shared/tools/pageSubject'
import { toolContext } from '../../../shared/tools/toolContext'
import type { ToolMemory } from '../../../shared/tools/toolMemory'
import { PAGE_TOOLS, calcTools, missingNeed, offeredTools, toolsFor } from '../../../shared/tools/toolModel'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { PencilRuler } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Handoffs } from './Handoffs'
import { ToolBrowser, ToolTop } from './ToolBrowser'
import { ToolHostContext } from './toolHost'
import { CALC_VIEW, TOOL_VIEWS } from './toolViews'
import { useOpenTool } from './useOpenTool'
import { usePins } from './usePins'

/**
 * The tool drawer: instruments that fit the person and the page. Docked beside the page on wide screens, a dialog below that. The list shows only tools the person's permissions allow;
 * a tool open when the page or persona stops offering it gives way to the list.
 */
export default function ToolDrawer({ pages, memory, onClose }: { pages: readonly WinstonPageData[]; memory: ToolMemory; onClose: () => void }) {
  const { owner, user, activePersona, selection, filters, usesContext } = useWorkspace()
  const listing = useQuery({ queryKey: queryKeys.tools(owner), queryFn: ({ signal }) => listTools(signal), enabled: !!user })
  const location = useLocation()
  const subject = useSyncExternalStore(pageSubject.subscribe, pageSubject.get)
  const Frame = useWide() ? DockPanel : Dialog
  const { openCode, show, heading, recent } = useOpenTool(memory)
  const pins = usePins()

  const context = toolContext({ pathname: location.pathname, pages, selection: usesContext ? selection : null, filters, subject, search: location.search, persona: activePersona })
  const hasRows = useSyncExternalStore(pageRows.subscribe, pageRows.get).length > 0
  const ticking = useSyncExternalStore(pageTicked.subscribe, pageTicked.get).length > 0
  const readings = Object.keys(useSyncExternalStore(pageReadings.subscribe, pageReadings.get))
  const offered = toolsFor(offeredTools([...calcTools(listing.data?.data.items ?? []), ...PAGE_TOOLS], user?.permissions ?? []),
    { rows: hasRows, row: !!subject?.row, ticking, history: !!context.pageKey?.startsWith('review-'), readings })
  const open = offered.find((t) => t.code === openCode)
  const View = open ? (TOOL_VIEWS[open.code] ?? (open.kind === 'CALC' ? CALC_VIEW : undefined)) : undefined
  const ask = open ? missingNeed(open, { property: context.propertyId, academicYear: context.academicYearId, subject: context.subject }) : null

  return (
    <ToolHostContext value={{ owner, filters, run: runTool, Next: Handoffs }}>
    <Frame title="Tools" icon={PencilRuler} compact onClose={onClose}>
      <div className="stack tool-drawer">
        <p className="tool-for">For: <strong>{context.line}</strong></p>
        {open ? (
          <section className="stack" aria-labelledby="tool-open-h">
            <ToolTop tool={open} headingRef={heading} pinned={pins.pinned.includes(open.code)} pinDisabled={!pins.ready || pins.change.isPending} pinFailed={pins.change.isError}
              onPin={() => pins.change.mutate({ code: open.code, pinned: !pins.pinned.includes(open.code) })} onBack={() => show(null)} />
            {ask || !View ? <p>{ask}</p> : <Suspense fallback={<p className="muted">Loading the tool…</p>}><View key={open.code} context={context} memory={memory} tool={open} onOpenTool={show} /></Suspense>}
          </section>
        ) : (
          <ToolBrowser offered={offered} memory={memory} failed={listing.isError} onOpen={show}
            groupOptions={{ pageKey: context.pageKey, pageTab: context.pageTab, persona: activePersona, pinned: pins.pinned, recent, subject: context.subject?.type, rowSelected: !!subject?.row }} />
        )}
      </div>
    </Frame>
    </ToolHostContext>
  )
}
