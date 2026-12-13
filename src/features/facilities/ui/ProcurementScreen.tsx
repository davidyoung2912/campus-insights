import { contextSummary } from '../../../shared/context/contextModel'
import { ShoppingCart, ClipboardCheck, Gauge } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { RelatedPages } from '../../../shared/property/RelatedPages'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'

/**
 * Procurement: vendor spend concentration and SLA, utility cost and controllable expense variance, in one composite call. The basis (completed work orders stand in for vendor spend;
 * only closed months count for expenses) is the server's and is printed in the briefing widget.
 */
export default function ProcurementScreen() {
  const { filters, selection } = useWorkspace()
  const result = useDashboard('procurement')
  const base = 'Vendor spend, SLA and expense control'
  return (
    <>
      <PageHeader title="Procurement" subtext={selection && filters ? `${base} · ${contextSummary(selection, filters)}` : base} icon={ShoppingCart} />
      <div className="page">
        <DashboardBody exportPage="procurement" result={result} label="the procurement workspace" extras={{ scenarios: <ScenarioSwitcher area="procurement" /> }} />
        <RelatedPages pages={[{ to: '/reviews/contracts', label: 'Contracts and purchasing', icon: ClipboardCheck, permission: 'FINANCE.READ' }, { to: '/reviews/utilities', label: 'Utilities', icon: Gauge, permission: 'OPERATIONS.READ' }]} />
      </div>
    </>
  )
}
