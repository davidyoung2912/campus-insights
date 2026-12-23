import { useQuery } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router'
import {
  acceptCaseLead, addCaseLink, addCaseParticipant, getCase, getCaseLinkable, moveCaseStage, offerCaseLead, removeCaseLink, removeCaseParticipant, returnCaseLead, updateCase,
} from '../../../shared/api/caseEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CaseDetail, Envelope } from '../../../shared/api/types'
import { ThreadPanel } from '../../../shared/threads/ui/ThreadPanel'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ArrowRight, Check, FolderOpen, Gavel, Link2, Save, Send, Trash2, UserPlus, X } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate, formatValue } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ShareToSlack } from '../../../shared/slack/ShareToSlack'
import { useWorkMutation } from '../hooks/useWork'
import { kindLabel, needsCause, OUTCOMES, outcomeLabel, stageLabel, STAGES, timelineKinds } from '../logic/cases'
import { problemText } from '../logic/problemText'
import { isGuid } from '../logic/workRules'
import { BlockerCard } from './BlockerCard'
import { CaseKnowledge } from './CaseKnowledge'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { caseRiver, caseSteps } from '../logic/pictures'

/** One case: where it stands, whose turn and the next date first, then what is on it. */
export default function CaseScreen() {
  const { caseId = '' } = useParams()
  if (!isGuid(caseId)) return <NotFound />
  return <CaseBody id={caseId} />
}

function CaseBody({ id }: { id: string }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'case', { id }), queryFn: ({ signal }) => getCase(id, signal) })
  // Every change answers with the case as it now is; the work queries are then read again.
  const change = useWorkMutation((run: () => Promise<Envelope<CaseDetail>>) => run())
  const onAsk = useAskAboutMark('Case')
  const header = <PageHeader title="Case" subtext="One problem, one place" back icon={FolderOpen} />
  if (query.isPending) return <>{header}<div className="page"><PageLoading label="Loading the case" /></div></>
  if (query.isError) return <>{header}<div className="page"><Banner kind="warning" title="Not available"><p>This case is not available to you, or no longer exists.</p></Banner></div></>
  const c = query.data.data
  const open = c.stage !== 'CLOSED'
  const edit = c.canEdit && open
  const run = (fn: () => Promise<Envelope<CaseDetail>>) => change.mutate(fn)
  return (
    <>
      {header}
      <div className="page">
        {change.isError && <Banner kind="danger" title="That was not saved"><p>{problemText(change.error, 'the change')}</p></Banner>}
        <Card>
          <h2>{c.title}</h2>
          <p className="item__meta"><span className="badge badge--info">{stageLabel(c.stage)}</span><span>{c.propertyName}</span></p>
          <p>{c.stands ?? 'Nobody has said where this stands.'}</p>
          <dl className="facts">
            <dt>Whose turn</dt><dd>{c.turnName ?? 'Not said'}</dd>
            <dt>Next date</dt><dd>{c.nextDate ? formatDate(c.nextDate) : 'Not set'}</dd>
            <dt>Lead</dt><dd>{c.lead ? 'You' : c.leadName}{c.offeredName ? `, offered to ${c.offeredName}` : ''}</dd>
            {(c.cause || c.causeUnknown) && <><dt>Cause</dt><dd>{c.cause ?? 'Unknown'}</dd></>}
            {c.outcome && <><dt>Outcome</dt><dd>{outcomeLabel(c.outcome)}{c.outcomeText ? `. ${c.outcomeText}` : ''}</dd></>}
            {c.stakeAmount != null && <><dt>At stake</dt><dd>{formatValue(c.stakeAmount, 'CURRENCY')} {c.currencyCode}. {c.stakeBasis}</dd></>}
          </dl>
          {c.offeredToMe && edit && <Offer onAccept={() => run(() => acceptCaseLead(id))} onReturn={(reason) => run(() => returnCaseLead(id, reason))} />}
          {edit && <details><summary>Update where it stands</summary><StandsForm c={c} busy={change.isPending} onSave={(body) => run(() => updateCase(id, body))} /></details>}
          {c.canEdit && <details><summary>{open ? 'Move to another stage' : 'Reopen'}</summary><StageForm c={c} busy={change.isPending} onSave={(body) => run(() => moveCaseStage(id, body))} /></details>}
        </Card>

        <Picture id="case-stage" data={caseSteps(c)} onAsk={onAsk} />

        <BlockerCard itemType="CASE" itemId={id} />

        <CaseKnowledge caseId={id} closed={!open} canEdit={c.canEdit} />

        <Card>
          <h2>On this case</h2>
          {c.links.length === 0 && <p className="muted">Nothing has been added.</p>}
          <ul className="ranking__list">
            {c.links.map((l) => (
              <li className="item item-row" key={l.subjectId}>
                <p className="item__meta"><Link to={l.route}>{l.title}</Link><span className="badge badge--neutral">{kindWord(l.subjectType)}</span>{l.status && <span>{l.status.replaceAll('_', ' ').toLowerCase()}</span>}</p>
                {edit && <Button icon={Trash2} variant="secondary" disabled={change.isPending} onClick={() => run(() => removeCaseLink(id, l.subjectType, l.subjectId))}>Remove</Button>}
              </li>
            ))}
          </ul>
          {c.hiddenLinks > 0 && <p className="muted">{c.hiddenLinks === 1 ? '1 more record is' : `${c.hiddenLinks} more records are`} on this case that your access does not include.</p>}
          {edit && <AddLink caseId={id} busy={change.isPending} onAdd={(subjectType, subjectId) => run(() => addCaseLink(id, { subjectType, subjectId }))} />}
        </Card>

        <Card>
          <h2>People</h2>
          {c.participants.length === 0 && <p className="muted">Only the lead so far.</p>}
          <ul className="ranking__list">
            {c.participants.map((p) => (
              <li className="item item-row" key={p.userId}>
                <p className="item__meta"><strong>{p.displayName}</strong><span>{p.dutyLabel}</span></p>
                {edit && <Button icon={Trash2} variant="secondary" disabled={change.isPending} onClick={() => run(() => removeCaseParticipant(id, p.userId))}>Remove</Button>}
              </li>
            ))}
          </ul>
          {edit && <AddPerson c={c} busy={change.isPending} onAdd={(userId, dutyCode) => run(() => addCaseParticipant(id, { userId, dutyCode }))} onOffer={(userId) => run(() => offerCaseLead(id, userId))} />}
        </Card>

        <ShareToSlack subjectType="CASE" subjectId={id} />
        <div className="work-actions"><LinkButton icon={Gavel} variant="secondary" to={`/work/decision-requests?caseId=${id}`}>Ask for a decision</LinkButton></div>
        <ThreadPanel subjectType="CASE" subjectId={id} />
        <Picture id="case-timeline" data={caseRiver(c)} onAsk={onAsk} />
        <Timeline c={c} />
      </div>
    </>
  )
}

const WORDS: Record<string, string> = { EXCEPTION: 'Exception', FINDING: 'Finding', ACTION: 'Action', REVIEW: 'Review record', NOTE: 'Note', CREW_JOB: 'Vendor job' }
const kindWord = (type: string) => WORDS[type] ?? type

function Offer({ onAccept, onReturn }: { onAccept: () => void; onReturn: (reason: string) => void }) {
  const [reason, setReason] = useState('')
  return (
    <div className="form-flow">
      <Button icon={Check} onClick={onAccept}>Take the lead</Button>
      <Field label="Or say why not" value={reason} maxLength={300} onChange={(e) => setReason(e.target.value)} />
      <Button icon={X} variant="secondary" disabled={reason.trim().length < 5} onClick={() => onReturn(reason.trim())}>Return it</Button>
    </div>
  )
}

interface StandsBody { title: string; stands?: string; turnUserId?: string; nextDate?: string; stakeAmount?: number; stakeBasis?: string }

function StandsForm({ c, busy, onSave }: { c: CaseDetail; busy: boolean; onSave: (body: StandsBody) => void }) {
  const [f, setF] = useState({ title: c.title, stands: c.stands ?? '', turn: c.turnUserId ?? '', next: c.nextDate ?? '', amount: c.stakeAmount?.toString() ?? '', basis: c.stakeBasis ?? '' })
  const set = (key: keyof typeof f) => (value: string) => setF({ ...f, [key]: value })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    const amount = f.amount.trim() === '' ? undefined : Number(f.amount)
    onSave({ title: f.title.trim(), stands: f.stands.trim() || undefined, turnUserId: f.turn || undefined, nextDate: f.next || undefined, stakeAmount: amount !== undefined && Number.isFinite(amount) ? amount : undefined, stakeBasis: f.basis.trim() || undefined })
  }
  return (
    <form className="form-flow" onSubmit={submit} noValidate>
      <Field label="Title" value={f.title} maxLength={160} onChange={(e) => set('title')(e.target.value)} />
      <Field label="Where this stands" value={f.stands} maxLength={500} onChange={(e) => set('stands')(e.target.value)} />
      <SelectField label="Whose turn" value={f.turn} emptyLabel="Not said" options={c.people.map((p) => ({ value: p.userId, label: p.displayName }))} onChange={set('turn')} />
      <Field label="Next date" type="date" value={f.next} onChange={(e) => set('next')(e.target.value)} />
      <Field label={`Money at stake (${c.currencyCode})`} inputMode="decimal" value={f.amount} onChange={(e) => set('amount')(e.target.value)} />
      <Field label="What the amount is based on" value={f.basis} maxLength={200} onChange={(e) => set('basis')(e.target.value)} />
      <Button icon={Save} type="submit" disabled={busy || !f.title.trim()}>Save</Button>
    </form>
  )
}

interface StageBody { stage: string; cause?: string; causeUnknown: boolean; outcome?: string; outcomeText?: string }

function StageForm({ c, busy, onSave }: { c: CaseDetail; busy: boolean; onSave: (body: StageBody) => void }) {
  const [stage, setStage] = useState('')
  const [cause, setCause] = useState(c.cause ?? '')
  const [unknown, setUnknown] = useState(c.causeUnknown)
  const [outcome, setOutcome] = useState('')
  const [text, setText] = useState('')
  const submit = (e: FormEvent) => {
    e.preventDefault()
    onSave({ stage, cause: cause.trim() || undefined, causeUnknown: unknown && !cause.trim(), outcome: stage === 'CLOSED' ? outcome || undefined : undefined, outcomeText: stage === 'CLOSED' ? text.trim() || undefined : undefined })
  }
  return (
    <form className="form-flow" onSubmit={submit} noValidate>
      <SelectField label="Stage" value={stage} emptyLabel="Choose a stage" options={STAGES.filter((s) => s.code !== c.stage).map((s) => ({ value: s.code, label: s.label }))} onChange={setStage} />
      {needsCause(stage) && (
        <>
          <Field label="Cause" value={cause} maxLength={500} onChange={(e) => setCause(e.target.value)} />
          <label className="check-row"><input type="checkbox" checked={unknown} onChange={(e) => setUnknown(e.target.checked)} /> The cause is unknown</label>
        </>
      )}
      {stage === 'CLOSED' && (
        <>
          <SelectField label="How it came out" value={outcome} emptyLabel="Choose one" options={OUTCOMES.map((o) => ({ value: o.value, label: o.label }))} onChange={setOutcome} />
          <Field label="Outcome note" value={text} maxLength={500} onChange={(e) => setText(e.target.value)} />
        </>
      )}
      <Button icon={ArrowRight} type="submit" disabled={busy || !stage}>Move</Button>
    </form>
  )
}

function AddLink({ caseId, busy, onAdd }: { caseId: string; busy: boolean; onAdd: (subjectType: string, subjectId: string) => void }) {
  const { owner } = useWorkspace()
  const [open, setOpen] = useState(false)
  const [picked, setPicked] = useState('')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'case-linkable', { id: caseId }), queryFn: ({ signal }) => getCaseLinkable(caseId, signal), enabled: open })
  const options = query.data?.data ?? []
  if (!open) return <Button icon={Link2} variant="secondary" onClick={() => setOpen(true)}>Add a record</Button>
  return (
    <div className="form-flow">
      <SelectField label="Open records at this property" value={picked} emptyLabel="Choose a record" options={options.map((o) => ({ value: `${o.subjectType}:${o.subjectId}`, label: `${kindWord(o.subjectType)}: ${o.title}` }))} onChange={setPicked} />
      <Button icon={Link2} disabled={busy || !picked} onClick={() => { const [type, subject] = picked.split(':'); onAdd(type!, subject!); setPicked('') }}>Add</Button>
    </div>
  )
}

function AddPerson({ c, busy, onAdd, onOffer }: { c: CaseDetail; busy: boolean; onAdd: (userId: string, dutyCode: string) => void; onOffer: (userId: string) => void }) {
  const [userId, setUser] = useState('')
  const [dutyCode, setDuty] = useState('GENERAL')
  const duties: readonly [string, string][] = [['GENERAL', 'General'], ['LEASING', 'Leasing'], ['RENEWALS', 'Renewals'], ['TURNS', 'Turns'], ['MAINTENANCE', 'Maintenance'], ['COLLECTIONS', 'Collections'],
    ['FRONT_DESK', 'Front desk'], ['COMMUNITY', 'Community'], ['VENDOR', 'Vendors'], ['UTILITIES', 'Utilities'], ['CLOSE', 'Month close and finance'], ['SAFETY', 'Safety'], ['DATA', 'Data feeds'], ['PARTNER', 'University partners'], ['PROJECT', 'Capital projects']]
  return (
    <div className="form-flow">
      <SelectField label="Person" value={userId} emptyLabel="Choose a person" options={c.people.map((p) => ({ value: p.userId, label: p.displayName }))} onChange={setUser} />
      <SelectField label="For" value={dutyCode} options={duties.map(([value, label]) => ({ value, label }))} onChange={setDuty} />
      <Button icon={UserPlus} disabled={busy || !userId} onClick={() => { onAdd(userId, dutyCode); setUser('') }}>Add to case</Button>
      <Button icon={Send} variant="secondary" disabled={busy || !userId} onClick={() => onOffer(userId)}>Offer the lead</Button>
    </div>
  )
}

function Timeline({ c }: { c: CaseDetail }) {
  const [kind, setKind] = useState('')
  const entries = c.timeline.filter((e) => !kind || e.kind === kind)
  return (
    <Card>
      <h2>Timeline</h2>
      <SelectField label="Show" value={kind} emptyLabel="Everything" options={timelineKinds(c.timeline)} onChange={setKind} />
      <ul className="ranking__list">
        {entries.map((e, i) => (
          <li className="item" key={`${e.atUtc}-${i}`}>
            <p>{e.text}</p>
            <p className="item__meta"><span className="badge badge--neutral">{kindLabel(e.kind)}</span><span>{e.byName}</span><span>{formatDate(e.atUtc)}</span></p>
          </li>
        ))}
      </ul>
    </Card>
  )
}
