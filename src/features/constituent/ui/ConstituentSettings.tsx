import { Card } from '../../../shared/ui/Card'
import { DisplayControls } from '../../../shared/ui/DisplayControls'
import { Settings } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'

/** Display settings for Campus Family, Crew, Leasing and Connect: text size, theme, contrast and motion, kept on this device only (the same controls as the other apps). */
export default function ConstituentSettings() {
  return (
    <>
      <PageHeader title="Display settings" subtext="Text size, colours and motion on this device" icon={Settings} back />
      <div className="page"><Card><DisplayControls /></Card></div>
    </>
  )
}
