import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { CrewBatchData, CrewBatchUnitData, CrewBatchesData, CrewChoiceData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { CircleCheck, ListChecks, Plus, RotateCcw, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import {
  batchSummary, batchTitle, batchTone, candidateProperties, dayOptions, doneNotYet, floorGroups, leadText, placeText, planProblems, planServerErrors, progressText, readinessTone, reworkQueue, todaysBatches, unitTone,
  type PlanValues,
} from '../domain/crewBatches'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { batchCalendarPicture, batchRowId, leadBarsPicture } from '../domain/crewMorePictures'
import { turnBoardPicture, turnBoardPoints, unitRowId } from '../domain/crewPictures'
import { formatDay } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { useCrewBatchActions, useCrewBatches } from '../hooks/useCrewJobs'

const messageOf = (e: unknown) => (isApiError(e) ? e.message : 'That did not work and nothing was changed. Try again.')

function Unit({ batch, unit, asOf, busy, onDone, onSendBack, onReopen }: {
  batch: CrewBatchData; unit: CrewBatchUnitData; asOf: string; busy: boolean; onDone: () => void; onSendBack: () => void; onReopen: () => void
}) {
  return (
    <li id={unitRowId(batch.id, unit.turnId)} className="card-item">
      <p>
        <strong>Unit {unit.unitCode}</strong>{' '}
        <span className={`family-badge family-badge--${readinessTone(unit.readiness)}`}>{unit.readinessLabel}</span>{' '}
        <span className={`family-badge family-badge--${unitTone(unit.state)}`}>{unit.stateLabel}</span>
      </p>
      <p className="muted">
        The property has this turn at {unit.turnStageLabel.toLowerCase()}, move-in {formatDay(unit.moveInDate)}.
        {unit.failedInspections > 0 ? ` Failed inspection ${unit.failedInspections} ${unit.failedInspections === 1 ? 'time' : 'times'}.` : ''}
        {unit.reasonTitle ? ` ${unit.reasonTitle}.` : ''}
      </p>
      {unit.canMark ? (
        <p className="row">
          {unit.state !== 'DONE' && <Button icon={CircleCheck} disabled={busy || doneNotYet(batch, asOf)} onClick={onDone}>Mark done</Button>}
          {unit.state !== 'REWORK' && <Button icon={RotateCcw} variant="secondary" disabled={busy} onClick={onSendBack}>Send back</Button>}
          {unit.state !== 'PENDING' && <Button icon={ListChecks} variant="secondary" disabled={busy} onClick={onReopen}>Back to pending</Button>}
        </p>
      ) : unit.markBlock ? <p className="muted">{unit.markBlock}</p> : null}
      {unit.canMark && doneNotYet(batch, asOf) && unit.state !== 'DONE' && <p className="muted">A unit can be marked done from the day of its batch.</p>}
    </li>
  )
}

function BatchCard({ b, d, withUnits, onMark }: { b: CrewBatchData; d: CrewBatchesData; withUnits: boolean; onMark?: (b: CrewBatchData, u: CrewBatchUnitData, status: 'DONE' | 'REWORK' | 'PENDING') => void; busy?: boolean }) {
  return (
    <li id={batchRowId(b.id)} className="card-item crew-batch">
      <h3>{batchTitle(b)}</h3>
      <p>
        <span className={`family-badge family-badge--${batchTone(b.state)}`}>{b.stateLabel}</span>{' '}
        <span>{formatDay(b.workDate)}</span> · <span>{leadText(b, d.leadDayCapacity)}</span>
      </p>
      <p><progress className="crew-batch__bar" max={100} value={b.progressPercent} aria-label={`Progress: ${progressText(b)}`} /> {progressText(b)}</p>
      {withUnits && b.units.length > 0 && (
        <ul className="card-list" aria-label={`Units in ${placeText(b)}`}>
          {b.units.map((u) => (
            <Unit key={u.turnId} batch={b} unit={u} asOf={d.asOfDate} busy={false}
              onDone={() => onMark?.(b, u, 'DONE')} onSendBack={() => onMark?.(b, u, 'REWORK')} onReopen={() => onMark?.(b, u, 'PENDING')} />
          ))}
        </ul>
      )}
    </li>
  )
}

function ReasonDialog({ unit, reasons, busy, error, onClose, onConfirm }: { unit: CrewBatchUnitData; reasons: readonly CrewChoiceData[]; busy: boolean; error: string; onClose: () => void; onConfirm: (code: string) => void }) {
  const [code, setCode] = useState('')
  return (
    <Dialog title="Send this unit back" subtext={`Unit ${unit.unitCode}`} icon={RotateCcw} onClose={onClose} compact>
      <p>The unit goes on the rework list with your reason. This does not move the turn.</p>
      <SelectField label="Reason" value={code} emptyLabel="Choose a reason" options={reasons.map((r) => ({ value: r.code, label: r.title }))} onChange={setCode} />
      {error && <Banner kind="warning" title="That did not work"><p>{error}</p></Banner>}
      <p className="row">
        <Button icon={RotateCcw} disabled={busy || !code} onClick={() => onConfirm(code)}>{busy ? 'Sending back…' : 'Send back'}</Button>
        <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
      </p>
    </Dialog>
  )
}

function PlanDialog({ d, busy, serverError, onClose, onPlan }: { d: CrewBatchesData; busy: boolean; serverError: unknown; onClose: () => void; onPlan: (v: PlanValues) => void }) {
  const props = candidateProperties(d.candidates)
  const [v, setV] = useState<PlanValues>({ propertyId: props[0]?.id ?? '', phaseCode: d.phases[0]?.code ?? '', workDate: d.asOfDate, leadId: '', turnIds: [] })
  const [group, setGroup] = useState('')
  const [errors, setErrors] = useState<Partial<Record<keyof PlanValues, string>>>({})
  const fromServer = serverError && isApiError(serverError) ? planServerErrors(serverError.fieldErrors) : {}
  const shown = { ...fromServer, ...errors }
  const groups = floorGroups(d.candidates, v.propertyId, v.phaseCode)
  const units = groups.find((g) => g.key === group)?.units ?? []
  const set = (patch: Partial<PlanValues>, resetUnits = false) => { setV((x) => ({ ...x, ...patch, ...(resetUnits ? { turnIds: [] } : {}) })); setErrors({}) }
  const submit = () => {
    const p = planProblems(v, d.maxUnits)
    if (Object.keys(p).length > 0) { setErrors(p); return }
    setErrors({})
    onPlan(v)
  }
  return (
    <Dialog title="Plan a crew batch" subtext="One floor of one building, one phase, one day" icon={Plus} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); submit() }}>
        {props.length === 0 && <p className="muted">No units are free to batch at the properties you are approved for.</p>}
        <SelectField label="Property" value={v.propertyId} emptyLabel="Choose the property" options={props.map((p) => ({ value: p.id, label: p.name }))} onChange={(x) => { set({ propertyId: x }, true); setGroup('') }} />
        {shown.propertyId && <p role="alert" className="field__error">{shown.propertyId}</p>}
        <SelectField label="Phase" value={v.phaseCode} emptyLabel="Choose the phase" options={d.phases.map((p) => ({ value: p.code, label: p.title }))} onChange={(x) => { set({ phaseCode: x }, true); setGroup('') }} />
        {shown.phaseCode && <p role="alert" className="field__error">{shown.phaseCode}</p>}
        <SelectField label="Day" value={v.workDate} options={dayOptions(d.asOfDate, d.planHorizonDays)} onChange={(x) => set({ workDate: x })} />
        {shown.workDate && <p role="alert" className="field__error">{shown.workDate}</p>}
        <SelectField label="Crew lead" value={v.leadId} emptyLabel="Choose the crew lead" options={d.leads.map((w) => ({ value: w.id, label: `${w.givenName}, ${w.roleName.toLowerCase()}` }))} onChange={(x) => set({ leadId: x })} />
        {shown.leadId && <p role="alert" className="field__error">{shown.leadId}</p>}
        <SelectField label="Floor" value={group} emptyLabel={groups.length === 0 ? 'No units free for this phase' : 'Choose the floor'} options={groups.map((g) => ({ value: g.key, label: `${g.label} (${g.units.length} ${g.units.length === 1 ? 'unit' : 'units'})` }))} onChange={(x) => { setGroup(x); set({ turnIds: [] }) }} />
        {units.length > 0 && (
          <fieldset className="crew-batch__units">
            <legend>Units (up to {d.maxUnits})</legend>
            {units.map((u) => (
              <label key={u.turnId} className="row">
                <input type="checkbox" checked={v.turnIds.includes(u.turnId)} onChange={() => set({ turnIds: v.turnIds.includes(u.turnId) ? v.turnIds.filter((x) => x !== u.turnId) : [...v.turnIds, u.turnId] })} />
                <span>Unit {u.unitCode}, at {u.turnStageLabel.toLowerCase()}, move-in {formatDay(u.moveInDate)}</span>
              </label>
            ))}
          </fieldset>
        )}
        {shown.turnIds && <p role="alert" className="field__error">{shown.turnIds}</p>}
        {serverError && !(isApiError(serverError) && Object.keys(fromServer).length > 0) ? <Banner kind="warning" title="That did not work"><p>{messageOf(serverError)}</p></Banner> : null}
        <p className="muted">A crew lead takes at most {d.leadDayCapacity} units a day. Planning a batch does not move any turn.</p>
        <div className="work-actions">
          <Button icon={Plus} type="submit" disabled={busy || props.length === 0}>{busy ? 'Planning…' : 'Plan the batch'}</Button>
        </div>
      </form>
    </Dialog>
  )
}

type Pending = { batch: CrewBatchData; unit: CrewBatchUnitData }

function useBatches() {
  const { me } = useConstituent()
  const relationshipId = me?.relationship.id
  return { relationshipId, query: useCrewBatches(relationshipId), actions: useCrewBatchActions(relationshipId) }
}

function Loading({ query }: { query: ReturnType<typeof useCrewBatches> }) {
  if (query.isPending) return <Skeleton height="8rem" />
  return (
    <Banner kind="warning" title="Your crew batches could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
      <p>{isApiError(query.error) && query.error.code === 'forbidden' ? 'Your relationship does not include these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
    </Banner>
  )
}

/** Campus Crew, Turns: every batch of the company (a technician sees the ones they lead), with the plan form for the roles that plan. */
export function CrewBatchesPage() {
  const { query, actions } = useBatches()
  const [planning, setPlanning] = useState(false)
  const ask = useHelpAboutPictures()
  if (!query.data) return <Loading query={query} />
  const d = query.data.data
  return (
    <>
    {d.batches.length > 0 && <Picture id="crew-batches-calendar" data={batchCalendarPicture(d)} points={[]} onAsk={ask} />}
    {d.batches.length > 0 && <Picture id="crew-batches-capacity" data={leadBarsPicture(d)} points={[]} onAsk={ask} />}
    <Card labelledBy="crew-batches-h">
      <h2 id="crew-batches-h">Crew batches</h2>
      <p role="status">{batchSummary(d)}</p>
      <p className="muted">As of {formatDay(d.asOfDate)}. You are signed in as {d.roleName.toLowerCase()}.</p>
      {d.canPlan
        ? <p><Button icon={Plus} onClick={() => { actions.plan.reset(); setPlanning(true) }}>Plan a batch</Button></p>
        : d.planBlock && d.roleCode !== 'TECHNICIAN' && <Banner kind="warning" title="No new batch can be planned"><p>{d.planBlock}</p></Banner>}
      {d.batches.length > 0 && <ul className="card-list">{d.batches.map((b) => <BatchCard key={b.id} b={b} d={d} withUnits={false} />)}</ul>}
      <p className="muted">{d.note}</p>
      {planning && (
        <PlanDialog d={d} busy={actions.plan.isPending} serverError={actions.plan.error} onClose={() => setPlanning(false)}
          onPlan={(v) => actions.plan.mutate(v, { onSuccess: () => setPlanning(false) })} />
      )}
    </Card>
    </>
  )
}

/** Campus Crew, Turns: today's schedule, the days ahead and the rework list, where units are marked done or sent back. */
export function CrewSchedulePage() {
  const { query, actions } = useBatches()
  const [sendBack, setSendBack] = useState<Pending | null>(null)
  const ask = useHelpAboutPictures()
  if (!query.data) return <Loading query={query} />
  const d = query.data.data
  const today = todaysBatches(d.batches, d.asOfDate)
  const ahead = d.batches.filter((b) => b.workDate > d.asOfDate)
  const earlier = d.batches.filter((b) => b.workDate < d.asOfDate && b.state !== 'COMPLETE')
  const rework = reworkQueue(d.batches)
  const mark = (b: CrewBatchData, u: CrewBatchUnitData, status: 'DONE' | 'REWORK' | 'PENDING') => {
    if (status === 'REWORK') { actions.mark.reset(); setSendBack({ batch: b, unit: u }); return }
    actions.mark.mutate({ batchId: b.id, turnId: u.turnId, status, reasonCode: null })
  }
  const board = turnBoardPicture(d.batches, d.asOfDate)
  // The same buttons the unit's row carries, on the tile's detail card.
  const act = (markId: string) => {
    const [batchId, turnId] = markId.split(':')
    const batch = d.batches.find((b) => b.id === batchId)
    const unit = batch?.units.find((u) => u.turnId === turnId)
    if (!batch || !unit?.canMark) return null
    return (
      <>
        {unit.state !== 'DONE' && <Button icon={CircleCheck} className="btn--small" disabled={actions.mark.isPending || doneNotYet(batch, d.asOfDate)} onClick={() => mark(batch, unit, 'DONE')}>Mark done</Button>}
        {unit.state !== 'REWORK' && <Button icon={RotateCcw} variant="secondary" className="btn--small" disabled={actions.mark.isPending} onClick={() => mark(batch, unit, 'REWORK')}>Send back</Button>}
        {unit.state !== 'PENDING' && <Button icon={ListChecks} variant="secondary" className="btn--small" disabled={actions.mark.isPending} onClick={() => mark(batch, unit, 'PENDING')}>Back to pending</Button>}
      </>
    )
  }
  const group = (title: string, empty: string, items: readonly CrewBatchData[]) => (
    <Card>
      <h3>{title}</h3>
      {items.length === 0 ? <p className="muted">{empty}</p> : <ul className="card-list">{items.map((b) => <BatchCard key={b.id} b={b} d={d} withUnits onMark={mark} />)}</ul>}
    </Card>
  )
  return (
    <>
      <Card labelledBy="crew-schedule-h">
        <h2 id="crew-schedule-h">Day schedule and rework</h2>
        <p role="status">{batchSummary(d)}</p>
        <p className="muted">As of {formatDay(d.asOfDate)}.</p>
        {actions.mark.isError && !sendBack && <Banner kind="warning" title="That did not work"><p>{messageOf(actions.mark.error)}</p></Banner>}
      </Card>
      <Picture id="crew-schedule-board" data={board} points={turnBoardPoints(board)} action={(m) => act(m.id)} onAsk={ask} headline />
      {group('Today', 'No batch is planned for today.', today)}
      {earlier.length > 0 && group('Past their day', 'Nothing is past its day.', earlier)}
      <Card>
        <h3>Sent back for rework</h3>
        {rework.length === 0 ? <p className="muted">No unit is waiting for rework.</p> : (
          <ul className="card-list">
            {rework.map(({ batch, unit }) => (
              <li key={batch.id + unit.turnId} className="card-item">
                <p><strong>Unit {unit.unitCode}</strong> · {batchTitle(batch)} · {formatDay(batch.workDate)}</p>
                <p className="muted">{unit.reasonTitle ?? 'Sent back'}.</p>
                {unit.canMark && <p className="row"><Button icon={ListChecks} variant="secondary" disabled={actions.mark.isPending} onClick={() => mark(batch, unit, 'PENDING')}>Back to pending</Button></p>}
              </li>
            ))}
          </ul>
        )}
      </Card>
      {group('Coming up', 'Nothing is planned for the days ahead.', ahead)}
      {sendBack && (
        <ReasonDialog unit={sendBack.unit} reasons={d.reworkReasons} busy={actions.mark.isPending} error={actions.mark.isError ? messageOf(actions.mark.error) : ''} onClose={() => setSendBack(null)}
          onConfirm={(code) => actions.mark.mutate({ batchId: sendBack.batch.id, turnId: sendBack.unit.turnId, status: 'REWORK', reasonCode: code }, { onSuccess: () => setSendBack(null) })} />
      )}
    </>
  )
}
