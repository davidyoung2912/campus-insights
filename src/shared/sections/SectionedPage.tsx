import { useEffect, useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import { useLocation } from 'react-router'
import { openWinston } from '../winston/openWinston'
import { Button } from '../ui/Button'
import { PhoneMenu } from '../ui/PhoneMenu'
import { ArrowDown, ArrowUp, ChevronDown, ChevronUp, ChevronsDownUp, ChevronsUpDown, Compass, Link2, ListOrdered, RotateCcw, X, type LucideIcon } from '../ui/icons'
import { arrange, isCustomised, moveSection, revealScroll, sectionAnchor, sectionFromHash, setAllCollapsed, toggleCollapsed, type SectionBadge, type SectionIconName } from './sectionModel'
import { SECTION_ICONS } from './sectionIcons'
import { useSectionPrefs } from './useSectionPrefs'
import { publishSections, setSectionInView } from './sectionContext'

/** `bare`: the block inside already opens with its own heading, which is then hidden so the title is not said twice. `badge`: a figure beside the name in the jump bar. */
export interface SectionItem { id: string; title: string; icon: SectionIconName; node: ReactNode; bare?: boolean; badge?: SectionBadge }

const reducedMotion = () => typeof document !== 'undefined' && (document.documentElement.dataset.motion === 'reduced' || window.matchMedia('(prefers-reduced-motion: reduce)').matches)

/**
 * A long page cut into headed sections: one bar at the top that stays in view as you scroll (jump buttons, then Collapse all and Sort sections), a collapse button at the far right of every heading (the title does the same), Sort sections to
 * reorder them, and a link to each section. The person's order and collapsed sections are saved to their preferences, for the page or, with `scope`, for that scope alone (one property). Collapsed
 * content stays in the document (hidden), so a section keeps its state, and printing shows everything.
 */
export function SectionedPage({ page, scope, items }: { page: string; scope?: string; items: readonly SectionItem[] }) {
  const { prefs, save, failed } = useSectionPrefs(page, scope)
  const { hash, state } = useLocation()
  const [faded, setFaded] = useState<string | null>(null)
  const [chipGone, setChipGone] = useState<string | null>(null)
  const [sorting, setSorting] = useState(false)
  const [copied, setCopied] = useState<string | null>(null)
  const [inView, setInView] = useState<string | null>(null)
  const root = useRef<HTMLDivElement>(null)
  const bar = useRef<HTMLDivElement>(null)
  const headings = useRef(new Map<string, HTMLElement>())
  const ids = items.map((i) => i.id)
  const order = arrange(ids, prefs.order)
  const collapsed = prefs.collapsed.filter((c) => ids.includes(c))
  const byId = new Map(items.map((i) => [i.id, i]))
  const sorted = order.map((id) => byId.get(id)!)
  const allCollapsed = ids.length > 0 && collapsed.length === ids.length
  const domId = (id: string, part: string) => `${sectionAnchor(page, id)}-${part}`

  // The jump bar sticks below the app's own top bar. Measure both, so a jump (and a link) lands clear of them.
  useLayoutEffect(() => {
    const top = document.querySelector<HTMLElement>('.shell__top')
    const el = root.current
    const stuck = bar.current
    if (!el || !stuck) return
    const measure = () => {
      const t = top ? top.getBoundingClientRect().height : 0
      el.style.setProperty('--sections-top', `${t}px`)
      document.documentElement.style.setProperty('--sticky-top', `${t + stuck.getBoundingClientRect().height}px`)
    }
    measure()
    const observer = new ResizeObserver(measure)
    if (top) observer.observe(top)
    observer.observe(stuck)
    return () => { observer.disconnect(); document.documentElement.style.removeProperty('--sticky-top') }
  }, [items.length])

  const reveal = (id: string) => {
    requestAnimationFrame(() => {
      const el = headings.current.get(id)
      el?.scrollIntoView({ block: 'start', behavior: reducedMotion() ? 'auto' : 'smooth' })
      el?.focus({ preventScroll: true })
    })
  }
  const jump = (id: string) => {
    if (collapsed.includes(id)) save({ order: prefs.order, collapsed: toggleCollapsed(collapsed, id) })
    reveal(id)
  }

  // A link to a section (#sect-<page>-<id>) opens it and scrolls to it.
  const linked = sectionFromHash(hash, page, ids)
  const done = useRef<string | undefined>(undefined)
  useEffect(() => {
    if (!linked || done.current === hash) return
    done.current = hash
    if (collapsed.includes(linked)) save({ order: prefs.order, collapsed: toggleCollapsed(collapsed, linked) })
    reveal(linked)
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [linked, hash])

  // Winston and the rest of the app can see which sections this page has and which one is in view (ids and names only).
  const shape = sorted.map((s) => `${s.id}|${s.title}|${collapsed.includes(s.id) ? 1 : 0}`).join(';')
  useEffect(() => {
    publishSections({ page, sections: sorted.map((s) => ({ id: s.id, title: s.title, collapsed: collapsed.includes(s.id) })) })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page, shape])
  useEffect(() => () => { publishSections(null) }, [page])
  // A section opened near the foot of the screen would open out of sight, so once it is open the page moves up to show it.
  const opening = useRef<string | null>(null)
  useEffect(() => {
    const id = opening.current
    if (!id || collapsed.includes(id)) return
    opening.current = null
    const el = headings.current.get(id)?.closest('section')
    if (!el) return
    const stuck = parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--sticky-top')) || 0
    const tabs = document.querySelector<HTMLElement>('.tabs')
    const foot = tabs && getComputedStyle(tabs).position === 'fixed' ? tabs.getBoundingClientRect().height : 0
    const by = revealScroll(el.getBoundingClientRect(), stuck, window.innerHeight - foot)
    if (by > 0) window.scrollBy({ top: by, behavior: reducedMotion() ? 'auto' : 'smooth' })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [shape])
  useEffect(() => {
    const el = root.current
    if (!el || typeof IntersectionObserver === 'undefined') return
    const seen = new Set<string>()
    const observer = new IntersectionObserver((entries) => {
      for (const e of entries) { const id = (e.target as HTMLElement).dataset.sectionId; if (id) { if (e.isIntersecting) seen.add(id); else seen.delete(id) } }
      const first = [...el.querySelectorAll<HTMLElement>('section.sect')].map((n) => n.dataset.sectionId).find((id) => id && seen.has(id))
      setSectionInView(page, first ?? null)
      setInView(first ?? null)
    }, { rootMargin: '-30% 0px -60% 0px' })
    el.querySelectorAll('section.sect').forEach((n) => observer.observe(n))
    return () => observer.disconnect()
  }, [page, shape])

  // Arriving from a Winston link: the section briefly stands out (a plain outline, no movement, under Reduce motion) and a line says who pointed here.
  const winstonArrival = (state as { winstonArrival?: boolean } | null)?.winstonArrival === true
  const arrived = winstonArrival && faded !== hash ? linked : undefined
  useEffect(() => {
    if (!linked || !winstonArrival) return
    const timer = window.setTimeout(() => setFaded(hash), 2600)
    return () => window.clearTimeout(timer)
  }, [linked, hash, winstonArrival])

  const here = inView ? byId.get(inView) : undefined
  const needing = sorted.filter((s) => s.badge?.attention).length

  const copy = async (id: string) => {
    const url = `${window.location.origin}${window.location.pathname}${window.location.search}#${sectionAnchor(page, id)}`
    try { await navigator.clipboard.writeText(url); setCopied(id) } catch { setCopied(null) }
  }

  return (
    <div className="sections" ref={root}>
      {winstonArrival && linked && chipGone !== hash && (
        <p className="sections__arrival" role="status">
          <Compass aria-hidden="true" focusable="false" className="btn__icon" />
          <span>Winston pointed you here: {byId.get(linked)?.title}.</span>
          <Button variant="tertiary" className="btn--small" icon={Compass} onClick={openWinston}>Back to Winston</Button>
          <Button variant="tertiary" className="btn--small" icon={X} onClick={() => setChipGone(hash)}>Dismiss</Button>
        </p>
      )}
      <div ref={bar} className="sections__bar">
        <nav aria-label="Sections on this page" className="subnav sections__nav">
          <PhoneMenu overlay label="Sections on this page" current={here?.title ?? 'Jump to a section'} icon={here ? SECTION_ICONS[here.icon] : ListOrdered}
            extra={needing > 0 && <span className="sections__badge sections__badge--attention">{needing}<span className="visually-hidden"> {needing === 1 ? 'section needs' : 'sections need'} attention</span></span>}>
            {sorted.map((s) => (
              <button key={s.id} type="button" className="subnav__link" onClick={() => jump(s.id)}>
                {icon(SECTION_ICONS[s.icon])}{s.title}
                {s.badge && <span className={s.badge.attention ? 'sections__badge sections__badge--attention' : 'sections__badge'}>{s.badge.count}<span className="visually-hidden"> {s.badge.noun}</span></span>}
              </button>
            ))}
          </PhoneMenu>
        </nav>
        <div className="sections__tools">
          <Button variant="secondary" className="btn--small" icon={allCollapsed ? ChevronsUpDown : ChevronsDownUp} onClick={() => save({ order: prefs.order, collapsed: setAllCollapsed(ids, !allCollapsed) })}><span className="sections__word">{allCollapsed ? 'Expand all' : 'Collapse all'}</span></Button>
          <Button variant="secondary" className="btn--small" icon={ListOrdered} aria-pressed={sorting} onClick={() => setSorting(!sorting)}><span className="sections__word">Sort sections</span></Button>
          {isCustomised(prefs) && <Button variant="secondary" className="btn--small" icon={RotateCcw} onClick={() => save({ order: [], collapsed: [] })}><span className="sections__word">Reset this page</span></Button>}
        </div>
      </div>
      <p role="status" className="visually-hidden">{copied ? `Link to ${byId.get(copied)?.title ?? 'the section'} copied.` : ''}</p>
      {failed && <p role="alert" className="muted">Your section choices were not saved. They apply until you leave this page.</p>}
      {sorted.map((s, i) => {
        const closed = collapsed.includes(s.id)
        const Icon = SECTION_ICONS[s.icon]
        const toggle = () => {
          save({ order: prefs.order, collapsed: toggleCollapsed(collapsed, s.id) })
          if (closed) opening.current = s.id
        }
        return (
          <section key={s.id} id={sectionAnchor(page, s.id)} data-section-id={s.id} className={['sect', closed ? 'sect--collapsed' : '', s.bare ? 'sect--bare' : '', arrived === s.id ? 'sect--arrived' : ''].filter(Boolean).join(' ')} aria-labelledby={domId(s.id, 'h')}>
            <div className="sect__head">
              <h2 id={domId(s.id, 'h')} tabIndex={-1} ref={(el) => { if (el) headings.current.set(s.id, el); else headings.current.delete(s.id) }}>
                <button type="button" className="sect__title" aria-expanded={!closed} aria-controls={domId(s.id, 'b')} onClick={toggle}>
                  <Icon aria-hidden="true" focusable="false" className="sect__icon" />{s.title}
                  {s.badge && <span className={s.badge.attention ? 'sections__badge sections__badge--attention' : 'sections__badge'}>{s.badge.count}<span className="visually-hidden"> {s.badge.noun}</span></span>}
                </button>
              </h2>
              {sorting && (
                <div className="sect__moves">
                  <Button variant="secondary" className="btn--icon" icon={ArrowUp} disabled={i === 0} onClick={() => save({ order: moveSection(ids, prefs.order, s.id, -1), collapsed })}><span className="visually-hidden">Move {s.title} earlier</span></Button>
                  <Button variant="secondary" className="btn--icon" icon={ArrowDown} disabled={i === sorted.length - 1} onClick={() => save({ order: moveSection(ids, prefs.order, s.id, 1), collapsed })}><span className="visually-hidden">Move {s.title} later</span></Button>
                </div>
              )}
              <Button variant="tertiary" className="btn--icon" icon={Link2} onClick={() => void copy(s.id)}><span className="visually-hidden">Copy link to {s.title}</span></Button>
              <Button variant="tertiary" className="btn--icon sect__toggle" icon={closed ? ChevronDown : ChevronUp} aria-hidden="true" tabIndex={-1} onClick={toggle}><span className="visually-hidden">{closed ? 'Expand' : 'Collapse'} {s.title}</span></Button>
            </div>
            <div id={domId(s.id, 'b')} className="sect__body" hidden={closed}>{s.node}</div>
          </section>
        )
      })}
    </div>
  )
}

function icon(Icon: LucideIcon) {
  return <Icon aria-hidden="true" focusable="false" className="btn__icon" />
}
