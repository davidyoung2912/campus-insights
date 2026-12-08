import { useQuery } from '@tanstack/react-query'
import { Suspense, useEffect, useId, useRef, useState, useSyncExternalStore } from 'react'
import { useLocation } from 'react-router'
import { listTools } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { WinstonPageData } from '../../../shared/api/types'
import { useWide } from '../../../shared/hooks/useWide'
import { pageSubject } from '../../../shared/tools/pageSubject'
import { toolContext } from '../../../shared/tools/toolContext'
import type { ToolMemory } from '../../../shared/tools/toolMemory'
import { PAGE_TOOLS, calcTools, filterTools, groupTools, missingNeed, offeredTools } from '../../../shared/tools/toolModel'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { ArrowLeft, PencilRuler } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { CALC_VIEW, TOOL_VIEWS, ToolIcon } from './toolViews'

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
  const filterId = useId()
  const [openCode, setOpenCode] = useState<string | null>(() => memory.get<string | null>('open', null))
  const [text, setText] = useState(() => memory.get('filter', ''))
  const heading = useRef<HTMLHeadingElement>(null)
  const listed = useRef<string | null>(null)
  const moved = useRef(false)

  const context = toolContext({ pathname: location.pathname, pages, selection: usesContext ? selection : null, filters, subject })
  const offered = offeredTools([...calcTools(listing.data?.data.items ?? []), ...PAGE_TOOLS], user?.permissions ?? [])
  const open = offered.find((t) => t.code === openCode)
  const groups = groupTools(filterTools(offered, text), { pageKey: context.pageKey, persona: activePersona })
  const View = open ? (TOOL_VIEWS[open.code] ?? (open.kind === 'CALC' ? CALC_VIEW : undefined)) : undefined
  const ask = open ? missingNeed(open, { property: context.propertyId, academicYear: context.academicYearId, subject: context.subject }) : null

  const show = (code: string | null) => {
    moved.current = true
    listed.current = code ?? openCode
    memory.set('open', code)
    setOpenCode(code)
  }
  // After a person opens or leaves a tool, focus follows: to the tool's heading, or back to the button that opened it.
  useEffect(() => {
    if (!moved.current) return
    moved.current = false
    if (openCode) heading.current?.focus()
    else document.getElementById(`tool-${listed.current}`)?.focus()
  }, [openCode])

  return (
    <Frame title="Tools" icon={PencilRuler} compact onClose={onClose}>
      <div className="stack tool-drawer">
        <p className="tool-for">For: <strong>{context.line}</strong></p>
        {open ? (
          <section className="stack" aria-labelledby="tool-open-h">
            <div className="tool-top">
              <h3 id="tool-open-h" ref={heading} tabIndex={-1} className="tool-name"><ToolIcon code={open.code} /> {open.title}</h3>
              <Button variant="secondary" className="btn--small" onClick={() => show(null)}><ArrowLeft aria-hidden="true" /> All tools</Button>
            </div>
            {ask || !View ? <p>{ask}</p> : <Suspense fallback={<p className="muted">Loading the tool…</p>}><View key={open.code} context={context} memory={memory} tool={open} /></Suspense>}
          </section>
        ) : (
          <>
            <div className="field">
              <label htmlFor={filterId} className="visually-hidden">Find a tool</label>
              <input id={filterId} className="field__input" type="search" placeholder="Find a tool" value={text} onChange={(e) => { memory.set('filter', e.target.value); setText(e.target.value) }} />
            </div>
            {listing.isError && <p role="status">The calculating tools could not be loaded. The others still work.</p>}
            {groups.length === 0 && <p role="status">No tool matches that.</p>}
            {groups.map((g) => (
              <section key={g.key} aria-labelledby={`tools-${g.key}`}>
                <h3 id={`tools-${g.key}`}>{g.title}</h3>
                <ul className="tool-list">
                  {g.tools.map((t) => (
                    <li key={t.code}>
                      <button type="button" id={`tool-${t.code}`} className="tool-list__item" onClick={() => show(t.code)}>
                        <span className="tool-list__title tool-name"><ToolIcon code={t.code} /> {t.title}</span>
                        <span className="muted">{t.summary}</span>
                      </button>
                    </li>
                  ))}
                </ul>
              </section>
            ))}
          </>
        )}
      </div>
    </Frame>
  )
}
