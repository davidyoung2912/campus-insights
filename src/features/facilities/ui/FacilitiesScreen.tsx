import { contextSummary } from '../../../shared/context/contextModel'
import { Wrench } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'

/**
 * Facilities: the work-order backlog and SLA, unit turns and future availability exposure, in one composite call. The period, the SLA targets and the basis are the
 * server's and are printed in the basis widget; nothing here calculates.
 */
export default function FacilitiesScreen() {
  const { filters, selection } = useWorkspace()
  const result = useDashboard('facilities')
  const base = 'Work orders, unit turns and availability exposure'
  return (
    <>
      <PageHeader title="Facilities" subtext={selection && filters ? `${base} · ${contextSummary(selection, filters)}` : base} icon={Wrench} />
      <div className="page">
        <DashboardBody exportPage="facilities" result={result} label="the facilities workspace" />
        <ScenarioSwitcher area="facilities" />
      </div>
    </>
  )
}
