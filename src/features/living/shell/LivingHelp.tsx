import { Dialog } from '../../../shared/ui/Dialog'
import { CircleHelp } from '../../../shared/ui/icons'
import { helpFor } from '../domain/livingCopy'

/** The help sheet reachable from the top bar. It needs no network. */
export function LivingHelp({ pathname, pageKey, onClose }: { pathname: string; pageKey: string | undefined; onClose: () => void }) {
  return (
    <Dialog title="Help" subtext="What this page is for and where to find your way" icon={CircleHelp} onClose={onClose}>
      <div className="stack">
        <section className="card card--info" aria-labelledby="lv-help-demo-h">
          <h3 id="lv-help-demo-h">About this demonstration</h3>
          <p>Campus Living is a standalone demonstration. Every person, building, date and figure is fictional. Nothing here describes a real company.</p>
        </section>
        <section aria-labelledby="lv-help-page-h">
          <h3 id="lv-help-page-h">This page</h3>
          <p>{helpFor(pathname, pageKey)}</p>
        </section>
        <section aria-labelledby="lv-help-nav-h">
          <h3 id="lv-help-nav-h">Finding your way</h3>
          <p>The tabs follow your lease. Me, then All sections, lists every page you can open. A page marked Preview or Planned is not working yet.</p>
        </section>
        <section aria-labelledby="lv-help-ask-h">
          <h3 id="lv-help-ask-h">Who to ask</h3>
          <p>Ask the person who runs this demo. When you report a problem, include the reference code shown with the error.</p>
        </section>
      </div>
    </Dialog>
  )
}
