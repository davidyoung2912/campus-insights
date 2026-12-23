import { useQuery } from '@tanstack/react-query'
import { Suspense, createElement, useEffect, useId, useRef, useState, useSyncExternalStore } from 'react'
import { useLocation } from 'react-router'
import { listTools } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { WinstonPageData } from '../../../shared/api/types'
import { useWide } from '../../../shared/hooks/useWide'
import { pageRows, pageTicked } from '../../../shared/tools/pageRows'
import { pageSubject } from '../../../shared/tools/pageSubject'
import { CATEGORY_LABELS, categoryOf, type ToolCategory } from '../../../shared/tools/toolCategory'
import { toolContext } from '../../../shared/tools/toolContext'
import { ToolIcon } from '../../../shared/tools/toolIcon'
import type { ToolMemory } from '../../../shared/tools/toolMemory'
import { FOLDED_AT_FIRST, GROUP_SHOWS, PAGE_TOOLS, calcTools, filterTools, groupTools, missingNeed, offeredTools, toolsFor } from '../../../shared/tools/toolModel'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { ArrowLeft, Calculator, CalendarDays, ChevronDown, ChevronUp, ClipboardCheck, PencilRuler, Pin, StickyNote, type LucideIcon } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { CALC_VIEW, TOOL_VIEWS } from './toolViews'
import { usePins } from './usePins'

const CATEGORY_ICONS: Readonly<Record<ToolCategory, LucideIcon>> = { CALCULATE: Calculator, CHECK: ClipboardCheck, DRAFT: StickyNote, DATES: CalendarDays }

/** Kind chips appear once the list is long enough to need narrowing. Untuned. */
const CHIPS_FROM = 8

const RECENT_KEPT = 4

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
  // Which groups are folded, kept with the drawer's other state so it is the same when reopened.
  const [folded, setFolded] = useState<readonly string[]>(() => memory.get<readonly string[]>('folded', FOLDED_AT_FIRST))
  // Groups showing all their tools and the kind chosen on the chips, for this session only.
  const [whole, setWhole] = useState<readonly string[]>([])
  const [kind, setKind] = useState<ToolCategory | null>(() => memory.get<ToolCategory | null>('kind', null))
  const choose = (next: ToolCategory | null) => { memory.set('kind', next); setKind(next) }
  const recent = memory.get<readonly string[]>('recent', [])
  const fold = (key: string) => {
    const next = folded.includes(key) ? folded.filter((k) => k !== key) : [...folded, key]
    memory.set('folded', next)
    setFolded(next)
  }
  const pins = usePins()
  const heading = useRef<HTMLHeadingElement>(null)
  const listed = useRef<string | null>(null)
  const moved = useRef(false)

  const context = toolContext({ pathname: location.pathname, pages, selection: usesContext ? selection : null, filters, subject, search: location.search, persona: activePersona })
  const hasRows = useSyncExternalStore(pageRows.subscribe, pageRows.get).length > 0
  const ticking = useSyncExternalStore(pageTicked.subscribe, pageTicked.get).length > 0
  const offered = toolsFor(offeredTools([...calcTools(listing.data?.data.items ?? []), ...PAGE_TOOLS], user?.permissions ?? []),
    { rows: hasRows, row: !!subject?.row, ticking, history: !!context.pageKey?.startsWith('review-') })
  const open = offered.find((t) => t.code === openCode)
  const kinds = (Object.keys(CATEGORY_LABELS) as ToolCategory[]).filter((k) => offered.some((t) => categoryOf(t.code) === k))
  const sorted = kind && kinds.includes(kind) ? offered.filter((t) => categoryOf(t.code) === kind) : offered
  const groups = groupTools(filterTools(sorted, text), { pageKey: context.pageKey, pageTab: context.pageTab, persona: activePersona, pinned: pins.pinned, recent, subject: context.subject?.type, rowSelected: !!subject?.row })
  const View = open ? (TOOL_VIEWS[open.code] ?? (open.kind === 'CALC' ? CALC_VIEW : undefined)) : undefined
  const ask = open ? missingNeed(open, { property: context.propertyId, academicYear: context.academicYearId, subject: context.subject }) : null

  const show = (code: string | null) => {
    if (code) memory.set('recent', [code, ...recent.filter((c) => c !== code)].slice(0, RECENT_KEPT))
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
              <div className="tool-top__actions">
                {/* The name stays the same; whether it is pinned is the pressed state. */}
                <button type="button" className="chip tool-pin" aria-label="Pin this tool" title={pins.pinned.includes(open.code) ? 'Unpin this tool' : 'Pin this tool'}
                  aria-pressed={pins.pinned.includes(open.code)} disabled={!pins.ready || pins.change.isPending}
                  onClick={() => pins.change.mutate({ code: open.code, pinned: !pins.pinned.includes(open.code) })}>
                  <Pin aria-hidden="true" />
                </button>
                <Button icon={ArrowLeft} variant="secondary" className="btn--small" onClick={() => show(null)}>All tools</Button>
              </div>
            </div>
            {pins.change.isError && <p role="alert" className="field__error">The pin was not saved. Try again.</p>}
            {ask || !View ? <p>{ask}</p> : <Suspense fallback={<p className="muted">Loading the tool…</p>}><View key={open.code} context={context} memory={memory} tool={open} onOpenTool={show} /></Suspense>}
          </section>
        ) : (
          <>
            <div className="field">
              <label htmlFor={filterId} className="visually-hidden">Find a tool</label>
              <input id={filterId} className="field__input" type="search" placeholder="Find a tool" value={text} onChange={(e) => { memory.set('filter', e.target.value); setText(e.target.value) }} />
            </div>
            {kinds.length > 1 && offered.length > CHIPS_FROM && (
              <div className="chart__views" role="group" aria-label="Kind of tool">
                {kinds.map((k) => (
                  <button key={k} type="button" className="chip" aria-pressed={kind === k} onClick={() => choose(kind === k ? null : k)}>
                    {createElement(CATEGORY_ICONS[k], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{CATEGORY_LABELS[k]}
                  </button>
                ))}
              </div>
            )}
            {listing.isError && <p role="status">The calculating tools could not be loaded. The others still work.</p>}
            {groups.length === 0 && <p role="status">No tool matches that.</p>}
            {groups.map((g) => {
              // A search opens every group, so a match is never hidden inside a folded one.
              const searching = text.trim() !== ''
              const shown = searching || !folded.includes(g.key)
              const all = searching || whole.includes(g.key) || g.tools.length <= GROUP_SHOWS
              const tools = all ? g.tools : g.tools.slice(0, GROUP_SHOWS)
              return (
                <section key={g.key} aria-labelledby={`tools-${g.key}`}>
                  <div className="tool-group">
                    <h3 id={`tools-${g.key}`}>{g.title}</h3>
                    {!searching && (
                      <button type="button" className="chip tool-group__fold" aria-expanded={shown} aria-controls={`tools-${g.key}-list`}
                        aria-label={`${g.title} tools`} onClick={() => fold(g.key)}>
                        {shown ? <ChevronUp aria-hidden="true" /> : <ChevronDown aria-hidden="true" />}
                      </button>
                    )}
                  </div>
                  <ul id={`tools-${g.key}-list`} className="tool-list" hidden={!shown}>
                    {tools.map((t) => (
                      <li key={t.code}>
                        <button type="button" id={`tool-${t.code}`} className="tool-list__item" onClick={() => show(t.code)}>
                          <span className="tool-list__title tool-name"><ToolIcon code={t.code} /> {t.title}</span>
                          <span className="muted">{t.summary}</span>
                        </button>
                      </li>
                    ))}
                  </ul>
                  {shown && !all && (
                    <div><Button icon={ChevronDown} variant="tertiary" className="btn--small" aria-label={`Show all ${g.tools.length} under ${g.title}`} onClick={() => setWhole([...whole, g.key])}>Show all {g.tools.length}</Button></div>
                  )}
                </section>
              )
            })}
          </>
        )}
      </div>
    </Frame>
  )
}
