import { useState, type ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { ManagerFinding, ManagerMeasures, ManagerPlan, ManagerRecovery, ManagerTable } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, CircleSlash, FilePlus, ListPlus, RefreshCw, Save, ThumbsUp } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { briefTilesPicture, findingRailPicture, findingRowId, findingTilesPicture, measureSeriesPicture, planBarsPicture, planRailPicture } from '../domain/leasingRecoveryPictures'
import { formatDay } from '../domain/familyTasks'
import { EXTRA_OPTIONS, managerRoute, type ManagerPage } from '../domain/leasingManager'
import {
  useLateOpenings,
  useAddPlan, useApproveBrief, useClosePlan, useDraftBrief, useManagerMeasures, useManagerRecovery, useMilestone, usePlanCheck, useReviewFinding,
} from '../hooks/useLeasingManager'

const day = (iso: string) => formatDay(iso.slice(0, 10))
const options = (list: readonly { code: string; label: string }[]) => list.map((c) => ({ value: c.code, label: c.label }))
const percent = (v: number | null | undefined) => (v == null ? 'Not available' : `${v.toFixed(1)}%`)
const words = (code: string) => code.charAt(0) + code.slice(1).toLowerCase().replaceAll('_', ' ')

function Failed({ error }: { error: unknown }) {
  if (!error) return null
  const fields = isApiError(error) ? Object.values(error.fieldErrors ?? {}).flat() : []
  return <p role="alert" className="field__error">{fields.length > 0 ? fields.join(' ') : isApiError(error) ? error.message : 'That did not work and nothing was saved.'}</p>
}

const Badge = ({ tone, children }: { tone: 'good' | 'warn' | 'neutral'; children: ReactNode }) => <span className={`family-badge family-badge--${tone}`}>{children}</span>

function Unavailable({ error, retry }: { error: unknown; retry: () => void }) {
  return (
    <Banner kind="warning" title="This page could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={retry}>Try again</Button>}>
      <p>{isApiError(error) && error.code === 'forbidden' ? 'Only a leasing manager has these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
    </Banner>
  )
}

function Table({ table, id }: { table: ManagerTable; id: string }) {
  return (
    <Card labelledBy={id}>
      <h2 id={id}>{table.title}</h2>
      {table.note && <p className="muted">{table.note}</p>}
      {table.rows.length === 0 ? <p className="muted">{table.empty}</p> : (
        <TableWrap>
          <table className="table">
            <thead><tr>{table.columns.map((c) => <th key={c} scope="col">{c}</th>)}</tr></thead>
            <tbody>
              {table.rows.map((r, i) => (
                <tr key={i}>
                  <th scope="row">{r.cells[0]}{r.flag && <> <Badge tone="warn">Look</Badge></>}</th>
                  {r.cells.slice(1).map((c, j) => <td key={j}>{c}</td>)}
                </tr>
              ))}
            </tbody>
          </table>
        </TableWrap>
      )}
    </Card>
  )
}

/** One of the nine measure pages: the server's tables for the chosen property. */
function MeasurePage({ page }: { page: ManagerPage }) {
  const [params, setParams] = useSearchParams()
  const property = params.get('property') ?? ''
  const extra = Number(params.get('extra') ?? '0') || 0
  const q = useManagerMeasures(property, page === 'capacity' ? extra : 0)
  const ask = useHelpAboutPictures()
  const set = (key: string, value: string) =>
    setParams((p) => { if (value && value !== '0') p.set(key, value); else p.delete(key); return p }, { replace: true, preventScrollReset: true })
  if (q.isPending) return <Skeleton height="12rem" />
  if (q.isError || !q.data) return <Unavailable error={q.error} retry={() => void q.refetch()} />
  const d: ManagerMeasures = q.data.data
  const section = d.sections.find((s) => s.code === page)
  return (
    <>
      <div className="form-flow">
        <SelectField label="Property" value={property} emptyLabel="All my properties" options={d.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={(v) => set('property', v)} />
        {page === 'capacity' && <SelectField label="What if" value={String(extra)} options={EXTRA_OPTIONS} onChange={(v) => set('extra', v)} />}
      </div>
      {section?.tables.map((t) => t.series && <Picture key={t.series.title} id={`mg-picture-${page}`} data={measureSeriesPicture(t.series)} points={[]} onAsk={ask} />)}
      {section?.tables.map((t, i) => <Table key={t.title} table={t} id={`mg-${page}-${i}`} />)}
      <p className="muted">{section?.note} As of {formatDay(d.asOf)}.</p>
    </>
  )
}

export const ManagerFunnelPage = () => <MeasurePage page="funnel" />
export const ManagerCoveragePage = () => <MeasurePage page="coverage" />
export const ManagerConversionPage = () => <MeasurePage page="conversion" />
export const ManagerResponsePage = () => <MeasurePage page="response" />
export const ManagerCapacityPage = () => <MeasurePage page="capacity" />
export const ManagerFalloutPage = () => <MeasurePage page="fallout" />
export const ManagerOffersPage = () => <MeasurePage page="offers" />
export const ManagerSourcesPage = () => <MeasurePage page="sources" />
export const ManagerPeersPage = () => <MeasurePage page="peers" />

function Recovery({ children }: { children: (d: ManagerRecovery) => ReactNode }) {
  const q = useManagerRecovery()
  if (q.isPending) return <Skeleton height="12rem" />
  if (q.isError || !q.data) return <Unavailable error={q.error} retry={() => void q.refetch()} />
  return <>{children(q.data.data)}<p className="muted">{q.data.data.note}</p></>
}

function ReviewForm({ finding, data }: { finding: ManagerFinding; data: ManagerRecovery }) {
  const save = useReviewFinding()
  const [action, setAction] = useState('ACKNOWLEDGED')
  const [ownerId, setOwner] = useState('')
  const [reason, setReason] = useState('')
  const [deferUntil, setUntil] = useState('')
  const owners = data.owners.filter((o) => o.propertyIds.includes(finding.propertyId))
  return (
    <div className="form-flow">
      <SelectField label="Do" value={action} options={[{ value: 'ACKNOWLEDGED', label: 'Acknowledge' }, { value: 'ASSIGNED', label: 'Assign' }, { value: 'DEFERRED', label: 'Defer' }]} onChange={setAction} />
      {action === 'ASSIGNED' && <SelectField label="To" value={ownerId} emptyLabel="Choose" options={owners.map((o) => ({ value: o.id, label: o.name }))} onChange={setOwner} />}
      {action === 'DEFERRED' && (
        <>
          <SelectField label="Why" value={reason} emptyLabel="Choose" options={options(data.deferReasons)} onChange={setReason} />
          <Field label="Until" type="date" min={data.today} value={deferUntil} onChange={(e) => setUntil(e.target.value)} />
        </>
      )}
      <Button icon={Check} disabled={save.isPending} onClick={() => save.mutate({ id: finding.id, body: { action, ownerId: ownerId || null, reason: reason || null, deferUntil: deferUntil || null } })}>Save</Button>
      <Failed error={save.error} />
    </div>
  )
}

export function ManagerFindingsPage() {
  const ask = useHelpAboutPictures()
  return (
    <Recovery>
      {(d) => d.findings.length === 0 ? <p className="muted">Mycroft has no open leasing finding at your properties.</p> : (
        <>
        <Picture id="leasing-manager-findings" data={findingTilesPicture(d.findings)} points={[]} onAsk={ask} />
        <Picture id="leasing-manager-finding-dates" data={findingRailPicture(d.findings, d.today)} points={[]} onAsk={ask} />
        <ul className="family-tasks">
          {d.findings.map((f) => (
            <li key={f.id} id={findingRowId(f.id)} className="family-task">
              <div>
                <strong>{f.title}</strong> <Badge tone={f.severity === 'HIGH' || f.severity === 'CRITICAL' ? 'warn' : 'neutral'}>{words(f.severity)}</Badge>
                <p>{f.summary}</p>
                <p className="muted">{f.propertyName}. {f.ruleCode} {f.ruleName}, version {f.ruleVersion}. Opened {day(f.openedAtUtc)}.</p>
                <ul>{f.evidence.map((e) => <li key={e}>{e}</li>)}</ul>
                {f.review && (
                  <p><Badge tone="good">{words(f.review.state)}</Badge> by {f.review.by}{f.review.owner ? `, to ${f.review.owner}` : ''}{f.review.deferUntil ? `, until ${formatDay(f.review.deferUntil)} (${f.review.reason})` : ''}.</p>
                )}
                <ReviewForm finding={f} data={d} />
              </div>
            </li>
          ))}
        </ul>
        </>
      )}
    </Recovery>
  )
}

function PlanCard({ plan, today }: { plan: ManagerPlan; today: string }) {
  const ask = useHelpAboutPictures()
  const milestone = useMilestone()
  const check = usePlanCheck()
  const close = useClosePlan()
  const [note, setNote] = useState('')
  const open = plan.status === 'OPEN'
  return (
    <Card labelledBy={`pl-${plan.id}`}>
      <h2 id={`pl-${plan.id}`}>{plan.measureLabel}, {plan.propertyName}</h2>
      <p>Baseline {percent(plan.baseline)} on {formatDay(plan.baselineDate)}, now {percent(plan.current)}, target {percent(plan.target)}.</p>
      <Picture id={`leasing-plan-${plan.id}`} data={planBarsPicture(plan)} points={[]} onAsk={ask} />
      <Picture id={`leasing-plan-dates-${plan.id}`} data={planRailPicture(plan, today)} points={[]} onAsk={ask} />
      <p><Badge tone={plan.verdict === 'TARGET_MET' || plan.verdict === 'IMPROVING' ? 'good' : plan.verdict === 'WORSE' ? 'warn' : 'neutral'}>{words(plan.verdict)}</Badge> {plan.verdictText}</p>
      <p className="muted">{words(plan.status)}. Owner {plan.owner}, review on {formatDay(plan.reviewOn)}. {plan.tactics.join('. ')}.</p>
      {plan.milestones.map((m) => (
        <label key={m.id} className="choice">
          <input type="checkbox" checked={m.done} disabled={!open || milestone.isPending} onChange={(e) => milestone.mutate({ planId: plan.id, id: m.id, done: e.target.checked })} />
          <span>{m.title}, due {formatDay(m.dueOn)}</span>
        </label>
      ))}
      {plan.checks.length > 0 && <ul>{plan.checks.map((c, i) => <li key={i}>{formatDay(c.checkedOn)}: {percent(c.value)}{c.note ? `, ${c.note}` : ''} ({c.by})</li>)}</ul>}
      {open && (
        <div className="form-flow">
          <Field label="Note for a check" value={note} maxLength={300} onChange={(e) => setNote(e.target.value)} />
          <Button icon={Save} disabled={check.isPending} onClick={() => check.mutate({ planId: plan.id, note: note || null }, { onSuccess: () => setNote('') })}>Record a check</Button>
          <Button icon={Check} variant="secondary" disabled={close.isPending} onClick={() => close.mutate({ planId: plan.id, status: 'COMPLETED' })}>Mark completed</Button>
          <Button icon={CircleSlash} variant="secondary" disabled={close.isPending} onClick={() => close.mutate({ planId: plan.id, status: 'CANCELLED' })}>Cancel plan</Button>
        </div>
      )}
      <Failed error={milestone.error ?? check.error ?? close.error} />
    </Card>
  )
}

function PlanForm({ data }: { data: ManagerRecovery }) {
  const save = useAddPlan()
  const [propertyId, setProperty] = useState(data.properties[0]?.id ?? '')
  const [measureCode, setMeasure] = useState(data.measures[0]?.code ?? '')
  const [target, setTarget] = useState('')
  const [ownerId, setOwner] = useState('')
  const [reviewOn, setReview] = useState('')
  const [tactics, setTactics] = useState<readonly string[]>([])
  const [title, setTitle] = useState('')
  const [dueOn, setDue] = useState('')
  const owners = data.owners.filter((o) => o.propertyIds.includes(propertyId))
  const now = data.currentValues.find((v) => v.propertyId === propertyId && v.measureCode === measureCode)?.value
  const lower = data.measures.find((m) => m.code === measureCode)?.lowerIsBetter
  return (
    <Card labelledBy="mg-new">
      <h2 id="mg-new">New recovery plan</h2>
      <div className="form-flow">
        <SelectField label="Property" value={propertyId} options={data.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={(v) => { setProperty(v); setOwner('') }} />
        <SelectField label="Measure" value={measureCode} options={options(data.measures)} onChange={setMeasure} />
        <Field label="Target, percent" type="number" min={0} max={200} hint={`Now ${percent(now)}. ${lower ? 'Lower is better.' : 'Higher is better.'}`} value={target} onChange={(e) => setTarget(e.target.value)} />
        <SelectField label="Owner" value={ownerId} emptyLabel="Choose" options={owners.map((o) => ({ value: o.id, label: o.name }))} onChange={setOwner} />
        <Field label="Review on" type="date" min={data.today} value={reviewOn} onChange={(e) => setReview(e.target.value)} />
      </div>
      <fieldset>
        <legend>Tactics</legend>
        {data.tactics.map((t) => (
          <label key={t.code} className="choice">
            <input type="checkbox" checked={tactics.includes(t.code)} onChange={(e) => setTactics(e.target.checked ? [...tactics, t.code] : tactics.filter((x) => x !== t.code))} />
            <span>{t.label}</span>
          </label>
        ))}
      </fieldset>
      <div className="form-flow">
        <Field label="First milestone (optional)" value={title} maxLength={120} onChange={(e) => setTitle(e.target.value)} />
        <Field label="Milestone due" type="date" min={data.today} value={dueOn} onChange={(e) => setDue(e.target.value)} />
        <Button icon={ListPlus} disabled={save.isPending || !target || !ownerId || !reviewOn || tactics.length === 0}
          onClick={() => save.mutate(
            { propertyId, measureCode, target: Number(target), ownerId, reviewOn, tactics: [...tactics], milestones: title ? [{ title, dueOn: dueOn || null }] : [] },
            { onSuccess: () => { setTarget(''); setTitle(''); setDue(''); setTactics([]) } },
          )}>Create plan</Button>
      </div>
      <Failed error={save.error} />
    </Card>
  )
}

/** Signed beds in units that will not be ready for an opening. Nothing shows when no opening is late. */
function LateOpeningsCard() {
  const q = useLateOpenings()
  const rows = q.data?.data ?? []
  if (rows.length === 0) return null
  return (
    <Card labelledBy="late-open-h">
      <h2 id="late-open-h">Openings running late</h2>
      <ul>
        {rows.map((o) => <li key={o.propertyName}><strong>{o.propertyName}</strong>: opens {formatDay(o.plannedOpenDate)}. {o.unitsLate} units forecast later, holding {o.signedBeds} signed beds.</li>)}
      </ul>
    </Card>
  )
}

export function ManagerPlansPage() {
  return (
    <Recovery>
      {(d) => (
        <>
          <LateOpeningsCard />
          {d.plans.length === 0 && <p className="muted">No recovery plan yet.</p>}
          {d.plans.map((p) => <PlanCard key={p.id} plan={p} today={d.today} />)}
          <PlanForm data={d} />
        </>
      )}
    </Recovery>
  )
}

export function ManagerBriefPage() {
  const ask = useHelpAboutPictures()
  const draft = useDraftBrief()
  const approve = useApproveBrief()
  return (
    <Recovery>
      {(d) => (
        <>
          <div className="form-flow">
            <Button icon={FilePlus} disabled={draft.isPending} onClick={() => draft.mutate(undefined)}>Draft this week’s brief</Button>
            <p className="muted">Built by fixed rules from the figures, with no model. Approve it before you share it; nothing is sent.</p>
          </div>
          <Failed error={draft.error ?? approve.error} />
          {d.briefs.map((b) => (
            <Card key={b.id} labelledBy={`br-${b.id}`}>
              <h2 id={`br-${b.id}`}>Week of {formatDay(b.weekStart)}</h2>
              <p>
                <Badge tone={b.status === 'APPROVED' ? 'good' : 'neutral'}>{b.status === 'APPROVED' ? 'Approved to share' : 'Draft'}</Badge> Drafted {day(b.createdAtUtc)}.
              </p>
              <Picture id={`leasing-brief-${b.id}`} data={briefTilesPicture(b)} points={[]} onAsk={ask} />
              {([['What was recorded', b.content.facts], ['Possible readings, not findings', b.content.interpretations], ['Missing', b.content.missing], ['Still open', b.content.openItems]] as const)
                .filter(([, lines]) => lines.length > 0)
                .map(([heading, lines]) => (
                  <section key={heading}>
                    <h3>{heading}</h3>
                    <ul>{lines.map((l, i) => <li key={i}>{l.text} <Link to={managerRoute(l.page)}>See it</Link></li>)}</ul>
                  </section>
                ))}
              {b.status === 'DRAFT' && <Button icon={ThumbsUp} disabled={approve.isPending} onClick={() => approve.mutate(b.id)}>Approve</Button>}
            </Card>
          ))}
        </>
      )}
    </Recovery>
  )
}
