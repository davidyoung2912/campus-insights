import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { advanceSeason, decideInSeason, endSeason, getSeason, resetSeason, startSeason } from '../../../shared/api/seasonEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { SeasonData, SeasonLeverData, SeasonRunData } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, CircleStop, FlaskConical, Play, RotateCcw, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { formatDate, formatValue, formatVariance } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { propertyBars, weekTrack } from '../logic/pictures'

const FOLLOW_UP = ['Slow', 'Standard', 'Fast']
/** The seasons about work to get through; the rest are about signings. */
const WORK_SEASONS = new Set(['STORM', 'TURNS'])

/** A simulated season (industry expansion V7a): choose per property, play a week, compare with the seeded path, then reset. */
export default function SeasonScreen() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const season = useQuery({ queryKey: queryKeys.work(owner, 'season'), queryFn: ({ signal }) => getSeason(signal) })
  // A season changes figures on every screen, so everything read before is stale.
  const change = useMutation({ mutationFn: (work: () => Promise<unknown>) => work(), onSettled: () => client.invalidateQueries() })
  const data = season.data?.data
  const run = data?.run ?? null
  const held = !!run && run.state !== 'RESET'
  const onAsk = useAskAboutMark('Season')
  const [week, setWeek] = useState('')

  return (
    <>
      <PageHeader title="Season" subtext="A simulated stretch of weeks that answers your choices, then is put back" back icon={FlaskConical} />
      <div className="page">
        {season.isPending && <p role="status">Loading the season</p>}
        {season.isError && <p role="alert">The season could not be loaded.</p>}
        {change.isError && <Banner kind="warning" title="Not done"><p>{saveProblem(change.error)}</p></Banner>}
        {change.isPending && <p role="status">Working</p>}
        {data && !held && <Start data={data} busy={change.isPending} onStart={(body) => change.mutate(() => startSeason(body))} />}
        {data && run && held && <Held data={data} run={run} busy={change.isPending} act={change.mutate} />}
        {run && held && <Picture id="season-weeks" data={weekTrack(run)} onAsk={onAsk} />}
        {run && (run.weeks?.length ?? 0) > 1 && (
          <SelectField label="Replay to the end of" value={week} emptyLabel="Now" options={(run.weeks ?? []).map((w) => ({ value: String(w.weekNo), label: `Week ${w.weekNo}` }))} onChange={setWeek} />
        )}
        {run && <Picture id="season-properties" data={propertyBars(run, WORK_SEASONS.has(run.seasonCode), week ? Number(week) : undefined)} onAsk={onAsk} />}
        {run && <Results run={run} />}
      </div>
    </>
  )
}

function Start({ data, busy, onStart }: { data: SeasonData; busy: boolean; onStart: (body: { seasonCode: string; weeks: number; propertyIds: string[] }) => void }) {
  const { filters } = useWorkspace()
  const [code, setCode] = useState('')
  const [weeks, setWeeks] = useState('')
  const [left, setLeft] = useState<ReadonlySet<string>>(new Set())
  const kind = data.kinds.find((k) => k.code === code) ?? data.kinds[0]
  const properties = filters?.properties ?? []
  const chosen = properties.map((p) => p.propertyId).filter((id) => !left.has(id))
  const last = data.run
  if (!data.canRun) return <Card><p role="status">No season is being played. Someone who runs seasons can start one.</p></Card>
  if (!kind) return null
  const submit = (e: FormEvent) => { e.preventDefault(); onStart({ seasonCode: kind.code, weeks: Number(weeks || kind.defaultWeeks), propertyIds: chosen }) }
  return (
    <Card>
      {last?.checkResult && (
        <Banner kind={last.checkResult === 'PASS' ? 'success' : 'danger'} title={`Last reset: ${last.checkResult === 'PASS' ? 'the data is as it was' : 'the data does not match. Do a full database reset'}`}>
          <p>{last.journalRows} rows journalled, put back in {last.resetMilliseconds} ms.</p>
        </Banner>
      )}
      <form className="form-flow" onSubmit={submit} noValidate>
        <SelectField label="Season" value={kind.code} options={data.kinds.map((k) => ({ value: k.code, label: k.title }))} onChange={setCode} />
        <Field label="Weeks" type="number" min={2} max={12} value={weeks || String(kind.defaultWeeks)} onChange={(e) => setWeeks(e.target.value)} />
        <Button icon={Play} type="submit" disabled={busy || chosen.length === 0}>Start Season</Button>
      </form>
      <p className="muted">{kind.description}</p>
      <details>
        <summary>{chosen.length} of {properties.length} properties</summary>
        <ul className="plain">
          {properties.map((p) => (
            <li key={p.propertyId}>
              <label><input type="checkbox" checked={!left.has(p.propertyId)}
                onChange={() => setLeft((now) => { const next = new Set(now); if (!next.delete(p.propertyId)) next.add(p.propertyId); return next })} /> {p.propertyName}</label>
            </li>
          ))}
        </ul>
      </details>
    </Card>
  )
}

function Held({ data, run, busy, act }: { data: SeasonData; run: SeasonRunData; busy: boolean; act: (work: () => Promise<unknown>) => void }) {
  const [confirming, setConfirming] = useState(false)
  const running = run.state === 'RUNNING'
  const left = run.totalWeeks - run.weekNo
  return (
    <Card>
      <div className="item-row">
        <h2>{run.title}: week {run.weekNo} of {run.totalWeeks}, {formatDate(run.seasonDate)}</h2>
        {data.canRun && (
          <div className="item-row">
            {running && left > 0 && <Button icon={Play} disabled={busy} onClick={() => act(advanceSeason)}>Play a Week</Button>}
            {running && <Button icon={CircleStop} variant="secondary" disabled={busy} onClick={() => act(endSeason)}>End Season</Button>}
            <Button icon={RotateCcw} variant="secondary" disabled={busy} onClick={() => setConfirming(true)}>Reset</Button>
          </div>
        )}
      </div>
      {running && left > 0 && <Decide run={run} levers={data.levers} busy={busy} onDecide={(body) => act(() => decideInSeason(body))} />}
      {confirming && (
        <Dialog title="Reset the season" subtext="Every figure the season changed goes back to what it was" icon={RotateCcw} onClose={() => setConfirming(false)}>
          <div className="dialog__body">
            <div className="item-row">
              <Button icon={Check} onClick={() => { setConfirming(false); act(resetSeason) }}>Reset</Button>
              <Button icon={X} variant="secondary" onClick={() => setConfirming(false)}>Cancel</Button>
            </div>
          </div>
        </Dialog>
      )}
    </Card>
  )
}

function Decide({ run, levers, busy, onDecide }: { run: SeasonRunData; levers: SeasonLeverData[]; busy: boolean; onDecide: (body: { propertyId: string; leverCode: string; value: number }) => void }) {
  const [propertyId, setPropertyId] = useState('')
  const [code, setCode] = useState('')
  const [value, setValue] = useState('')
  const property = run.properties.find((p) => p.propertyId === propertyId) ?? run.properties[0]
  const lever = levers.find((l) => l.code === code) ?? levers[0]
  if (!property || !lever) return null
  const submit = (e: FormEvent) => { e.preventDefault(); if (value !== '') onDecide({ propertyId: property.propertyId, leverCode: lever.code, value: Number(value) }); setValue('') }
  return (
    <form className="form-flow" onSubmit={submit} noValidate>
      <SelectField label="Property" value={property.propertyId} options={run.properties.map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
      <SelectField label="Change" value={lever.code} options={levers.map((l) => ({ value: l.code, label: l.label }))} onChange={(v) => { setCode(v); setValue('') }} />
      <Field label={`To (${lever.min} to ${lever.max}${lever.unit ? ` ${lever.unit}` : ''})`} type="number" min={lever.min} max={lever.max} value={value} onChange={(e) => setValue(e.target.value)} />
      <Button icon={Check} type="submit" disabled={busy || value === ''}>Set for Week {run.weekNo + 1}</Button>
    </form>
  )
}

function WorkResults({ run }: { run: SeasonRunData }) {
  return (
    <TableWrap>
      <table className="table">
        <thead><tr><th>Property</th><th>Choices now</th><th>Work orders cleared</th><th>Units ready</th><th>Cost</th></tr></thead>
        <tbody>
          {run.properties.map((p) => (
            <tr key={p.propertyId}>
              <th scope="row">{p.propertyName}</th>
              <td>{p.extraHours} h, {p.crews === 1 ? 'outside crews' : 'own staff'}</td>
              <td>{p.workDone} of {p.workOpened}</td>
              <td>{p.turnsReady} of {p.turnsOpened}</td>
              <td>{formatValue(p.leasingCost + p.otherCost, 'CURRENCY')}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </TableWrap>
  )
}

function Results({ run }: { run: SeasonRunData }) {
  if (WORK_SEASONS.has(run.seasonCode)) {
    return (
      <Card>
        <h2>{run.state === 'RUNNING' ? 'Work so far' : 'Debrief: the work'}</h2>
        <WorkResults run={run} />
      </Card>
    )
  }
  return (
    <>
      <Card>
        <h2>{run.state === 'RUNNING' ? 'So far, against the seeded path' : 'Debrief: against the seeded path'}</h2>
        <TableWrap>
          <table className="table">
            <thead><tr><th>Property</th><th>Choices now</th><th>Leases, no action or shock</th><th>Leases, this season</th><th>Difference</th><th>Cost</th><th>Yearly rent difference</th></tr></thead>
            <tbody>
              {run.properties.map((p) => (
                <tr key={p.propertyId}>
                  <th scope="row">{p.propertyName}</th>
                  <td>rent {p.rentPercent}%, {formatValue(p.concession, 'CURRENCY')} concession, {FOLLOW_UP[p.followUp]} follow-up, {p.extraHours} h</td>
                  <td>{p.seededLeases}</td>
                  <td>{p.simulatedLeases}</td>
                  <td>{formatVariance(p.simulatedLeases - p.seededLeases)}</td>
                  <td>{formatValue(p.concessionCost + p.leasingCost + p.otherCost, 'CURRENCY')}</td>
                  <td>{formatVariance(p.annualRentDifference, 'CURRENCY')}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </TableWrap>
      </Card>
      {run.decisions.length > 0 && (
        <Card>
          <h2>What was decided</h2>
          <ul className="plain">
            {run.decisions.map((d, n) => <li key={n}>Week {d.weekNo}: {d.propertyName}, {d.leverCode.toLowerCase()} to {d.value} <span className="muted">{d.byName}</span></li>)}
          </ul>
        </Card>
      )}
    </>
  )
}
