import { useQuery } from '@tanstack/react-query'
import { getActionOutcome, giveActionOutcomeFeedback } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { Button } from '../../../shared/ui/Button'
import { ThumbsUp } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { canGiveFeedback, FEEDBACK_REASONS, reasonWord, verdictTone, verdictWord, watchLine } from '../logic/outcome'

/**
 * What happened to the measure behind a recommended action (Phase 27 C6). It shows the baseline taken when the action was drafted and, once the observation date has passed, the verdict. The verdict is about
 * the measure and is kept apart from the action's status; it does not say why the gap moved. Nothing shows for an action that is not watched.
 */
export function ActionOutcomeCard({ actionId }: { actionId: string }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'action-outcome', { id: actionId }), queryFn: ({ signal }) => getActionOutcome(actionId, signal) })
  const answer = useWorkMutation((reason: string) => giveActionOutcomeFeedback(actionId, reason))
  const o = query.data?.data.outcome
  if (!o) return null
  return (
    <Card>
      <h2>Outcome check</h2>
      <p className="item__meta">
        <span className={`badge ${verdictTone(o.verdictCode) === 'good' ? 'badge--good' : verdictTone(o.verdictCode) === 'bad' ? 'badge--bad' : ''}`}>{verdictWord(o.verdictCode)}</span>
      </p>
      <p>{watchLine(o)}</p>
      <p className="muted">This describes the measure only. It does not say why it moved, and it is separate from whether the action is done.</p>
      {answer.isError && <Banner kind="danger" title="That was not saved"><p>{saveProblem(answer.error)}</p></Banner>}
      {o.feedbackReasonCode && <p className="muted">Your feedback: {reasonWord(o.feedbackReasonCode)}.</p>}
      {canGiveFeedback(o) && (
        <fieldset className="field">
          <legend>Was the recommendation useful?</legend>
          <div className="work-actions">
            {FEEDBACK_REASONS.map((r) => (
              <Button key={r.code} icon={ThumbsUp} variant="secondary" className="btn--small" disabled={answer.isPending} onClick={() => answer.mutate(r.code)}>{r.label}</Button>
            ))}
          </div>
        </fieldset>
      )}
    </Card>
  )
}
