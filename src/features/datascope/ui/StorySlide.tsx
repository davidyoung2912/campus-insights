import { lazy, Suspense } from 'react'
import { useQuery } from '@tanstack/react-query'
import { queryDataScope } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeLimits } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { describeAnalysis } from '../logic/result'
import { readAnalysis, toSpec } from '../logic/spec'
import type { Dataset } from '../logic/types'
import { Pivot } from './Pivot'
import { ResultChart } from './ResultChart'

const MethodView = lazy(() => import('./MethodView'))

const still = () => {}

/** One step being presented: run now, under the access of whoever is presenting. */
export function StorySlide({ address, caption, datasets, limits }: { address: string; caption?: string; datasets: Dataset[]; limits: DataScopeLimits }) {
  const { owner } = useWorkspace()
  const params = new URLSearchParams(address)
  const d = datasets.find((x) => x.code === params.get('d'))
  const a = d && readAnalysis(params, d, limits)
  const spec = a && toSpec(a)
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope', JSON.stringify(spec)), queryFn: ({ signal }) => queryDataScope(spec!, signal), enabled: !!spec && !a.method })
  const result = query.data?.data
  if (!d || !a) return <p>Your access does not include this step.</p>
  return (
    <div className="ds-slide">
      {caption && <p className="ds-slide__caption">{caption}</p>}
      <p className="muted">
        {describeAnalysis(d, a.rows, a.columns, a.measures)}
        {result ? `. ${formatDate(result.fromDate)} to ${formatDate(result.toDate)}, ${result.propertiesInScope} ${result.propertiesInScope === 1 ? 'property' : 'properties'} in your access. Illustrative data.` : ''}
      </p>
      {query.isError && <Banner kind="danger" title="This step could not be run"><p>{saveProblem(query.error)}</p></Banner>}
      {a.method ? <Suspense fallback={<Skeleton height="12rem" />}><MethodView d={d} a={a} method={a.method} change={still} /></Suspense>
        : query.isPending ? <Skeleton height="12rem" />
          : result && (a.view === 'chart' ? <ResultChart d={d} result={result} /> : <Pivot key={result.rowFields.join()} d={d} a={a} limits={limits} result={result} change={still} startClosed />)}
    </div>
  )
}
