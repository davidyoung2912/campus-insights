import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Button } from './Button'
import { RotateCcw, type LucideIcon } from './icons'
import { UNDO_MS, isSwipe } from './swipe'

interface Props {
  children: ReactNode
  /** Absent when there is nothing to do with this row; it then draws as a plain list item. */
  action?: { label: string; icon: LucideIcon; run: () => void }
}

/**
 * A list item that can be completed by swiping right on a phone, or with its button. Nothing is sent until the Undo time has passed
 * (or the person leaves the page), so a mistaken swipe costs one tap.
 */
export function SwipeItem({ children, action }: Props) {
  const [pending, setPending] = useState(false)
  const [offset, setOffset] = useState(0)
  const start = useRef<{ x: number; y: number } | null>(null)
  const waiting = useRef<{ timer: ReturnType<typeof setTimeout>; run: () => void } | null>(null)

  const begin = () => {
    if (!action || waiting.current) return
    const run = () => { waiting.current = null; action.run() }
    waiting.current = { timer: setTimeout(run, UNDO_MS), run }
    setPending(true)
  }
  const undo = () => {
    if (waiting.current) clearTimeout(waiting.current.timer)
    waiting.current = null
    setPending(false)
  }
  useEffect(() => () => {
    const left = waiting.current
    if (left) { clearTimeout(left.timer); left.run() }
  }, [])

  return (
    <li
      className="item item--swipe"
      style={offset ? { transform: `translateX(${offset}px)` } : undefined}
      onPointerDown={(e) => { if (action && e.pointerType === 'touch') start.current = { x: e.clientX, y: e.clientY } }}
      onPointerMove={(e) => { if (start.current) setOffset(Math.max(0, Math.min(140, e.clientX - start.current.x))) }}
      onPointerUp={(e) => { if (start.current && isSwipe(e.clientX - start.current.x, e.clientY - start.current.y)) begin(); start.current = null; setOffset(0) }}
      onPointerCancel={() => { start.current = null; setOffset(0) }}
    >
      {children}
      {action && (pending
        ? <p className="item__meta" role="status">{action.label}… <Button icon={RotateCcw} variant="secondary" onClick={undo}>Undo</Button></p>
        : <p className="item__meta"><Button icon={action.icon} variant="tertiary" onClick={begin}>{action.label}</Button></p>)}
    </li>
  )
}
