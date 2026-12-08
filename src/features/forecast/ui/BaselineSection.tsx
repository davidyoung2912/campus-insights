import { useState } from 'react'
import { createForecastVersion } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { BacktestData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { FanChart } from '../../../shared/widgets/ui/FanChart'
import { useForecastMutation, useOccupancyForecast, usePaceForecast } from '../hooks/useForecast'
import { beds, canCreate, percent, rangeText } from '../logic/forecastModel'
import { Save } from '../../../shared/ui/icons'
import { TableWrap } from '../../../shared/ui/TableWrap'

function Backtest({ b }: { b: BacktestData }) {
  if (b.count === 0) return <p className="muted">Not enough history to backtest this baseline.</p>
  return (
    <p className="muted">
      Backtest over {b.count} past forecasts: error {percent(b.wape)}, bias {b.bias == null ? 'n/a' : `${b.bias >= 0 ? '+' : ''}${(b.bias * 100).toFixed(1)}%`} (positive means it forecast too high).
    </p>
  )
}

/** The two live baselines for the selected scope, each labelled BASELINE with its method, range and backtest. A person who may create versions can store either one as a draft. */
export function BaselineSection() {
  const { user } = useWorkspace()
  const permissions = user?.permissions ?? []
  const pace = usePaceForecast()
  const occ = useOccupancyForecast()
  const create = useForecastMutation(createForecastVersion)
  const [saved, setSaved] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const store = (modelCode: 'LEASING_PACE' | 'OCCUPANCY') => {
    setSaved(null)
    setError(null)
    create.mutate({ modelCode }, {
      onSuccess: (r) => setSaved(`Saved as draft version ${r.data.versionNumber}. Someone else needs to review it.`),
      onError: (e) => setError(isApiError(e) && e.code === 'conflict' ? 'There is nothing to store for this scope yet.' : 'The draft could not be saved.'),
    })
  }
  const p = pace.data?.data
  const o = occ.data?.data
  return (
    <section aria-labelledby="baseline-heading" className="page__section">
      <h2 id="baseline-heading">Baselines</h2>
      <p className="muted">Baselines are simple, explainable projections from earlier terms and months. They are not published forecasts until a version is reviewed and published.</p>
      {saved && <Banner kind="success" title={saved} />}
      {error && <Banner kind="danger" title={error} />}
      <Card labelledBy="pace-heading">
        <h3 id="pace-heading">Leasing pace at term start <span className="badge">BASELINE</span></h3>
        {pace.isPending && <p>Loading…</p>}
        {pace.isError && <p role="alert">The leasing pace baseline could not be loaded.</p>}
        {p && (p.forecastNetLeasedBeds == null
          ? <p>No forecast: {p.unavailableReason === 'NoData' ? 'there is no upcoming term with a pace snapshot, or no earlier term at the same milestone.' : 'not available.'}</p>
          : (
            <>
              <p><strong>{beds(p.forecastNetLeasedBeds)}</strong> net leased beds at term start for {p.academicYearCode}, {percent(p.forecastRate)} of target. Range {rangeText(p.rangeLow, p.rangeHigh, beds)}.</p>
              <p>Today, {p.daysBeforeTermStart} days before term start: {beds(p.currentNetLeasedBeds)} beds, {percent(p.currentRate)} of the {beds(p.targetBeds)} target. Based on {p.earlierTerms} earlier term{p.earlierTerms === 1 ? '' : 's'}.</p>
              <Backtest b={p.backtest} />
            </>
          ))}
        {p && <p className="muted">{p.method}</p>}
        {canCreate(permissions) && <Button icon={Save} variant="secondary" onClick={() => store('LEASING_PACE')} disabled={create.isPending || p?.forecastNetLeasedBeds == null}>Save as draft version</Button>}
      </Card>
      <Card labelledBy="occ-heading">
        <h3 id="occ-heading">Physical occupancy by month <span className="badge">BASELINE</span></h3>
        {occ.isPending && <p>Loading…</p>}
        {occ.isError && <p role="alert">The occupancy baseline could not be loaded.</p>}
        {o && o.months.length > 1 && <FanChart title="Forecast physical occupancy by month with its range" unit="PERCENT" points={o.months.map((m) => ({ label: m.month.slice(0, 7), value: m.rate ?? null, low: m.rangeLow ?? null, high: m.rangeHigh ?? null }))} anchor={o.latestMonth && o.latestRate != null ? { label: o.latestMonth.slice(0, 7), value: o.latestRate } : undefined} />}
        {o && o.months.length > 0 && (
          <TableWrap>
            <table className="table">
              <caption className="visually-hidden">Forecast physical occupancy by month</caption>
              <thead><tr><th scope="col">Month</th><th scope="col" className="num">Forecast</th><th scope="col" className="num">Range</th></tr></thead>
              <tbody>
                {o.months.map((m) => (
                  <tr key={m.month}><th scope="row">{m.month.slice(0, 7)}</th><td className="num">{percent(m.rate)}</td><td className="num">{rangeText(m.rangeLow, m.rangeHigh, (v) => percent(v))}</td></tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
        )}
        {o && <p className="muted">Latest month {o.latestMonth?.slice(0, 7) ?? 'n/a'}: {percent(o.latestRate)}.</p>}
        {o && <Backtest b={o.backtest} />}
        {o && <p className="muted">{o.method}</p>}
        {canCreate(permissions) && <Button icon={Save} variant="secondary" onClick={() => store('OCCUPANCY')} disabled={create.isPending || !o || o.months.every((m) => m.rate == null)}>Save as draft version</Button>}
      </Card>
    </section>
  )
}
