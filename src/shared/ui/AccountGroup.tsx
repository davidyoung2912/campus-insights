import { useId, type ReactNode } from 'react'
import { Button } from './Button'
import { ChevronDown, ChevronUp } from './icons'

interface SectionProps {
  title: string
  blurb: string
  /** Use level 3 inside another collapsible group. */
  level?: 2 | 3
  open: boolean
  onToggle: () => void
  children: ReactNode
}

/** A titled group on a sign-in page that opens and closes with the button on its right. The title and description stay in view when it is closed. */
export function CollapsibleGroup({ title, blurb, level = 2, open, onToggle, children }: SectionProps) {
  const id = useId()
  const Heading = level === 2 ? 'h2' : 'h3'
  return (
    <section className={level === 2 ? 'signin__divided' : 'demo-accounts__group'} aria-labelledby={id + 'h'}>
      <div className="demo-accounts__head">
        <Heading id={id + 'h'}>{title}</Heading>
        <Button variant="secondary" className="demo-accounts__toggle" icon={open ? ChevronUp : ChevronDown} aria-expanded={open} aria-controls={id + 'b'} onClick={onToggle}>
          <span className="visually-hidden">{open ? 'Collapse' : 'Expand'} {title}</span>
        </Button>
      </div>
      <p>{blurb}</p>
      <div id={id + 'b'} hidden={!open}>{children}</div>
    </section>
  )
}

/** A collapsible group of demonstration accounts. The children are the list items. */
export function AccountGroup({ children, ...section }: SectionProps) {
  return (
    <CollapsibleGroup {...section}>
      <ul className="demo-accounts">{children}</ul>
    </CollapsibleGroup>
  )
}
