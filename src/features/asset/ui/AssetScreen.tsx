import { contextSummary } from '../../../shared/context/contextModel'
import { Landmark, Workflow } from '../../../shared/ui/icons'
import { RelatedPages } from '../../../shared/property/RelatedPages'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'

/**
 * Asset management: NOI against budget, the asset watchlist and what drove the variance, in one composite call. The watchlist rule and its threshold are the server's and are
 * printed with the list.
 */
export default function AssetScreen() {
  const { filters, selection } = useWorkspace()
  const result = useDashboard('asset')
  const base = 'NOI, watchlist and variance drivers'
  return (
    <>
      <PageHeader title="Assets" subtext={selection && filters ? `${base} · ${contextSummary(selection, filters)}` : base} icon={Landmark} />
      <div className="page">
        <RelatedPages pages={[{ to: '/finance/why', label: 'Why NOI moved', icon: Workflow, permission: 'FINANCE.READ' }]} />
        <DashboardBody result={result} label="the asset management workspace" extras={{ scenarios: <ScenarioSwitcher area="asset" /> }} />
      </div>
    </>
  )
}
