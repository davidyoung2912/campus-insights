import { Dialog } from './Dialog'
import type { LucideIcon } from './icons'

interface WaitDialogProps {
  title: string
  subtext: string
  icon: LucideIcon
  /** What is happening, in a sentence or two. */
  children: string
}

/** A modal that says something is in progress and cannot be dismissed. A row of bars rises and falls under the text; the animation stops for reduced motion. */
export function WaitDialog({ title, subtext, icon, children }: WaitDialogProps) {
  return (
    <Dialog title={title} subtext={subtext} icon={icon}>
      <div role="status" aria-live="polite" className="wait">
        <p className="wait__text">{children}</p>
        <div className="wait__bars" aria-hidden="true">
          {[0, 1, 2, 3, 4, 5, 6].map((i) => <span key={i} style={{ animationDelay: `${i * 0.12}s` }} />)}
        </div>
      </div>
    </Dialog>
  )
}
