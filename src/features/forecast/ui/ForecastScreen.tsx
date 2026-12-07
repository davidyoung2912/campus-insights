import { LinkButton } from '../../../shared/ui/Button'
import { Compass } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { canUseAssistant } from '../../../shared/workspace/access'
import { AccuracySection } from './AccuracySection'
import { BaselineSection } from './BaselineSection'
import { ScenarioSection } from './ScenarioSection'
import { VersionsSection } from './VersionsSection'

/** Analysis: baseline forecasts for the selected scope and the review and publication of forecast versions. Below them: the accuracy report on published versions and the hypothetical scenario workbench. */
export default function ForecastScreen() {
  const { user } = useWorkspace()
  return (
    <>
      <PageHeader title="Analysis" subtext="Forecasts, versions and what-if scenarios" icon={Compass} />
      <div className="page">
        {canUseAssistant(user?.permissions ?? []) && <LinkButton to="/me/assistant" variant="secondary" icon={Compass}>Ask the assistant a question</LinkButton>}
        <BaselineSection />
        <VersionsSection />
        <AccuracySection />
        <ScenarioSection />
      </div>
    </>
  )
}
