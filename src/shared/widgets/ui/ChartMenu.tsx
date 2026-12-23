import { useEffect, useLayoutEffect, useRef, useState, type RefObject } from 'react'
import { Link } from 'react-router'
import type { ChartSeriesInput } from '../logic/chart'
import { seriesToTsv, tableToTsv } from '../logic/chartExport'
import type { FormTable } from '../logic/forms'
import { Compass, Copy, EllipsisVertical, ImageDown, Maximize2 } from '../../ui/icons'
import { downloadPng, downloadSvg, findChartSvg } from './chartImage'

/**
 * A chart's actions in one menu button: full screen, picture download (SVG or PNG, of what is on screen with the title and theme), and copy as a table. Opens on
 * Enter or Space, closes on Escape or when focus leaves, and says what happened in a status line. The picture items are offered only when the view is drawn as SVG.
 */
export function ChartMenu({ title, figure, series, table, onExpand, digIn }: { title: string; figure: RefObject<HTMLElement | null>; series: readonly ChartSeriesInput[]; table?: FormTable; onExpand?: () => void; digIn?: string | null }) {
  const [open, setOpen] = useState(false)
  const [note, setNote] = useState('')
  const box = useRef<HTMLDivElement>(null)
  useEffect(() => {
    if (!open) return
    const out = (e: PointerEvent) => { if (box.current && !box.current.contains(e.target as Node)) setOpen(false) }
    const esc = (e: KeyboardEvent) => { if (e.key === 'Escape') { e.stopPropagation(); setOpen(false) } }
    document.addEventListener('pointerdown', out)
    document.addEventListener('keydown', esc, true)
    return () => { document.removeEventListener('pointerdown', out); document.removeEventListener('keydown', esc, true) }
  }, [open])
  // The list opens toward the start of the page by default; where the button sits near the left edge (a chart whose menu is on the left, or a narrow phone), it opens the other way instead of running off screen.
  const [flip, setFlip] = useState(false)
  const list = useRef<HTMLUListElement>(null)
  useLayoutEffect(() => {
    const l = list.current
    if (l && l.getBoundingClientRect().left < 8) setFlip(true)
  }, [open])
  const svg = () => (figure.current ? findChartSvg(figure.current) : null)
  const done = (t: string) => { setNote(t); setOpen(false) }
  const hasPicture = open && !!svg()
  return (
    <div className="chart-menu" ref={box}>
      <button type="button" className="chart-menu__button" aria-haspopup="true" aria-expanded={open} onClick={() => { setFlip(false); setOpen(!open) }}>
        <EllipsisVertical aria-hidden="true" /><span className="visually-hidden">Chart actions for {title}</span>
      </button>
      {open && (
        <ul className="chart-menu__list" ref={list} data-flip={flip || undefined} aria-label={`Actions for ${title}`}>
          {digIn && <li><Link to={digIn}><Compass aria-hidden="true" /> Dig in</Link></li>}
          {onExpand && <li><button type="button" onClick={() => { setOpen(false); onExpand() }}><Maximize2 aria-hidden="true" /> Full screen</button></li>}
          {hasPicture && <li><button type="button" onClick={() => { const s = svg(); if (s) { downloadSvg(s, title); done('Picture saved as SVG.') } }}><ImageDown aria-hidden="true" /> Download SVG</button></li>}
          {hasPicture && <li><button type="button" onClick={() => { const s = svg(); if (s) void downloadPng(s, title).then((ok) => done(ok ? 'Picture saved as PNG.' : 'The picture could not be made in this browser.')) }}><ImageDown aria-hidden="true" /> Download PNG</button></li>}
          <li><button type="button" onClick={() => { if (!navigator.clipboard) { done('Copying needs an https or localhost address.'); return } void navigator.clipboard.writeText(table ? tableToTsv(table.head, table.rows) : seriesToTsv(series)).then(() => done('Copied as a table.'), () => done('The table could not be copied.')) }}><Copy aria-hidden="true" /> Copy as table</button></li>
        </ul>
      )}
      <span className="visually-hidden" role="status" aria-live="polite">{note}</span>
    </div>
  )
}
