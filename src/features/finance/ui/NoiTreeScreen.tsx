import { useQuery } from '@tanstack/react-query'
import { use, useState } from 'react'
import { Link } from 'react-router'
import { getNoiTree } from '../../../shared/api/noiEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { NoiTreeData, NoiTreeNode } from '../../../shared/api/types'
import { AskFigureButton } from '../../../shared/ask/AskFigure'
import { contextSummary } from '../../../shared/context/contextModel'
import { Card } from '../../../shared/ui/Card'
import { Workflow } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { safeRoute } from '../../../shared/widgets/logic/widgetModel'
import { formatDate, formatValue, formatVariance } from '../../../shared/widgets/logic/format'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { askQuestion } from '../../../shared/visual/logic/ask'
import { Picture } from '../../../shared/visual/ui/Picture'
import { WaterfallChart } from '../../../shared/widgets/ui/WaterfallChart'
import { AskWinstonContext } from '../../../shared/winston/askContext'
import { branchesOf, noiBridgeRows, noiPoints, noiTreePicture } from '../logic/noiPictures'
import { childrenShown, noiEffect } from '../logic/noiTree'

/** The metric the figures questions are asked about: NOI against budget. */
const NOI_VARIANCE_CODE = 'FIN-007'

/** Why did NOI move (industry expansion V6b): the difference from budget, opened one level at a time. Solid lines add up; dashed ones are related, not proven. */
export default function NoiTreeScreen() {
  const { owner, selection, filters } = useWorkspace()
  const params = selection ? dashboardQuery(selection) : null
  const query = useQuery({ queryKey: queryKeys.work(owner, 'noi-tree', params ?? {}), queryFn: ({ signal }) => getNoiTree(params!, signal), enabled: !!params })
  const data = query.data?.data
  const base = 'NOI against budget, opened down to accounts'
  return (
    <>
      <PageHeader title="Why NOI Moved" subtext={selection && filters ? `${base} · ${contextSummary(selection, filters)}` : base} back icon={Workflow} />
      <div className="page">
        {query.isPending && <p role="status">Loading the figures</p>}
        {query.isError && <p role="alert">The figures could not be loaded.</p>}
        {data && !data.root && <p role="status">There is no approved budget or no ledger for this period, so the difference is not known.</p>}
        {data?.root && <NoiPictures data={data} root={data.root} />}
        {data?.root && (
          <Card>
            <p className="muted">
              {formatDate(data.basis.periodStart)} to {formatDate(data.basis.periodEnd)}. Actual {formatValue(data.root.actual, 'CURRENCY')}, budget {formatValue(data.root.budget, 'CURRENCY')}.
              Each part shows what it did to NOI. These are measured differences, never causes.
              {data.reconciles ? '' : ` ${formatValue(data.unexplained, 'CURRENCY')} is not explained by the parts.`}
            </p>
            <ul className="noi-tree"><Node node={data.root} open /></ul>
          </Card>
        )}
      </div>
    </>
  )
}

/** The tree as raised blocks, one branch open at a time, and the same parts as a bridge. The list below carries every figure. */
function NoiPictures({ data, root }: { data: NoiTreeData; root: NoiTreeNode }) {
  const ask = use(AskWinstonContext)
  const branches = branchesOf(root)
  const [open, setOpen] = useState<string | null>(null)
  const tree = noiTreePicture(data, root, open)
  return (
    <>
      {branches.length > 0 && (
        <div className="work-actions" role="group" aria-label="Open a branch">
          {branches.map((b) => (
            <button key={b} type="button" className="chip" aria-pressed={open === b} onClick={() => setOpen(open === b ? null : b)}>
              <Workflow className="btn__icon" aria-hidden="true" />{b}
            </button>
          ))}
        </div>
      )}
      <Picture id="noi-tree" data={tree} points={noiPoints(tree)} headline onAsk={ask ? (mark) => ask({ question: askQuestion(tree.title, mark) }) : undefined} />
      <Card>
        <h2>Budget to actual</h2>
        <WaterfallChart rows={noiBridgeRows(data, root)} />
      </Card>
    </>
  )
}

function Node({ node, open = false }: { node: NoiTreeNode; open?: boolean }) {
  const summary = (
    <>
      <span className="noi-tree__label">{node.label}</span>
      <span className="noi-tree__figure">{formatVariance(node.impact, 'CURRENCY')} <span className="muted">{noiEffect(node.favorability)}</span></span>
    </>
  )
  const detail = (
    <p className="item__meta">
      <span>Actual {formatValue(node.actual, 'CURRENCY')}, budget {formatValue(node.budget, 'CURRENCY')}</span>
      {node.ownerRole && <span>Owner: {node.ownerRole}</span>}
      {node.level === 'PROPERTY' && node.propertyId && <Link to={`/records/property/${node.propertyId}`}>Property record</Link>}
    </p>
  )
  const extra = (
    <>
      {node.related.length > 0 && (
        <ul className="noi-tree__related" aria-label="Related, not proven">
          {node.related.map((r) => <li key={r.route}><span className="badge badge--neutral">Related, not proven</span> <Link to={safeRoute(r.route) ?? '/finance'}>{r.label}</Link></li>)}
        </ul>
      )}
      {node.level === 'PROPERTY' && node.propertyId && <AskFigureButton anchor={{ propertyId: node.propertyId, anchorKind: 'METRIC', anchorCode: NOI_VARIANCE_CODE, label: `NOI at ${node.label}` }} />}
    </>
  )
  const children = childrenShown(node)
  return (
    <li>
      {children.length === 0 ? (
        <div className="noi-tree__leaf"><p className="noi-tree__row">{summary}</p>{detail}</div>
      ) : (
        <details open={open}>
          <summary className="noi-tree__row">{summary}</summary>
          {detail}
          {extra}
          <ul>{children.map((child) => <Node key={`${child.level}-${child.label}`} node={child} open={node.level === 'NOI'} />)}</ul>
        </details>
      )}
    </li>
  )
}
