import { useId, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import { Button } from '../ui/Button'
import { ArrowRight, type LucideIcon } from '../ui/icons'

export interface IntroSection { label: string; icon: LucideIcon; content: ReactNode }

/**
 * An introduction split into parts, one shown at a time, with a row of buttons to move between them and a "Next" button under each part. Every panel stays in the document,
 * so printing shows them all. Arrow keys, Home and End move between the buttons.
 */
export function IntroSections({ sections }: { sections: readonly IntroSection[] }) {
  const id = useId()
  const [at, setAt] = useState(0)
  const list = useRef<HTMLDivElement>(null)
  const show = (i: number) => {
    setAt(i)
    list.current?.querySelectorAll<HTMLButtonElement>('[role="tab"]')[i]?.focus()
  }
  const onKey = (e: KeyboardEvent) => {
    const n = sections.length
    const next = e.key === 'ArrowRight' ? (at + 1) % n : e.key === 'ArrowLeft' ? (at + n - 1) % n : e.key === 'Home' ? 0 : e.key === 'End' ? n - 1 : null
    if (next === null) return
    e.preventDefault()
    show(next)
  }
  const following = sections[at + 1]
  return (
    <div className="persona__sections">
      <div ref={list} className="persona__nav" role="tablist" aria-label="Introduction sections">
        {sections.map((s, i) => (
          <Button key={s.label} icon={s.icon} variant="secondary" role="tab" id={`${id}t${i}`} aria-controls={`${id}p${i}`} aria-selected={i === at} tabIndex={i === at ? 0 : -1} onClick={() => setAt(i)} onKeyDown={onKey}>{s.label}</Button>
        ))}
      </div>
      {sections.map((s, i) => (
        <div key={s.label} role="tabpanel" id={`${id}p${i}`} aria-labelledby={`${id}t${i}`} hidden={i !== at} className="persona__panel">{s.content}</div>
      ))}
      {following && <div className="persona__go"><Button icon={ArrowRight} variant="tertiary" onClick={() => show(at + 1)}>Next: {following.label}</Button></div>}
    </div>
  )
}
