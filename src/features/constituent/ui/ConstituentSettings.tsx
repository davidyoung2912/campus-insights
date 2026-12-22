import { Card } from '../../../shared/ui/Card'
import { DisplayControls } from '../../../shared/ui/DisplayControls'
import { Settings } from '../../../shared/ui/icons'
import { tipKey } from '../../../domain/constituentApps/tipKey'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useConstituent } from '../hooks/constituentContext'

/** Display settings for Campus Family, Crew, Leasing and Connect: text size, theme, contrast and motion, kept on this device only (the same controls as the other apps). */
export default function ConstituentSettings() {
  const { app, profile } = useConstituent()
  return (
    <>
      <PageHeader title="Display settings" subtext="Text size, colours and motion on this device" icon={Settings} back tipId={tipKey(app, profile.code, 'me', 'settings')} />
      <div className="page"><Card><DisplayControls /></Card></div>
    </>
  )
}
