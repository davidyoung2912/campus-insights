import { useQuery } from '@tanstack/react-query'
import { getPredictions } from '../../../shared/api/insightEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { PredictionData } from '../../../shared/api/types'
import { Card } from '../../../shared/ui/Card'
import { TrendingUp } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatValue } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { missGauges, missHistory } from '../logic/pictures'

/** Predictions with a track record (industry expansion V7c): each shows how far off it has been, and is withheld when that is too far. */
export default function PredictionsScreen() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'predictions'), queryFn: ({ signal }) => getPredictions(signal) })
  const data = query.data?.data
  const onAsk = useAskAboutMark('Predictions')
  return (
    <>
      <PageHeader title="Predictions" subtext="Each with its record on past data" back icon={TrendingUp} />
      <div className="page">
        {query.isPending && <p role="status">Loading the predictions</p>}
        {query.isError && <p role="alert">The predictions could not be loaded.</p>}
        {data && <p className="muted">{data.basis}</p>}
        {data?.predictions.length === 0 && <p role="status">No prediction is available to your role.</p>}
        {data && <Picture id="prediction-misses" data={missGauges(data.predictions)} onAsk={onAsk} />}
        {data?.predictions.map((p) => <Prediction key={p.code} prediction={p} />)}
      </div>
    </>
  )
}

function record(p: PredictionData): string {
  if (p.typicalMiss == null) return `Tried ${p.tests} times`
  const miss = p.relativeLimit && p.relativeMiss != null ? formatValue(p.relativeMiss, 'PERCENT') : formatValue(p.typicalMiss, p.unit)
  const limit = formatValue(p.limit, p.relativeLimit ? 'PERCENT' : p.unit)
  return `Tried ${p.tests} times on past data, typically off by ${miss} (limit ${limit})`
}

function Prediction({ prediction: p }: { prediction: PredictionData }) {
  return (
    <Card>
      <h2 id={`prediction-${p.code}`}>{p.title}</h2>
      <p className="muted">{p.method} Owner: {p.owner}.</p>
      <p>{record(p)}.</p>
      {(p.misses?.length ?? 0) > 1 && (
        <details>
          <summary>How far off it was, period by period</summary>
          <Picture id={`prediction-history-${p.code}`} data={missHistory(p)} points={[]} />
        </details>
      )}
      {p.withheldReason ? <p role="status"><strong>Withheld.</strong> {p.withheldReason}</p> : (
        <details>
          <summary>{p.subjects.length} of {p.totalSubjects}, highest first</summary>
          <ul className="plain">{p.subjects.map((s) => <li key={s.subject}>{s.subject}: <strong>{formatValue(s.value, p.unit)}</strong> <span className="muted">from {s.historyCount} past values</span></li>)}</ul>
        </details>
      )}
    </Card>
  )
}
