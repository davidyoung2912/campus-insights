import { useEffect, useId, useState, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { useDialog } from '../../hooks/useDialog'
import { ChevronLeft, ChevronRight, Pause, Play, X } from '../../ui/icons'
import { mayAutoAdvance, SLIDE_SECONDS, slidePosition, stepSlide } from '../logic/presentation'

export interface Slide { key: string; title: string; node: ReactNode }

const reducedMotion = () => typeof window !== 'undefined' && (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches || document.documentElement.dataset.motion === 'reduced')

/**
 * A page's widgets one at a time, full screen, for a meeting. Previous and Next always work (arrow keys too); it advances by itself every few seconds unless paused
 * or the person has asked for reduced motion. Focus is trapped, Escape and Close leave, and the current slide is announced.
 */
export function PresentationMode({ slides, onClose }: { slides: readonly Slide[]; onClose: () => void }) {
  const ref = useDialog<HTMLDivElement>(onClose)
  const titleId = useId()
  const [index, setIndex] = useState(0)
  const [paused, setPaused] = useState(false)
  const quiet = reducedMotion()
  const auto = mayAutoAdvance(paused, quiet, slides.length)
  useEffect(() => {
    if (!auto) return
    const t = window.setTimeout(() => setIndex((i) => stepSlide(i, slides.length, 1)), SLIDE_SECONDS * 1000)
    return () => window.clearTimeout(t)
  }, [auto, index, slides.length])
  const go = (d: 1 | -1) => setIndex((i) => stepSlide(i, slides.length, d))
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'ArrowRight') { e.preventDefault(); setIndex((i) => stepSlide(i, slides.length, 1)) }
      else if (e.key === 'ArrowLeft') { e.preventDefault(); setIndex((i) => stepSlide(i, slides.length, -1)) }
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [slides.length])
  const slide = slides[Math.min(index, slides.length - 1)]
  if (!slide) return null
  return createPortal(
    <div className="present" ref={ref} role="dialog" aria-modal="true" aria-labelledby={titleId} tabIndex={-1}>
      <div className="present__bar">
        <h2 id={titleId} className="present__title">{slide.title}</h2>
        <span className="present__pos muted">{slidePosition(index, slides.length)}</span>
        <div className="present__controls">
          <button type="button" className="present__btn" onClick={() => go(-1)}><ChevronLeft aria-hidden="true" /><span className="visually-hidden">Previous</span></button>
          {!quiet && slides.length > 1 && <button type="button" className="present__btn" aria-pressed={paused} onClick={() => setPaused(!paused)}>{paused ? <Play aria-hidden="true" /> : <Pause aria-hidden="true" />}<span className="visually-hidden">{paused ? 'Resume automatic advance' : 'Pause automatic advance'}</span></button>}
          <button type="button" className="present__btn" onClick={() => go(1)}><ChevronRight aria-hidden="true" /><span className="visually-hidden">Next</span></button>
          <button type="button" className="present__btn present__btn--close" onClick={onClose}><X aria-hidden="true" /><span>Close</span></button>
        </div>
      </div>
      <div className="present__stage" key={slide.key}>{slide.node}</div>
      <p className="visually-hidden" role="status" aria-live="polite">{slide.title}, {slidePosition(index, slides.length)}</p>
    </div>,
    document.body,
  )
}
