import { Compass } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { BaselineSection } from './BaselineSection'
import { VersionsSection } from './VersionsSection'

/** Analysis: baseline forecasts for the selected scope and the review and publication of forecast versions. Scenarios and the accuracy report are added in Phase 13b. */
export default function ForecastScreen() {
  return (
    <>
      <PageHeader title="Analysis" subtext="Forecasts, versions and what-if scenarios" icon={Compass} />
      <div className="page">
        <BaselineSection />
        <VersionsSection />
      </div>
    </>
  )
}
