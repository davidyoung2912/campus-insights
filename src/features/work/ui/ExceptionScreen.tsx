import { CasesCard } from './CasesCard'
import { ThreadPanel } from '../../../shared/threads/ui/ThreadPanel'
import { useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import { updateException } from '../../../shared/api/endpoints'
import type { ExceptionStatus } from '../../../shared/api/types'
import { AskWinstonButton } from '../../../shared/winston/AskWinstonButton'
import { EXCEPTIONS_QUESTION } from '../../../shared/winston/askQuestions'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ListChecks, Plus } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatValue, isNumber } from '../../../shared/widgets/logic/format'
import { ShareToSlack } from '../../../shared/slack/ShareToSlack'
import { useException, useExceptionPlan, useWorkMutation } from '../hooks/useWork'
import { isGuid, moveLabel, nextExceptionStatuses } from '../logic/workRules'
import { ExceptionOwnerCard } from './ExceptionOwnerCard'
import { NewActionDialog } from './NewActionDialog'
import { WhoWasTold } from './WhoWasTold'
import { ActionRow, LevelBadge, QueryGate, StatusBadge } from './WorkParts'
import { problemText } from '../logic/problemText'
import { moveIcon } from './moveIcon'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { thresholdGauge } from '../logic/pictures'

/** One exception: what was found, the moves allowed, and the actions raised for it. A new action from here is linked to the exception. */
export default function ExceptionScreen() {
  const { exceptionId = '' } = useParams()
  if (!isGuid(exceptionId)) return <NotFound />
  return <ExceptionBody id={exceptionId} />
}

function ExceptionBody({ id }: { id: string }) {
  const query = useException(id)
  const navigate = useNavigate()
  const [note, setNote] = useState('')
  const [creating, setCreating] = useState(false)
  const [draft, setDraft] = useState('')
  const [planned, setPlanned] = useState(false)
  const onAsk = useAskAboutMark('Exception')
  const plan = useExceptionPlan(id, !!query.data?.data.ruleCode)
  const move = useWorkMutation((statusCode: ExceptionStatus) => updateException(id, { statusCode, note: note.trim() || undefined }))
  const header = <PageHeader title="Exception" subtext="What was found and what is being done" back icon={ListChecks} />
  if (query.isPending || query.isError) {
    const gone = query.isError && (query.error as { code?: string }).code === 'notFound'
    return <>{header}<div className="page">{gone ? <Banner kind="warning" title="Not available"><p>This exception is not available to you, or no longer exists.</p></Banner> : <QueryGate query={query} label="the exception" />}</div></>
  }
  const e = query.data.data
  return (
    <>
      {header}
      <div className="page">
        <Card>
          <h2>{e.title}</h2>
          <p className="item__meta"><LevelBadge code={e.severityCode} /><StatusBadge code={e.statusCode} /></p>
          {e.description && <p>{e.description}</p>}
          <dl className="facts">
            {e.metricCode && <><dt>Metric</dt><dd>{e.metricCode}</dd></>}
            {e.ruleCode && <><dt>Raised by rule</dt><dd>{e.ruleName ?? e.ruleCode} ({e.ruleCode})</dd></>}
            {e.periodMonthStartDate && <><dt>Period</dt><dd>{e.periodMonthStartDate.slice(0, 7)}</dd></>}
            {isNumber(e.observedValue) && isNumber(e.thresholdValue) && <><dt>Observed against threshold</dt><dd>{e.observedValue} against {e.thresholdValue}</dd></>}
            <dt>Found</dt><dd>{e.detectedAtUtc.slice(0, 10)}</dd>
            {e.resolvedAtUtc && <><dt>Closed</dt><dd>{e.resolvedAtUtc.slice(0, 10)}</dd></>}
            {isNumber(e.estimatedExposure) && <><dt>Exposure</dt><dd>{formatValue(e.estimatedExposure, 'CURRENCY')}</dd></>}
          </dl>
          <div className="field">
            <div className="field__top"><label htmlFor="exc-note">Note with the change</label></div>
            <p className="field__hint">Optional. Saved with the status change.</p>
            <textarea id="exc-note" className="field__input" rows={2} maxLength={1000} value={note} onChange={(ev) => setNote(ev.target.value)} />
          </div>
          <div className="work-actions">
            {nextExceptionStatuses(e.statusCode).map((to) => (
              <Button icon={moveIcon(to)} key={to} variant={to === 'RESOLVED' ? 'primary' : 'secondary'} disabled={move.isPending} onClick={() => move.mutate(to, { onSuccess: () => setNote('') })}>{moveLabel(e.statusCode, to)}</Button>
            ))}
            {plan.data && e.statusCode !== 'RESOLVED' && e.statusCode !== 'DISMISSED' && (
              <Button variant="secondary" icon={ListChecks} onClick={() => { setPlanned(true); setCreating(true) }}>Draft the suggested plan</Button>
            )}
            <Button variant="tertiary" icon={Plus} onClick={() => setCreating(true)}>New action</Button>
            <AskWinstonButton question={EXCEPTIONS_QUESTION} about="open exceptions at this property" propertyId={e.propertyId} label="Ask Winston about exceptions here" />
          </div>
          {move.isError && <Banner kind="danger" title="The status was not changed"><p>{problemText(move.error, 'the change')}</p></Banner>}
        </Card>
        <Picture id="exception-threshold" data={thresholdGauge(e)} onAsk={onAsk} />
        <ExceptionOwnerCard exceptionId={e.exceptionId} propertyId={e.propertyId} closed={e.statusCode === 'RESOLVED' || e.statusCode === 'DISMISSED'} />
        <CasesCard source={{ type: 'EXCEPTION', id: e.exceptionId, title: e.title }} />
        <ShareToSlack subjectType="EXCEPTION" subjectId={e.exceptionId} />
        <WhoWasTold subjectType="EXCEPTION" subjectId={e.exceptionId} />
        <Card>
          <ThreadPanel subjectType="EXCEPTION" subjectId={e.exceptionId} onMakeAction={(m) => { setDraft(m.text ?? ''); setCreating(true) }} />
        </Card>
        <section className="item-list">
          <h3 className="chart__title">Actions for this exception</h3>
          {(e.actions ?? []).length === 0 ? <p className="muted">None yet.</p> : <ul>{(e.actions ?? []).map((a) => <ActionRow key={a.actionId} a={a} />)}</ul>}
        </section>
        {creating && <NewActionDialog draftDetails={draft} fromException={{ exceptionId: e.exceptionId, propertyId: e.propertyId, title: e.title }} plan={planned ? plan.data?.data : undefined} onClose={() => { setCreating(false); setDraft(''); setPlanned(false) }} onCreated={(a) => { setCreating(false); void navigate(`/work/actions/${a.actionId}`) }} />}
      </div>
    </>
  )
}
