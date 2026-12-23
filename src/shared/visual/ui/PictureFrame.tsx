import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import { Link } from 'react-router'
import { useLatest } from '../../hooks/useLatest'
import { deviceStore } from '../../data/deviceStorage'
import { Button } from '../../ui/Button'
import { Dialog } from '../../ui/Dialog'
import { ArrowDown, ArrowRight, ChevronsDownUp, ChevronsUpDown, Eye, EyeOff, Images, Layers, List, Maximize2, MessageCircleQuestion, Pin, PinOff, Play, Pause, X, ChevronLeft, ChevronRight } from '../../ui/icons'
import { dayText, describePicture, markFacts, markText, shouldDraw, type Mark, type PictureData, type PictureKind } from '../logic/model'
import { choose, linkKey, nextIndex, NOTHING, togglePin, type Selection } from '../logic/select'
import { factsFromMarks, showMePoints, type Fact, type Point } from '../logic/showMe'
import { TILT_LABELS, tiltStep, type Tilt } from '../logic/iso'
import { readFlag, writeFlag } from '../logic/prefs'
import { sameKey, stateClass, useVisualLink, type MarkContext } from './context'
import { useFlat } from './useFlat'
import { ShowMe } from './ShowMe'
import '../../../styles/visuals.css'

export interface PictureProps {
  data: PictureData
  /** A stable name for this picture on this page, for choices kept on the device. */
  id: string
  /** Facts for Show me from the app's own rules; absent means the marks' own states. */
  facts?: readonly Fact[]
  /** "Ask about this": the Winston hand-off in Insights, the helper's topic elsewhere. Absent hides the button. */
  onAsk?: (mark: Mark) => void
  /** Filter the page from a mark (Insights). */
  onPick?: (mark: Mark) => void
  picked?: string | null
  /** The same action button the row below carries; a picture changes nothing by itself. */
  action?: (mark: Mark) => ReactNode
  /** A headline picture may be taller and can be folded away. */
  headline?: boolean
  /** A slider with step and Play over the marks' dates. */
  scrub?: boolean
  /** Show me points already worded, in place of the facts. */
  points?: readonly Point[]
  /** Inside a chart, which has its own title, table and full screen: only the picture, Show me and the detail card. */
  bare?: boolean
}

export interface FrameProps extends PictureProps {
  /** The picture's kind as drawn now (a depth picture's flat view may draw another). */
  render: (ctx: MarkContext, view: { flat: boolean; tilt: Tilt }) => ReactNode
  depth?: boolean
  tilts?: boolean
}
/** How long a row stays highlighted after Show in list. */
const FLASH_MS = 1600
/** The pace of Play (a starting value, untuned). */
const PLAY_MS = 900

const highContrast = () => typeof document !== 'undefined' && (document.documentElement.dataset.contrast === 'high' || window.matchMedia('(forced-colors: active)').matches)
const reducedMotion = () => typeof document !== 'undefined' && (document.documentElement.dataset.motion === 'reduced' || window.matchMedia('(prefers-reduced-motion: reduce)').matches)

const EXPANDS: readonly PictureKind[] = ['tiles', 'span', 'calendar', 'lanes', 'daytheatre', 'building', 'river', 'swimlanes', 'skyline', 'terrain', 'flowmap']

/** Scroll to the row below the picture, focus it and highlight it briefly. Nothing is filtered, reordered or hidden. */
function showRow(row: string): boolean {
  const el = document.getElementById(row)
  if (!el) return false
  if (!el.hasAttribute('tabindex')) el.setAttribute('tabindex', '-1')
  el.scrollIntoView({ block: 'center', behavior: reducedMotion() ? 'auto' : 'smooth' })
  el.focus({ preventScroll: true })
  el.classList.add('vis-flash')
  window.setTimeout(() => el.classList.remove('vis-flash'), FLASH_MS)
  return true
}

/**
 * The one frame around every picture (docs/visual-pages-plan.md, 3.3): choosing a mark and its detail card, Show in list, linked highlighting, the draw-in,
 * full screen, the plain list of the same values, layers, Show me and, for depth pictures, the flat view and tilt. The page's own list stays the way to act.
 */
export function PictureFrame({ data, id, facts, points: worded, onAsk, onPick, picked, action, headline, scrub, bare, render, depth, tilts }: FrameProps) {
  const domId = useId()
  const root = useRef<HTMLDivElement>(null)
  const link = useVisualLink()
  const [selection, setSelection] = useState<Selection>(NOTHING)
  const [chosen, setChosen] = useState<Mark | null>(null)
  const [focusAt, setFocusAt] = useState(0)
  const [asList, setAsList] = useState(false)
  const [full, setFull] = useState(false)
  const [tilt, setTilt] = useState<Tilt>('centre')
  const [flatPref, toggleFlat] = useFlat()
  const [folded, setFolded] = useState(() => readFlag(deviceStore(), `campus.visuals.fold.${id}`))
  const [layers, setLayers] = useState({ projected: true, today: true, target: true })
  const [upTo, setUpTo] = useState<number | null>(null)
  const [playing, setPlaying] = useState(false)
  const flat = flatPref || highContrast()

  const dates = useMemo(() => [...new Set(data.marks.flatMap((m) => (m.date ? [m.date] : [])))].sort(), [data.marks])
  const until = scrub && upTo !== null ? dates[Math.min(upTo, dates.length - 1)] : undefined
  const marks = data.marks.filter((m) => (layers.projected || !m.projected) && (!until || !m.date || m.date <= until))
  const shownData: PictureData = { ...data, marks }
  const has = { projected: data.marks.some((m) => m.projected), today: !!data.today, target: data.limit !== undefined || data.marks.some((m) => m.target != null) }

  const step = useLatest(() => {
    const at = upTo ?? 0
    if (at >= dates.length - 1) setPlaying(false)
    else setUpTo(at + 1)
  })
  useEffect(() => {
    if (!playing || reducedMotion()) return
    const timer = window.setInterval(() => step(), PLAY_MS)
    return () => window.clearInterval(timer)
  }, [playing, step])

  if (!shouldDraw(data)) return null

  const focusMark = (markId: string) => root.current?.querySelector<HTMLElement | SVGElement>(`[data-mark="${CSS.escape(markId)}"]`)?.focus()
  const open = (mark: Mark) => { setChosen(mark); setSelection((s) => choose(s, mark.id)); link.setKey(linkKey(mark)) }
  const close = () => {
    const from = chosen?.id
    setChosen(null)
    setSelection((s) => choose(s, null))
    link.setKey(null)
    if (from) focusMark(from)
  }

  const ctx: MarkContext = {
    data: shownData,
    showTarget: layers.target,
    showToday: layers.today,
    props: (mark, extraClass) => {
      const index = Math.max(0, marks.findIndex((m) => m.id === mark.id))
      const isChosen = selection.chosen === mark.id
      return {
        'data-mark': mark.id,
        'aria-label': markText(mark),
        'aria-pressed': isChosen,
        // One tab stop per picture; the arrow keys move between marks.
        tabIndex: index === Math.min(focusAt, marks.length - 1) ? 0 : -1,
        className: ['vis-mark', stateClass(mark), extraClass, isChosen || sameKey(mark, link.key) || picked === mark.id ? 'is-lit' : ''].filter(Boolean).join(' '),
        onClick: () => (isChosen ? close() : open(mark)),
        onKeyDown: (e: KeyboardEvent<Element>) => {
          if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); open(mark); return }
          if (e.key === 'Escape' && chosen) { e.preventDefault(); e.stopPropagation(); close(); return }
          const next = nextIndex(e.key, index, marks.length)
          if (next === null) return
          e.preventDefault()
          setFocusAt(next)
          focusMark(marks[next]!.id)
        },
        onFocus: () => setFocusAt(index),
        onPointerEnter: () => link.setKey(linkKey(mark)),
        onPointerLeave: () => link.setKey(chosen ? linkKey(chosen) : null),
      }
    },
  }

  const pinned = selection.pinned.flatMap((p) => data.marks.find((m) => m.id === p) ?? [])
  const points = worded ?? showMePoints(facts ?? factsFromMarks(data.marks))
  const spot = (markId: string | null) => {
    const m = data.marks.find((x) => x.id === markId)
    link.setKey(m ? linkKey(m) : null)
  }

  const toggle = (on: boolean, set: (v: boolean) => void, key: string) => () => { set(!on); writeFlag(deviceStore(), key, !on) }

  const body = (
    <div ref={root} className={`vis__body vis__body--${data.kind} vis--draw`}>
      {asList ? (
        <ul className="vis-list">{marks.map((m) => <li key={m.id}><strong>{m.label}</strong>{markFacts(m).length > 0 && `: ${markFacts(m).join(', ')}`}</li>)}</ul>
      ) : render(ctx, { flat, tilt })}
    </div>
  )

  const tools = (
    <div className="vis__tools">
      {!bare && <Button icon={asList ? Images : List} variant="tertiary" className="btn--small" aria-pressed={asList} onClick={() => setAsList(!asList)}>{asList ? 'View as picture' : 'View as list'}</Button>}
      {depth && !bare && <Button icon={Layers} variant="tertiary" className="btn--small" aria-pressed={flatPref} onClick={toggleFlat}>Flat view</Button>}
      {!full && !bare && EXPANDS.includes(data.kind) && <Button icon={Maximize2} variant="tertiary" className="btn--small" onClick={() => setFull(true)}>Full screen</Button>}
      {tilts && !flat && !asList && ([-1, 1] as const).map((by) => (
        <Button key={by} icon={by < 0 ? ChevronLeft : ChevronRight} variant="tertiary" className="btn--small" aria-disabled={tiltStep(tilt, by) === tilt} onClick={() => setTilt(tiltStep(tilt, by))}>{TILT_LABELS[tiltStep(tilt, by)]}</Button>
      ))}
      {(['projected', 'today', 'target'] as const).filter((l) => has[l]).map((l) => (
        <Button key={l} icon={layers[l] ? Eye : EyeOff} variant="tertiary" className="btn--small" aria-pressed={layers[l]} onClick={() => setLayers({ ...layers, [l]: !layers[l] })}>{l}</Button>
      ))}
    </div>
  )

  const scrubber = scrub && dates.length > 1 && (
    <div className="vis__scrub">
      {/* With motion reduced there is nothing to play: the slider steps through the same dates. */}
      {!reducedMotion() && <Button icon={playing ? Pause : Play} variant="secondary" className="btn--small" onClick={() => { if (!playing && (upTo === null || upTo >= dates.length - 1)) setUpTo(0); setPlaying(!playing) }}>{playing ? 'Pause' : 'Play'}</Button>}
      <input type="range" min={0} max={dates.length - 1} value={upTo ?? dates.length - 1} aria-label={`Show up to a date on ${data.title}`} aria-valuetext={dayText(dates[upTo ?? dates.length - 1]!)}
        onChange={(e) => { setPlaying(false); setUpTo(Number(e.target.value)) }} />
      <span className="vis__until">Up to {dayText(dates[upTo ?? dates.length - 1]!)}</span>
    </div>
  )

  const card = chosen && (
    // Escape closes the card from any of its controls.
    // oxlint-disable-next-line jsx-a11y/no-noninteractive-element-interactions
    <section className="vis-card" aria-live="polite" aria-label={`About ${chosen.label}`} onKeyDown={(e) => { if (e.key === 'Escape') { e.stopPropagation(); close() } }}>
      <h4 className="vis-card__title">{chosen.label}</h4>
      <ul className="vis-card__facts">{markFacts(chosen).map((f, i) => <li key={i}>{f}</li>)}</ul>
      <div className="vis-card__actions">
        {chosen.row && <Button icon={ArrowDown} variant="secondary" className="btn--small" onClick={() => showRow(chosen.row!)}>Show in list</Button>}
        {chosen.href && <Link className="btn btn--secondary btn--small" to={chosen.href}><ArrowRight aria-hidden="true" focusable="false" className="btn__icon" />Open</Link>}
        {action?.(chosen)}
        {onPick && <Button icon={ArrowRight} variant="secondary" className="btn--small" onClick={() => onPick(chosen)}>Filter the page</Button>}
        <Button icon={selection.pinned.includes(chosen.id) ? PinOff : Pin} variant="tertiary" className="btn--small" onClick={() => setSelection((s) => togglePin(s, chosen.id))}>{selection.pinned.includes(chosen.id) ? 'Unpin' : 'Compare'}</Button>
        {onAsk && <Button icon={MessageCircleQuestion} variant="tertiary" className="btn--small" onClick={() => onAsk(chosen)}>Ask about this</Button>}
        <Button icon={X} variant="tertiary" className="btn--small" onClick={close}>Close</Button>
      </div>
    </section>
  )

  const compare = pinned.length > 0 && (
    <section className="vis-compare" aria-label="Pinned to compare">
      {pinned.map((m) => (
        <div key={m.id} className="vis-compare__item">
          <strong>{m.label}</strong>
          <ul className="vis-card__facts">{markFacts(m).map((f, i) => <li key={i}>{f}</li>)}</ul>
          <Button icon={PinOff} variant="tertiary" className="btn--small" onClick={() => { setSelection((s) => togglePin(s, m.id)); focusMark(m.id) }}>Unpin</Button>
        </div>
      ))}
    </section>
  )

  if (bare) {
    return (
      <div className={flat ? 'vis-bare vis vis--flat' : 'vis-bare vis'}>
        {points.length > 0 && <ShowMe id={id} points={points} onSpot={spot} />}
        {body}
        {card}
        {compare}
        {(tilts || has.today) && tools}
      </div>
    )
  }

  return (
    <figure className={['vis', headline ? 'vis--headline' : '', flat ? 'vis--flat' : ''].filter(Boolean).join(' ')} aria-labelledby={`${domId}-t`} aria-describedby={`${domId}-d`}>
      <div className="vis__head">
        <figcaption id={`${domId}-t`} className="vis__title">{data.title}</figcaption>
        {headline && <Button icon={folded ? ChevronsUpDown : ChevronsDownUp} variant="tertiary" className="btn--small" aria-expanded={!folded} onClick={toggle(folded, setFolded, `campus.visuals.fold.${id}`)}>{folded ? 'Show picture' : 'Hide picture'}</Button>}
      </div>
      <p id={`${domId}-d`} className="visually-hidden">{describePicture(data)}</p>
      {!(headline && folded) && (
        <>
          {points.length > 0 && <ShowMe id={id} points={points} onSpot={spot} />}
          {!full && body}
          {!full && scrubber}
          {!full && card}
          {!full && compare}
          {tools}
        </>
      )}
      {full && <Dialog title={data.title} subtext="The same picture, larger. Press Escape to close." icon={Maximize2} onClose={() => setFull(false)}><div className="vis vis--full">{body}{scrubber}{card}{compare}</div></Dialog>}
    </figure>
  )
}
