import { contextSummary } from '../../../shared/context/contextModel'
import { ClipboardCheck, Telescope, Wrench, Gauge, Users, HardHat } from '../../../shared/ui/icons'
import { RelatedPages } from '../../../shared/property/RelatedPages'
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
        <RelatedPages pages={[{ to: '/turns', label: 'Turn board', icon: ClipboardCheck, permission: 'OPERATIONS.READ' }, { to: '/maintenance', label: 'Maintenance', icon: Wrench, permission: 'OPERATIONS.READ' }, { to: '/datascope', label: 'DataScope', icon: Telescope, permission: 'DATASCOPE.USE' }, { to: '/crew-review', label: 'Crew review', icon: HardHat, permission: 'OPERATIONS.READ' }, { to: '/reviews/utilities', label: 'Utilities', icon: Gauge, permission: 'OPERATIONS.READ' }, { to: '/reviews/people', label: 'Staffing', icon: Users, permission: 'OPERATIONS.READ' }]} />
        <DashboardBody exportPage="facilities" result={result} label="the facilities workspace" extras={{ scenarios: <ScenarioSwitcher area="facilities" /> }} />
      </div>
    </>
  )
}
