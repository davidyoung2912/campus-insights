import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { Card } from '../../../shared/ui/Card'
import { ThreadPanel } from '../../../shared/threads/ui/ThreadPanel'
import { Building2, Layers } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { FoundByMycroft } from '../../../shared/mycroft/FoundByMycroft'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { WhoHandlesButton } from '../../../shared/responsibility/WhoHandles'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { isPropertyId } from '../logic/pages'
import { InventoryMixCard } from './InventoryMixCard'
import { PinButton } from '../../../shared/compare/PinButton'
import { FollowButton } from '../../../shared/follow/FollowButton'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { TrendWindow } from '../../../shared/widgets/ui/TrendWindow'
import { trendOverride } from '../../../shared/widgets/logic/trendWindow'

/** Property detail: inventory, leasing pace, cancellation and availability for one property. Lease execution and physical occupancy are separate cards. */
export default function PropertyScreen() {
  const { propertyId } = useParams()
  if (!isPropertyId(propertyId)) return <NotFound />
  return <PropertyDetail propertyId={propertyId} />
}

function PropertyDetail({ propertyId }: { propertyId: string }) {
  const { filters } = useWorkspace()
  const [trendMonths, setTrendMonths] = useState(12)
  const result = useDashboard('property', { propertyId, ...trendOverride(trendMonths) })
  const name = filters?.properties.find((p) => p.propertyId === propertyId)?.propertyName
  return (
    <>
      <PageHeader title={name ?? 'Property'} subtext="Leasing and occupancy detail for one property" back icon={Building2} />
      <div className="page">
        <div className="work-actions">
          <PinButton propertyId={propertyId} />
          <FollowButton target={{ kindCode: 'PROPERTY', propertyId }} label="this property" />
          <FoundByMycroft propertyId={propertyId} />
          <WhoHandlesButton propertyId={propertyId} askRoute={`/performance/properties/${propertyId}`} />
        </div>
        <TrendWindow months={trendMonths} onChange={setTrendMonths} />
        <DashboardBody result={result} label="the property detail" sectionScope={propertyId} extras={{ occupancy: <InventoryMixCard propertyId={propertyId} /> }} />
        <Card>
          <ThreadPanel subjectType="PROPERTY" subjectId={propertyId} title="About this property" />
        </Card>
        <nav aria-label="Go further" className="subnav"><Link to={`/performance/properties/${propertyId}/structure`} className="subnav__link"><Building2 aria-hidden="true" focusable="false" className="btn__icon" />Structure, Targets and Records</Link><Link to={`/records/property/${propertyId}`} className="subnav__link"><Layers aria-hidden="true" focusable="false" className="btn__icon" />Everything About This Property</Link></nav>
      </div>
    </>
  )
}
