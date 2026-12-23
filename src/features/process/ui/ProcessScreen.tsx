import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { getProcessTime } from '../../../shared/api/insightEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ProcessView } from '../../../shared/api/types'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { Gauge } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatDate } from '../../../shared/widgets/logic/format'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { processMap } from '../logic/pictures'
import { days, stepRows, STEP_COLUMNS } from '../logic/processTime'

/** Where the company's time goes (industry expansion V6d): each path by step and team, where it waits and how often it comes back. Never by person. */
export default function ProcessScreen() {
  const { owner, filters, selection } = useWorkspace()
  const [propertyId, setPropertyId] = useState(selection?.propertyId ?? '')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'process-time', { propertyId }), queryFn: ({ signal }) => getProcessTime(propertyId || undefined, signal) })
  const data = query.data?.data
  return (
    <>
      <PageHeader title="Where Time Goes" subtext="Days by step and team, where work waits and how often it comes back" back icon={Gauge} />
      <div className="page">
        <SelectField label="Property" value={propertyId} emptyLabel="All your properties" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
        {query.isPending && <p role="status">Loading the figures</p>}
        {query.isError && <p role="alert">The figures could not be loaded.</p>}
        {data && data.processes.length === 0 && <p role="status">No dated steps to show.</p>}
        {data?.processes.map((p) => <Process key={p.process} process={p} />)}
        {data && <p className="muted">{data.basis}</p>}
      </div>
    </>
  )
}

function Process({ process }: { process: ProcessView }) {
  const change = process.change
  const onAsk = useAskAboutMark('Where Time Goes')
  return (
    <Card>
      <h2>{process.title}</h2>
      <p className="item__meta">
        <span>Middle case: {days(process.medianCaseDays)}</span>
        <span>{process.finishedCases} of {process.cases} finished</span>
        {typeof process.returnShare === 'number' && <span>{Math.round(process.returnShare * 100)}% came back</span>}
      </p>
      {change && (
        <p>
          {change.description}, from {formatDate(change.changeDate)}. Before: {days(change.beforeMedianDays)} ({change.beforeCases} cases). Since: {days(change.afterMedianDays)} ({change.afterCases} cases).
        </p>
      )}
      <Picture id={`process-${process.process}`} data={processMap(process)} onAsk={onAsk} />
      <ManagedTable tableId={`process-${process.process}`} title={`${process.title} by step`} headingLevel={3} columns={STEP_COLUMNS} rows={stepRows(process)} guideOnly />
    </Card>
  )
}
