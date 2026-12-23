import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useQuery } from '@tanstack/react-query'
import { getApprovals } from '../../../shared/api/expansionEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, ThumbsUp } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { QueryGate } from './WorkParts'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { approvalLanes } from '../logic/pictures'

const KIND: Record<string, string> = { DECISION_REQUEST: 'Decision', RATE_CHANGE: 'Rate change', WRITE_OFF: 'Write-off', REPORT: 'Report', STAGE_GATE: 'Stage gate', SNAPSHOT: 'Snapshot', PURCHASE_REQUEST: 'Purchase', BUDGET_MOVE: 'Campaign budget', CAPITAL_REQUEST: 'Capital request', CHANGE_ORDER: 'Change order', BUDGET: 'Budget', REQUISITION: 'Requisition', OVERTIME: 'Overtime', OVERAGE_BILLING: 'Utility overage billing', DRAW_REQUEST: 'Project draw' }

/** Everything waiting for this person's decision, in one list. The decision itself is made on the page it belongs to, with the context in front of you. */
export default function ApprovalsScreen() {
  const { owner } = useWorkspace()
  const onAsk = useAskAboutMark('Approvals')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'approvals'), queryFn: ({ signal }) => getApprovals(signal) })
  useReportRows(...LISTS.approvals, query.data?.data.items ?? [])
  return (
    <>
      <PageHeader title="Approvals" subtext="What is waiting for your decision" icon={ThumbsUp} back />
      <div className="page">
        {(query.isPending || query.isError) && <QueryGate query={query} label="your approvals" />}
        {query.isSuccess && query.data.data.items.length === 0 && <Card><p>Nothing is waiting for you.</p></Card>}
        {query.isSuccess && <Picture id="approvals" data={approvalLanes(query.data.data, (k) => KIND[k] ?? k)} onAsk={onAsk} />}
        {query.isSuccess && query.data.data.items.map((item, i) => (
          <Card key={i}>
            <h2>{item.title}</h2>
            <p><span className="badge badge--info">{KIND[item.kindCode] ?? item.kindCode}</span> {item.detail}</p>
            <p className="item__meta">Asked by {item.requestedByName} · {item.requestedAtUtc.slice(0, 10)}{item.ageDays ? ` · ${item.ageDays} days ago` : ''}{item.dueDate ? ` · due ${item.dueDate}` : ''}</p>
            {item.waiting && <p className="muted">{item.waiting}</p>}
            <div className="work-actions"><LinkButton icon={ArrowRight} to={item.route}>Open to decide</LinkButton></div>
          </Card>
        ))}
      </div>
    </>
  )
}
