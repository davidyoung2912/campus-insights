import { useParams } from 'react-router'
import { Building2 } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { PropertyForecastStairs } from './PropertyForecastStairs'
import { financeOverride, isPropertyId } from '../logic/finance'

/** Property drill-down: the finance dashboard for one property. A property outside the caller's scope is answered 404 by the server and reads as not available. */
export default function FinancePropertyScreen() {
  const { propertyId } = useParams()
  if (!isPropertyId(propertyId)) return <NotFound />
  return <Detail propertyId={propertyId} />
}

function Detail({ propertyId }: { propertyId: string }) {
  const { filters } = useWorkspace()
  const result = useDashboard('finance', financeOverride(propertyId))
  const name = filters?.properties.find((p) => p.propertyId === propertyId)?.propertyName
  return (
    <>
      <PageHeader title={name ?? 'Property finance'} subtext="Profit and loss, NOI bridge and accounts for one property" back icon={Building2} />
      <div className="page">
        <PropertyForecastStairs propertyId={propertyId} />
        <DashboardBody result={result} label="the property finance detail" />
      </div>
    </>
  )
}
