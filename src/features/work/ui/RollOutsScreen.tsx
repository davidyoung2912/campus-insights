import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import { getRollOut, listRollOuts } from '../../../shared/api/knowledgeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { Grid3x3 } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { problemText } from '../logic/problemText'
import { rollOutProgress } from '../logic/rollOut'
import { isGuid, words } from '../logic/workRules'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { rollOutGauges, rollOutTiles } from '../logic/pictures'

/** One piece of work across several properties, and where each one stands. */
export default function RollOutsScreen() {
  const { rollOutId } = useParams()
  if (rollOutId === undefined) return <RollOutList />
  return isGuid(rollOutId) ? <RollOutGrid id={rollOutId} /> : <NotFound />
}

const header = <PageHeader title="Roll-outs" subtext="One piece of work, several properties" back icon={Grid3x3} />

function RollOutList() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'roll-outs'), queryFn: ({ signal }) => listRollOuts(signal) })
  const rows = query.data?.data ?? []
  useReportRows(...LISTS.rollOuts, rows)
  const onAsk = useAskAboutMark('Roll-outs')
  return (
    <>
      {header}
      <div className="page">
        {query.isPending && <PageLoading label="Loading roll-outs" />}
        {query.isError && <Banner kind="warning" title="Roll-outs could not be loaded"><p>{problemText(query.error, 'loading roll-outs')}</p></Banner>}
        {query.isSuccess && rows.length === 0 && <p className="muted">No roll-outs. Start one from Work, Actions, Several properties.</p>}
        <Picture id="roll-outs" data={rollOutGauges(rows)} onAsk={onAsk} />
        {rows.map((r) => (
          <Card key={r.id}>
            <h2><Link to={`/work/roll-outs/${r.id}`}>{r.title}</Link></h2>
            <p className="item__meta"><span>{rollOutProgress(r)}</span><span>Lead: {r.isMine ? 'you' : r.leadName}</span>{r.dueDate && <span>Due {formatDate(r.dueDate)}</span>}</p>
          </Card>
        ))}
      </div>
    </>
  )
}

function RollOutGrid({ id }: { id: string }) {
  const { owner } = useWorkspace()
  const onAsk = useAskAboutMark('Roll-out')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'roll-out', { id }), queryFn: ({ signal }) => getRollOut(id, signal) })
  if (query.isPending) return <>{header}<div className="page"><PageLoading label="Loading the roll-out" /></div></>
  if (query.isError) return <>{header}<div className="page"><Banner kind="warning" title="Not available"><p>This roll-out is not available to you.</p></Banner></div></>
  const r = query.data.data
  return (
    <>
      {header}
      <div className="page">
        <Card>
          <h2>{r.summary.title}</h2>
          {r.description && <p>{r.description}</p>}
          <p className="item__meta"><span>{rollOutProgress(r.summary)}</span><span>{r.summary.code}</span></p>
        </Card>
        <Picture id="roll-out-properties" data={rollOutTiles(r.rows)} onAsk={onAsk} />
        <Card>
          <ul className="ranking__list" aria-label="Progress by property">
            {r.rows.map((row) => (
              <li className="item" key={row.actionId}>
                <p className="item__title"><Link to={`/work/actions/${row.actionId}`}>{row.propertyName}</Link></p>
                <p className="item__meta">
                  <span className={`badge badge--${row.statusCode === 'COMPLETED' ? 'good' : row.statusCode === 'BLOCKED' || row.late ? 'bad' : 'info'}`}>{words(row.statusCode)}</span>
                  {row.late && <span className="badge badge--watch">Late</span>}
                  <span>{row.ownerName ?? 'No owner yet'}</span>
                  {row.dueDate && <span>Due {formatDate(row.dueDate)}</span>}
                </p>
              </li>
            ))}
          </ul>
        </Card>
      </div>
    </>
  )
}
