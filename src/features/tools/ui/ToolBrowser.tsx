import { createElement, useId, useState, type Ref } from 'react'
import { CATEGORY_LABELS, categoryOf, type ToolCategory } from '../../../shared/tools/toolCategory'
import { ToolIcon } from '../../../shared/tools/toolIcon'
import type { ToolMemory } from '../../../shared/tools/toolMemory'
import { FOLDED_AT_FIRST, GROUP_SHOWS, filterTools, groupTools, type GroupOptions, type Tool } from '../../../shared/tools/toolModel'
import { Button } from '../../../shared/ui/Button'
import { ArrowLeft, Calculator, CalendarDays, ChevronDown, ChevronUp, ClipboardCheck, Pin, StickyNote, type LucideIcon } from '../../../shared/ui/icons'

const CATEGORY_ICONS: Readonly<Record<ToolCategory, LucideIcon>> = { CALCULATE: Calculator, CHECK: ClipboardCheck, DRAFT: StickyNote, DATES: CalendarDays }

/** Kind chips appear once the list is long enough to need narrowing. Untuned. */
const CHIPS_FROM = 8

interface BrowserProps {
  offered: readonly Tool[]
  groupOptions: GroupOptions
  memory: ToolMemory
  /** The server's list could not be loaded. */
  failed: boolean
  onOpen: (code: string) => void
}

/** The drawer's list: search, kind chips and the folding groups. Shared by the Insights drawer and the other apps'. */
export function ToolBrowser({ offered, groupOptions, memory, failed, onOpen }: BrowserProps) {
  const filterId = useId()
  const [text, setText] = useState(() => memory.get('filter', ''))
  // Which groups are folded, kept with the drawer's other state so it is the same when reopened.
  const [folded, setFolded] = useState<readonly string[]>(() => memory.get<readonly string[]>('folded', FOLDED_AT_FIRST))
  // Groups showing all their tools and the kind chosen on the chips, for this session only.
  const [whole, setWhole] = useState<readonly string[]>([])
  const [kind, setKind] = useState<ToolCategory | null>(() => memory.get<ToolCategory | null>('kind', null))
  const choose = (next: ToolCategory | null) => { memory.set('kind', next); setKind(next) }
  const fold = (key: string) => {
    const next = folded.includes(key) ? folded.filter((k) => k !== key) : [...folded, key]
    memory.set('folded', next)
    setFolded(next)
  }
  const kinds = (Object.keys(CATEGORY_LABELS) as ToolCategory[]).filter((k) => offered.some((t) => categoryOf(t.code) === k))
  const sorted = kind && kinds.includes(kind) ? offered.filter((t) => categoryOf(t.code) === kind) : offered
  const groups = groupTools(filterTools(sorted, text), groupOptions)

  return (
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
        {failed && <p role="status">The calculating tools could not be loaded. The others still work.</p>}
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
                    <button type="button" id={`tool-${t.code}`} className="tool-list__item" onClick={() => onOpen(t.code)}>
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
  )
}

interface OpenProps {
  tool: Tool
  headingRef: Ref<HTMLHeadingElement>
  pinned: boolean
  pinDisabled: boolean
  pinFailed?: boolean
  onPin: () => void
  onBack: () => void
}

/** The head of an open tool: its name, the pin and the way back. */
export function ToolTop({ tool, headingRef, pinned, pinDisabled, pinFailed, onPin, onBack }: OpenProps) {
  return (
    <>
      <div className="tool-top">
        <h3 id="tool-open-h" ref={headingRef} tabIndex={-1} className="tool-name"><ToolIcon code={tool.code} /> {tool.title}</h3>
        <div className="tool-top__actions">
          {/* The name stays the same; whether it is pinned is the pressed state. */}
          <button type="button" className="chip tool-pin" aria-label="Pin this tool" title={pinned ? 'Unpin this tool' : 'Pin this tool'} aria-pressed={pinned} disabled={pinDisabled} onClick={onPin}>
            <Pin aria-hidden="true" />
          </button>
          <Button icon={ArrowLeft} variant="secondary" className="btn--small" onClick={onBack}>All tools</Button>
        </div>
      </div>
      {pinFailed && <p role="alert" className="field__error">The pin was not saved. Try again.</p>}
    </>
  )
}
