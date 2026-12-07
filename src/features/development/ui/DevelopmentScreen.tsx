import { contextSummary } from '../../../shared/context/contextModel'
import { HardHat } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ProjectWork } from './ProjectWork'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'

/**
 * Capital projects: cost against the approved budget and critical-milestone slip, in one composite call. A project appears only for people granted that project; the basis (forecast at
 * completion is a floor) is printed in the briefing widget.
 */
export default function DevelopmentScreen() {
  const { filters, selection } = useWorkspace()
  const result = useDashboard('development')
  const base = 'Capital project cost and schedule'
  return (
    <>
      <PageHeader title="Projects" subtext={selection && filters ? `${base} · ${contextSummary(selection, filters)}` : base} icon={HardHat} />
      <div className="page">
        <DashboardBody exportPage="development" result={result} label="the capital projects workspace" />
        <ScenarioSwitcher area="development" />
        <ProjectWork />
      </div>
    </>
  )
}
