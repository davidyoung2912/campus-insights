import { Button } from './Button'
import { Dialog } from './Dialog'
import { Sparkles } from './icons'

/** First-run welcome: what this is, that it is fictional, and where to find help. Shown once per device; Help has the same words at any time. */
export function WelcomeDialog({ onClose }: { onClose: () => void }) {
  return (
    <Dialog title="Welcome to Campus Insights" subtext="Student-housing operating intelligence, over fictional data" icon={Sparkles} onClose={onClose}>
      <div className="stack">
        <p>Campus Insights shows how a student-housing portfolio is leasing and filling its beds, in one place, with the same definitions for everyone.</p>
        <ul>
          <li><strong>Everything here is fictional.</strong> The properties, universities, people and figures are synthetic. Nothing describes a real company.</li>
          <li><strong>Each figure says where it stands.</strong> Labels such as Stale, Partial and Unavailable tell you how far to trust it. A missing value is never shown as zero.</li>
          <li><strong>Help is always in the top bar.</strong> It explains the labels and works without a connection.</li>
        </ul>
        <p><Button onClick={onClose}>Get started</Button></p>
      </div>
    </Dialog>
  )
}
