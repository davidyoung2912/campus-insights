import { contextSummary } from '../../../shared/context/contextModel'
import { Coins, Landmark, CalendarCheck, Workflow, Lightbulb } from '../../../shared/ui/icons'
import { CollectionsForecastCard } from './CollectionsForecastCard'
import { ForecastQualityCards } from './ForecastQualityCards'
import { RelatedPages } from '../../../shared/property/RelatedPages'
import { NotesPanel } from '../../../shared/notes/ui/NotesPanel'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'

/**
 * Finance: actual against budget and forecast, the profit and loss, the NOI bridge, property NOI, account detail and receivables, in one composite call. The period, scope
 * and basis (currency, budget and forecast versions, period status, certification) are the server's and are printed in the basis widget. Select a property in the ranking
 * to drill into its profit and loss and accounts.
 */
export default function FinanceScreen() {
  const { filters, selection } = useWorkspace()
  const result = useDashboard('finance')
  const base = 'Actual, budget and forecast, with the basis of every figure'
  return (
    <>
      <PageHeader title="Finance" subtext={selection && filters ? `${base} · ${contextSummary(selection, filters)}` : base} icon={Landmark} />
      <div className="page">
        <RelatedPages pages={[{ to: '/finance/why', label: 'Why NOI moved', icon: Workflow, permission: 'FINANCE.READ' }, { to: '/planners', label: 'Planners', icon: Lightbulb, permission: 'FINANCE.READ' }, { to: '/collections', label: 'Resident collections', icon: Coins, permission: 'COLLECTIONS.WORK' }, { to: '/reviews/capital', label: 'Capital and debt', icon: Landmark, permission: 'FINANCE.READ' }, { to: '/reviews/close', label: 'Budget and close', icon: CalendarCheck, permission: 'PLAN.WORK' }]} />
        <DashboardBody exportPage="finance" result={result} label="the finance workspace" extras={{ receivables: <CollectionsForecastCard />, forecast: <ForecastQualityCards />, scenarios: <ScenarioSwitcher area="finance" /> }} />
        {selection?.propertyId && <NotesPanel anchor={{ propertyId: selection.propertyId }} heading="Notes on this property" />}
      </div>
    </>
  )
}
