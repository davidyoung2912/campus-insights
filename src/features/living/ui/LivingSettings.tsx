import { Card } from '../../../shared/ui/Card'
import { DisplayControls } from '../../../shared/ui/DisplayControls'
import { Settings } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'

/** Display settings: text size, theme, contrast and motion, kept on this device only (the same controls as Campus Insights). */
export default function LivingSettings() {
  return (
    <>
      <PageHeader title="Display settings" subtext="Text size, colours and motion on this device" icon={Settings} back />
      <div className="page"><Card><DisplayControls /></Card></div>
    </>
  )
}
