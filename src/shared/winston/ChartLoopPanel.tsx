import { useQuery } from '@tanstack/react-query'
import { useId } from 'react'
import { getChartLoop } from '../api/endpoints'
import { queryKeys } from '../api/queryKeys'
import { Card } from '../ui/Card'
import { useWorkspace } from '../workspace/useWorkspace'
import { daysText, loopLabel, ratioText } from './chartLoopFormat'

/** The chart-to-action loop (Phase 27 C7), for data administrators: counts and reason codes from a recommendation shown to a verified outcome. */
export function ChartLoopPanel() {
  const { owner } = useWorkspace()
  const headingId = useId()
  const query = useQuery({ queryKey: queryKeys.analytics(owner, 'chart-loop'), queryFn: ({ signal }) => getChartLoop(signal), staleTime: 60_000 })
  if (query.isPending) return null
  if (query.isError) return <Card labelledBy={headingId}><h3 id={headingId}>Chart-to-action loop</h3><p role="alert">The loop report could not load.</p></Card>
  const d = query.data.data
  return (
    <Card labelledBy={headingId}>
      <h3 id={headingId}>Chart-to-action loop, last {d.days} days</h3>
      <ul>
        <li>Recommendations shown: {d.recommendationsShown}</li>
        <li>Watches started: {d.watchesStarted} ({ratioText(d.watchesPerRecommendation)} of recommendations shown)</li>
        <li>Recovery rate of measured verdicts: {ratioText(d.recoveryRate)}; average time to recovery: {daysText(d.averageDaysToRecovery)}</li>
        <li>Rated helpful: {ratioText(d.usefulRate)}</li>
      </ul>
      {/* oxlint-disable-next-line jsx-a11y/no-noninteractive-tabindex -- a scrollable region must be reachable by keyboard */}
      <div style={{ overflowX: 'auto' }} tabIndex={0} role="region" aria-labelledby={headingId}>
        <table>
          <thead><tr><th scope="col">Verdicts</th><th scope="col">Count</th><th scope="col">Feedback</th><th scope="col">Count</th></tr></thead>
          <tbody>
            {Array.from({ length: Math.max(d.verdicts.length, d.feedback.length) }, (_, i) => (
              <tr key={i}>
                <th scope="row">{d.verdicts[i] ? loopLabel(d.verdicts[i].code) : ''}</th><td>{d.verdicts[i]?.total ?? ''}</td>
                <th scope="row">{d.feedback[i] ? loopLabel(d.feedback[i].code) : ''}</th><td>{d.feedback[i]?.total ?? ''}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <details>
        <summary>Not measured yet</summary>
        <ul>{d.notMeasured.map((g) => <li key={g.measure}><strong>{g.measure}.</strong> {g.reason}</li>)}</ul>
      </details>
      <p className="muted">{d.notice}</p>
    </Card>
  )
}
