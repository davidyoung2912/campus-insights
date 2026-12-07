import { useMemo } from 'react'
import { Link, useSearchParams } from 'react-router'
import { contextSummary } from '../../../shared/context/contextModel'
import { ChartColumn } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { viewFrom, type PerformanceView } from '../logic/pages'
import { scenarioChoices } from '../logic/scenarios'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { RentalCards } from './RentalCards'
import { ScenarioSwitcher } from './ScenarioSwitcher'

const VIEWS: readonly { key: PerformanceView; label: string; subtext: string }[] = [
  { key: 'leasing', label: 'Leasing', subtext: 'Leasing pace, occupancy and funnel' },
  { key: 'regional', label: 'Regional briefing', subtext: 'Regional pace, occupancy and property comparison' },
]

/**
 * Performance: the leasing analyst workspace and the regional manager briefing, one composite call per view. The term, scope and comparison are the
 * context bar's; nothing is calculated here. A regional manager opens the regional view first; `?view=` chooses either.
 */
export default function PerformanceScreen() {
  const { filters, activePersona, selection, setSelection } = useWorkspace()
  const [params] = useSearchParams()
  const view = viewFrom(params.get('view'), activePersona)
  const result = useDashboard(view)
  const current = VIEWS.find((v) => v.key === view) ?? VIEWS[0]
  const choices = useMemo(() => scenarioChoices(filters?.properties ?? []), [filters])
  const subtext = selection && filters ? `${current.subtext} · ${contextSummary(selection, filters)}` : current.subtext

  return (
    <>
      <PageHeader title="Performance" subtext={subtext} icon={ChartColumn} />
      <div className="page">
        <nav aria-label="Performance views" className="subnav">
          {VIEWS.map((v) => <Link key={v.key} to={`/performance?view=${v.key}`} replace aria-current={v.key === view ? 'page' : undefined} className="subnav__link">{v.label}</Link>)}
        </nav>
        <DashboardBody result={result} label={`the ${current.label.toLowerCase()} dashboard`} />
        <RentalCards />
        {selection && choices.some((c) => c.propertyId) && (
          <ScenarioSwitcher choices={choices} propertyId={selection.propertyId} onPick={(propertyId) => setSelection({ ...selection, propertyId, regionId: filters?.properties.find((p) => p.propertyId === propertyId)?.regionId })} onClear={() => setSelection({ ...selection, propertyId: undefined })} />
        )}
      </div>
    </>
  )
}
