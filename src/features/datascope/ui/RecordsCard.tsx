import { useEffect, useRef } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { drillThroughDataScope } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeAnalysisSpec } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { recordColumns, recordRows, recordText } from '../../../shared/widgets/logic/recordTable'
import { safeRoute } from '../../../shared/widgets/logic/widgetModel'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import type { PickedCell } from './Pivot'

interface RecordsProps { spec: DataScopeAnalysisSpec; measure: { code: string; label: string }; picked: PickedCell; onClose: () => void }

/** The rows behind one figure, under the answer. The server reads them in the person's own access and links each to its record page. */
export function RecordsCard({ spec, measure, picked, onClose }: RecordsProps) {
  const { owner } = useWorkspace()
  const request = { spec, measure: measure.code, cell: picked.filters ?? [] }
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope-records', JSON.stringify(request)), queryFn: ({ signal }) => drillThroughDataScope(request, signal) })
  const data = query.data?.data
  const heading = useRef<HTMLHeadingElement>(null)
  // The card appears below the figure that was chosen, so it is brought to the person.
  useEffect(() => { heading.current?.focus() }, [picked])
  const where = picked.members.length === 0 ? 'the total' : picked.members.map((m) => m.label).join(', ')

  return (
    <Card labelledBy="ds-records">
      <h2 id="ds-records" ref={heading} tabIndex={-1}>Records behind {measure.label.toLowerCase()}: {where}</h2>
      {(spec.compare || spec.lens) && <p className="muted">These are this period's records, as plain values.</p>}
      <div className="work-actions"><Button icon={X} variant="secondary" onClick={onClose}>Close the records</Button></div>
      {query.isPending && <Skeleton height="10rem" />}
      {query.isError && <Banner kind="danger" title="The records could not be read"><p>{saveProblem(query.error)}</p></Banner>}
      {data && data.total === 0 && <p>No records stand behind this figure.</p>}
      {data && data.total > 0 && (
        <ManagedTable
          tableId={`datascope-records-${data.dataset}`}
          title="Records"
          columns={recordColumns(data.columns)}
          rows={recordRows({ code: 'records', title: 'Records', ...data })}
          totalRows={data.total}
          guideOnly
          initialRows={25}
          // The first cell names the row, so it carries the link.
          renderCell={(col, row) => {
            const route = safeRoute(row.route as string | undefined)
            return col.key === 'c0' && route ? <Link to={route}>{recordText(data.columns[0]!.format, data.rows[row.index as number]!.cells[0]!)}</Link> : undefined
          }}
        />
      )}
    </Card>
  )
}
