import { createElement, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { contextSummary } from '../../../shared/context/contextModel'
import { Coins, ChartColumn, TrendingUp, MapPin, Workflow, type LucideIcon } from '../../../shared/ui/icons'
import { RelatedPages } from '../../../shared/property/RelatedPages'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { viewFrom, type PerformanceView } from '../logic/pages'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { TrendWindow } from '../../../shared/widgets/ui/TrendWindow'
import { trendOverride } from '../../../shared/widgets/logic/trendWindow'
import { RentalCards } from './RentalCards'
import { ProspectFunnelCard } from './ProspectFunnelCard'
import { RegionInventoryCard } from './RegionInventoryCard'
import { RankingSkyline } from '../../../shared/widgets/ui/RankingSkyline'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'

const VIEW_ICONS: Record<PerformanceView, LucideIcon> = { leasing: TrendingUp, regional: MapPin }

const VIEWS: readonly { key: PerformanceView; label: string; subtext: string }[] = [
  { key: 'leasing', label: 'Leasing', subtext: 'Leasing pace, occupancy and funnel' },
  { key: 'regional', label: 'Regional briefing', subtext: 'Regional pace, occupancy and property comparison' },
]

/**
 * Performance: the leasing analyst workspace and the regional manager briefing, one composite call per view. The term, scope and comparison are the
 * context bar's; nothing is calculated here. A regional manager opens the regional view first; `?view=` chooses either.
 */
export default function PerformanceScreen() {
  const { filters, activePersona, selection } = useWorkspace()
  const [params] = useSearchParams()
  const view = viewFrom(params.get('view'), activePersona)
  const [trendMonths, setTrendMonths] = useState(12)
  const result = useDashboard(view, trendOverride(trendMonths))
  const current = VIEWS.find((v) => v.key === view) ?? VIEWS[0]
  const subtext = selection && filters ? `${current.subtext} · ${contextSummary(selection, filters)}` : current.subtext

  return (
    <>
      <PageHeader title="Performance" subtext={subtext} icon={ChartColumn} />
      <div className="page">
        <nav aria-label="Performance views" className="subnav">
          {VIEWS.map((v) => <Link key={v.key} to={`/performance?view=${v.key}`} replace aria-current={v.key === view ? 'page' : undefined} className="subnav__link">{createElement(VIEW_ICONS[v.key], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{v.label}</Link>)}
        </nav>
        <RelatedPages pages={[{ to: '/pricing', label: 'Pricing', icon: Coins, permission: 'LEASING.READ' }, { to: '/reviews/market', label: 'Market and demand', icon: MapPin, permission: 'PORTFOLIO.READ' }, { to: '/finance/why', label: 'Why NOI moved', icon: Workflow, permission: 'FINANCE.READ' }]} />
        <TrendWindow months={trendMonths} onChange={setTrendMonths} />
        {result.query.data && <RankingSkyline id="performance-skyline" data={result.query.data.data} asOfUtc={result.query.data.meta?.asOfUtc} />}
        <DashboardBody result={result} label={`the ${current.label.toLowerCase()} dashboard`} extras={{ ...(view === 'leasing' ? { funnel: <ProspectFunnelCard /> } : result.filters ? { occupancy: <RegionInventoryCard filters={result.filters} /> } : {}), renewals: <RentalCards />, scenarios: <ScenarioSwitcher area="leasing" /> }} />
      </div>
    </>
  )
}
