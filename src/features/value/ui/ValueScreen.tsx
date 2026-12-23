import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { getValueRecord, refreshValueRecord } from '../../../shared/api/insightEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { RefreshCw, Target } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { safeRoute } from '../../../shared/widgets/logic/widgetModel'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { countStairs, moneyStairs } from '../logic/pictures'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { FINDING_COLUMNS, findingRows, QUARTER_COLUMNS, quarterRows } from '../logic/valueRecord'

/** What the app was worth (industry expansion V6e): each finding found, acted on, then measured, estimated or not known. The three are never added. */
export default function ValueScreen() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.work(owner, 'value-record')
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getValueRecord(signal) })
  const refresh = useMutation({ mutationFn: refreshValueRecord, onSuccess: (result) => client.setQueryData(key, result) })
  const data = query.data?.data
  const onAsk = useAskAboutMark('Value record')
  return (
    <>
      <PageHeader title="Value Record" subtext="What each finding came to, by the quarter it was first seen" back icon={Target} />
      <div className="page">
        {query.isPending && <p role="status">Loading the record</p>}
        {query.isError && <p role="alert">The record could not be loaded.</p>}
        {data && (
          <>
            {data.canRefresh && <div className="work-actions"><Button icon={RefreshCw} variant="secondary" disabled={refresh.isPending} onClick={() => refresh.mutate()}>Update the Record</Button></div>}
            {refresh.isError && <Banner kind="warning" title="The record was not updated"><p>{saveProblem(refresh.error)}</p></Banner>}
            <Picture id="value-counts" data={countStairs(data.quarters)} onAsk={onAsk} />
            <Picture id="value-money" data={moneyStairs(data.quarters)} onAsk={onAsk} />
            <Card>
              <ManagedTable tableId="value-quarters" title="By quarter" headingLevel={2} columns={QUARTER_COLUMNS} rows={quarterRows(data.quarters)} guideOnly />
              <p className="muted">{data.basis}</p>
            </Card>
            <Card>
              <ManagedTable tableId="value-findings" title="Findings" headingLevel={2} columns={FINDING_COLUMNS} rows={findingRows(data.findings)} totalRows={data.totalFindings} guideOnly initialRows={20}
                renderCell={(col, row) => (col.key === 'title' ? <Link to={safeRoute(row.route as string) ?? '/'}>{row.title as string}</Link> : undefined)} />
            </Card>
          </>
        )}
      </div>
    </>
  )
}
