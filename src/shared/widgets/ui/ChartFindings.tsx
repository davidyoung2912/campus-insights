import { Link } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { listChartMarkers } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import { canReadFindings } from '../../mycroft/liveModel'
import { FollowButton } from '../../follow/FollowButton'
import { CircleAlert, CircleCheck } from '../../ui/icons'
import { useWorkspace } from '../../workspace/useWorkspace'
import { followProperty, hasFindingMarks, markLines } from '../logic/chartFindings'

/**
 * What Mycroft has recorded about this chart's measure (Phase 27 C4): findings opened and recovered, newest first, each opening the finding. It lists only findings the person already
 * hears about, so it appears for a few people on a few charts. A list beside the chart, not marks on its axis: the pace curve counts days before term start and a finding has a date.
 */
export function ChartFindings({ metricCode }: { metricCode?: string | null }) {
  const { owner, user, selection } = useWorkspace()
  const propertyId = selection?.propertyId ?? undefined
  const code = hasFindingMarks(metricCode) ? metricCode! : ''
  const q = useQuery({
    queryKey: queryKeys.mycroft(owner, 'chart-markers', { metricCode: code, propertyId: propertyId ?? '' }),
    queryFn: ({ signal }) => listChartMarkers({ metricCode: code, propertyId }, signal),
    enabled: code !== '' && canReadFindings(user?.permissions),
    staleTime: 30_000,
  })
  const marks = q.data?.data.items ?? []
  if (marks.length === 0) return null
  const lines = markLines(marks)
  const follow = followProperty(marks)
  return (
    <section className="chart__findings" aria-label="Findings on this measure">
      <h4 className="chart__findings-title">Found by Mycroft</h4>
      <ul className="chart__findings-list">
        {lines.slice(0, 6).map((l) => {
          const Icon = l.tone === 'good' ? CircleCheck : CircleAlert
          return (
            <li key={l.key} className={`chart__finding chart__finding--${l.tone}`}>
              <Icon aria-hidden="true" focusable="false" className="btn__icon" />
              <span className="chart__finding-date">{l.date}</span>
              <Link to={`/findings/${l.findingId}`}>{l.text}</Link>
            </li>
          )
        })}
      </ul>
      {follow && <FollowButton target={{ kindCode: 'MEASURE', propertyId: follow.propertyId, measureCode: metricCode! }} label={`${metricCode} at ${follow.propertyName}`} />}
    </section>
  )
}
