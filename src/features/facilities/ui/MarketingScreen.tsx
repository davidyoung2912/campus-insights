import { contextSummary } from '../../../shared/context/contextModel'
import { Megaphone, Users, MapPin, TrendingUp, Target } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { RelatedPages } from '../../../shared/property/RelatedPages'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'

/**
 * Marketing: spend by channel and what it bought (cost per lead, application and executed lease), in one composite call. The attribution rule is the server's and is printed in
 * the briefing widget, because a cost per lease depends on it.
 */
export default function MarketingScreen() {
  const { filters, selection } = useWorkspace()
  const result = useDashboard('marketing')
  const base = 'Channel spend and cost per lead, application and lease'
  return (
    <>
      <PageHeader title="Marketing" subtext={selection && filters ? `${base} · ${contextSummary(selection, filters)}` : base} icon={Megaphone} />
      <div className="page">
        <DashboardBody exportPage="marketing" result={result} label="the marketing workspace" extras={{ scenarios: <ScenarioSwitcher area="marketing" /> }} />
        <RelatedPages pages={[{ to: '/reviews/experience', label: 'Campaigns and residents', icon: Users, permission: 'LEASING.READ' }, { to: '/reviews/market', label: 'Market and demand', icon: MapPin, permission: 'PORTFOLIO.READ' }, { to: '/predictions', label: 'Predictions', icon: TrendingUp, permission: 'PORTFOLIO.READ' }, { to: '/value', label: 'Value record', icon: Target, permission: 'PORTFOLIO.READ' }]} />
      </div>
    </>
  )
}
