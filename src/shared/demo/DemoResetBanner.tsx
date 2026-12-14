import { Banner } from '../ui/Banner'
import { resetView } from './resetStatus'
import { useDemoStatus } from './useDemoStatus'

/** Says so on the sign-in page when the demonstration data is being rebuilt (or was, a moment ago, or failed), so nobody wonders why signing in does not work. Quiet otherwise. */
export function DemoResetBanner() {
  const status = useDemoStatus(true)
  const view = resetView(status.data?.data)
  if (!view) return null
  return (
    <div className="page__section">
      <Banner kind={view.tone} title={view.title}>
        {view.text}
        {view.percent !== null && <progress className="living-progress" max={100} value={view.percent} aria-label="Reset progress" />}
      </Banner>
    </div>
  )
}
