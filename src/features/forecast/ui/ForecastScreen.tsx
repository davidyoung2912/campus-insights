import { LinkButton } from '../../../shared/ui/Button'
import { Compass } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { canUseAssistant } from '../../../shared/workspace/access'
import { AccuracySection } from './AccuracySection'
import { BaselineSection } from './BaselineSection'
import { ScenarioSection } from './ScenarioSection'
import { VersionsSection } from './VersionsSection'
import { SectionedPage } from '../../../shared/sections/SectionedPage'

/** Analysis: baseline forecasts for the selected scope and the review and publication of forecast versions. Below them: the accuracy report on published versions and the hypothetical scenario workbench. */
export default function ForecastScreen() {
  const { user } = useWorkspace()
  return (
    <>
      <PageHeader title="Analysis" subtext="Forecasts, versions and what-if scenarios" icon={Compass} />
      <div className="page">
        {canUseAssistant(user?.permissions ?? []) && <LinkButton to="/me/winston" variant="secondary" icon={Compass}>Ask Winston a question</LinkButton>}
        <SectionedPage page="analysis" items={[
          { id: 'baseline', title: 'Baseline forecast', icon: 'baseline', bare: true, node: <BaselineSection /> },
          { id: 'versions', title: 'Forecast versions', icon: 'versions', bare: true, node: <VersionsSection /> },
          { id: 'accuracy', title: 'Accuracy', icon: 'accuracy', bare: true, node: <AccuracySection /> },
          { id: 'scenarios', title: 'Scenarios', icon: 'scenarios', bare: true, node: <ScenarioSection /> },
        ]} />
      </div>
    </>
  )
}
