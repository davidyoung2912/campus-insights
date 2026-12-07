import { CircleAlert, CircleCheck, CircleHelp, Info, TriangleAlert } from './icons'
import { Dialog } from './Dialog'

const LEGEND = [
  { badge: 'good', icon: CircleCheck, name: 'Current', text: 'Refreshed on schedule.' },
  { badge: 'info', icon: Info, name: 'Illustrative demo data', text: 'Every figure is synthetic. This label is always on.' },
  { badge: 'watch', icon: TriangleAlert, name: 'Stale', text: 'Older than expected. Check the as-of time before relying on it.' },
  { badge: 'watch', icon: TriangleAlert, name: 'Partial', text: 'Some sources are missing, so totals may be low.' },
  { badge: 'neutral', icon: Info, name: 'Not certified', text: 'Not yet reviewed by the data owner.' },
  { badge: 'bad', icon: CircleAlert, name: 'Unavailable', text: 'No value can be worked out. It is never shown as zero.' },
] as const

/** The help sheet reachable from the top bar on every screen. It needs no network. */
export function HelpSheet({ onClose }: { onClose: () => void }) {
  return (
    <Dialog title="Help" subtext="What the labels mean and where to find your way around" icon={CircleHelp} onClose={onClose}>
      <div className="stack">
        <section className="card card--info" aria-labelledby="help-demo-h">
          <h3 id="help-demo-h">About this demonstration</h3>
          <p>Campus Insights is a standalone demonstration. Every property, university, person and figure is fictional. Nothing here describes a real company.</p>
        </section>
        <section aria-labelledby="help-trust-h">
          <h3 id="help-trust-h">What the data labels mean</h3>
          <ul className="legend">
            {LEGEND.map((l) => (
              <li key={l.name}>
                <span className={`badge badge--${l.badge}`}><l.icon aria-hidden="true" /> {l.name}</span> {l.text}
              </li>
            ))}
          </ul>
        </section>
        <section aria-labelledby="help-defs-h">
          <h3 id="help-defs-h">Definitions</h3>
          <p>Metric definitions, formulas and the data they use are shown beside each figure once the dashboards arrive.</p>
        </section>
        <section aria-labelledby="help-contact-h">
          <h3 id="help-contact-h">Who to ask</h3>
          <p>Ask the person who runs this demo. When you report a problem, include the reference code shown with the error.</p>
        </section>
      </div>
    </Dialog>
  )
}
