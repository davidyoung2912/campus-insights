import { useEffect } from 'react'
import { tiltFor } from './cardTilt'

const CARD = '.kpi'

/** One delegated listener: a chart or KPI card turns a few degrees toward a mouse pointer and a light patch follows it. Mouse only; off under Reduce motion. */
export function useCardTilt(): void {
  useEffect(() => {
    if (!window.matchMedia('(hover: hover) and (pointer: fine)').matches) return
    let current: HTMLElement | null = null
    let frame = 0
    const clear = (el: HTMLElement | null) => { el?.style.removeProperty('--tilt-rx'); el?.style.removeProperty('--tilt-ry'); el?.style.removeProperty('--tilt-mx'); el?.style.removeProperty('--tilt-my') }
    const move = (e: PointerEvent) => {
      if (e.pointerType !== 'mouse') return
      const card = (e.target as Element | null)?.closest<HTMLElement>(CARD) ?? null
      if (card !== current) { clear(current); current = card }
      if (!card || document.documentElement.dataset.motion === 'reduced') return
      cancelAnimationFrame(frame)
      frame = requestAnimationFrame(() => {
        const r = card.getBoundingClientRect()
        const t = tiltFor(e.clientX - r.left, e.clientY - r.top, r.width, r.height)
        card.style.setProperty('--tilt-rx', t.rx + 'deg'); card.style.setProperty('--tilt-ry', t.ry + 'deg')
        card.style.setProperty('--tilt-mx', t.mx + '%'); card.style.setProperty('--tilt-my', t.my + '%')
      })
    }
    const leave = () => { cancelAnimationFrame(frame); clear(current); current = null }
    document.addEventListener('pointermove', move, { passive: true })
    document.addEventListener('pointerleave', leave)
    return () => { document.removeEventListener('pointermove', move); document.removeEventListener('pointerleave', leave); cancelAnimationFrame(frame); clear(current) }
  }, [])
}
