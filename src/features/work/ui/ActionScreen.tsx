import { WhoWasTold } from './WhoWasTold'
import { useState } from 'react'
import { FollowButton } from '../../../shared/follow/FollowButton'
import { useNavigate, useParams } from 'react-router'
import { updateAction } from '../../../shared/api/endpoints'
import type { ActionStatus } from '../../../shared/api/types'
import { AskWinstonButton } from '../../../shared/winston/AskWinstonButton'
import { ACTIONS_QUESTION } from '../../../shared/winston/askQuestions'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ListChecks, Telescope } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useAction, useWorkMutation } from '../hooks/useWork'
import { formatValue, isNumber } from '../../../shared/widgets/logic/format'
import { Field } from '../../../shared/ui/Field'
import { isGuid, moveLabel, nextActionStatuses, parseAmount } from '../logic/workRules'
import { LevelBadge, QueryGate, StatusBadge } from './WorkParts'
import { problemText } from '../logic/problemText'
import { moveIcon } from './moveIcon'
import { ActionCollaboration } from './ActionCollaboration'
import { FollowThrough } from './FollowThrough'
import { ActionOutcomeCard } from './ActionOutcomeCard'
import { ShareButton } from '../../../shared/share/ShareButton'
import { ThreadPanel } from '../../../shared/threads/ui/ThreadPanel'
import { ShareToSlack } from '../../../shared/slack/ShareToSlack'
import { NewActionDialog } from './NewActionDialog'
import { BlockerCard } from './BlockerCard'
import { CasesCard } from './CasesCard'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { actionRiver, outcomeGauge } from '../logic/pictures'

/** One action: its facts, the moves the lifecycle allows, and its conversation. */
export default function ActionScreen() {
  const { actionId = '' } = useParams()
  if (!isGuid(actionId)) return <NotFound />
  return <ActionBody id={actionId} />
}

function ActionBody({ id }: { id: string }) {
  const query = useAction(id)
  const move = useWorkMutation((v: { statusCode: ActionStatus; actualOutcomeAmount?: number; outcomeNote?: string }) => updateAction(id, v))
  const [outcomeAmount, setOutcomeAmount] = useState('')
  const [outcomeNote, setOutcomeNote] = useState('')
  const [outcomeProblem, setOutcomeProblem] = useState<string | undefined>()
  const [draft, setDraft] = useState<string | null>(null)
  const navigate = useNavigate()
  const onAsk = useAskAboutMark('Action')
  const header = <PageHeader title="Action" subtext="Status, notes and follow-up" back icon={ListChecks} />
  if (query.isPending || query.isError) {
    const gone = query.isError && (query.error as { code?: string }).code === 'notFound'
    return <>{header}<div className="page">{gone ? <Banner kind="warning" title="Not available"><p>This action is not available to you, or no longer exists.</p></Banner> : <QueryGate query={query} label="the action" />}</div></>
  }
  const a = query.data.data
  return (
    <>
      {header}
      <div className="page">
        <Card>
          <h2>{a.title}</h2>
          <p className="item__meta"><LevelBadge code={a.priorityCode} /><StatusBadge code={a.statusCode} />{a.isOverdue && <span className="badge badge--bad">Overdue</span>}</p>
          {a.description && <p>{a.description}</p>}
          <dl className="facts">
            <dt>Owner</dt><dd>{a.assignedToName ?? 'Not assigned'}</dd>
            <dt>Due</dt><dd>{a.dueDate ?? 'No due date'}</dd>
            {a.completedAtUtc && <><dt>Closed</dt><dd>{a.completedAtUtc.slice(0, 10)}</dd></>}
            {a.initiativeCode && <><dt>Initiative</dt><dd>{a.initiativeCode}</dd></>}
            {a.planGoal && <><dt>Plan goal</dt><dd>{a.planGoal}</dd></>}
            {isNumber(a.expectedOutcomeAmount) && <><dt>Expected outcome</dt><dd>{formatValue(a.expectedOutcomeAmount, 'CURRENCY')}</dd></>}
            {isNumber(a.actualOutcomeAmount) && <><dt>Actual outcome</dt><dd>{formatValue(a.actualOutcomeAmount, 'CURRENCY')}</dd></>}
            {a.outcomeNote && <><dt>Outcome note</dt><dd>{a.outcomeNote}</dd></>}
          </dl>
          {nextActionStatuses(a.statusCode).includes('COMPLETED') && (
            <fieldset className="field">
              <legend>Outcome when completing (optional)</legend>
              <Field label="Actual financial outcome" hint="In the property's currency, for example 12500." value={outcomeAmount} onChange={(ev) => setOutcomeAmount(ev.target.value)} {...(outcomeProblem ? { error: outcomeProblem } : {})} />
              <Field label="Outcome note" value={outcomeNote} maxLength={500} onChange={(ev) => setOutcomeNote(ev.target.value)} />
            </fieldset>
          )}
          <div className="work-actions">
            {/* Marking blocked needs a reason, so it lives with "Waiting on" below. */}
            {nextActionStatuses(a.statusCode).filter((to) => to !== 'BLOCKED').map((to) => (
              <Button icon={moveIcon(to)} key={to} variant={to === 'COMPLETED' ? 'primary' : 'secondary'} disabled={move.isPending} onClick={() => {
                if (to !== 'COMPLETED') { move.mutate({ statusCode: to }); return }
                const amount = parseAmount(outcomeAmount)
                if (!amount.ok) { setOutcomeProblem('Enter a number such as 12500, or leave it blank.'); return }
                setOutcomeProblem(undefined)
                move.mutate({ statusCode: to, actualOutcomeAmount: amount.value, outcomeNote: outcomeNote.trim() || undefined })
              }}>{moveLabel(a.statusCode, to)}</Button>
            ))}
            <AskWinstonButton question={ACTIONS_QUESTION} about="overdue actions" propertyId={a.propertyId} label="Ask Winston what is overdue" />
            <ShareButton />
            <FollowButton target={{ kindCode: 'ACTION', actionId: id }} label="this action" />
            {a.analysisAddress && <LinkButton icon={Telescope} variant="secondary" to={`/datascope?${a.analysisAddress}`}>Open the analysis</LinkButton>}
          </div>
          {move.isError && <Banner kind="danger" title="The status was not changed"><p>{problemText(move.error, 'the change')}</p></Banner>}
        </Card>
        <Picture id="action-dates" data={actionRiver(a)} onAsk={onAsk} />
        <Picture id="action-outcome" data={outcomeGauge(a)} onAsk={onAsk} />
        <ActionOutcomeCard actionId={id} />
        <BlockerCard itemType="ACTION" itemId={id} />
        <CasesCard source={{ type: 'ACTION', id, title: a.title }} />
        <ActionCollaboration actionId={id} propertyId={a.propertyId} closed={a.statusCode === 'COMPLETED' || a.statusCode === 'CANCELLED'} />
        <FollowThrough actionId={id} propertyId={a.propertyId} closed={a.statusCode === 'COMPLETED' || a.statusCode === 'CANCELLED'} />
        <ShareToSlack subjectType="ACTION" subjectId={id} />
        <WhoWasTold subjectType="ACTION" subjectId={id} />
        <Card>
          <ThreadPanel subjectType="ACTION" subjectId={id} onMakeAction={(m) => setDraft(m.text ?? '')} />
        </Card>
        {draft !== null && <NewActionDialog draftDetails={draft} onClose={() => setDraft(null)} onCreated={(made) => { setDraft(null); void navigate(`/work/actions/${made.actionId}`) }} />}
      </div>
    </>
  )
}
