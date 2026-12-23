import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getCollectionsForecast } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { SelectField } from '../../../shared/ui/Field'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ForecastStairs } from './ForecastStairs'
import { accuracyText, HORIZONS, monthText, percentText } from '../logic/collections'
import { TableWrap } from '../../../shared/ui/TableWrap'

/** Forecast cash collections for the selected scope. The method, the backtest and the receivables context all come from the server. */
export function CollectionsForecastCard() {
  const { owner, selection } = useWorkspace()
  const filters = selection ? dashboardQuery(selection) : null
  const [horizon, setHorizon] = useState('3')
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'collections-forecast', { ...(filters ?? {}), horizon }), queryFn: ({ signal }) => getCollectionsForecast(filters ?? {}, Number(horizon), signal), enabled: filters !== null })
  if (!filters) return null
  const d = q.data?.data
  const money = (n: number) => new Intl.NumberFormat('en', { style: 'currency', currency: d?.currencyCode ?? 'USD', maximumFractionDigits: 0 }).format(n)
  return (
    <section aria-labelledby="collections-heading" className="page__section">
      <h2 id="collections-heading">Cash collections forecast</h2>
      <SelectField label="Months to forecast" value={horizon} options={HORIZONS.map((h) => ({ value: String(h), label: String(h) }))} onChange={setHorizon} />
      {q.isError && <p role="alert">The collections forecast could not be loaded.</p>}
      {q.isPending && <p>Loading the collections forecast…</p>}
      {d && d.baselineMonthly == null && <p>There is not enough cash history in this scope to forecast. At least three of the last six closed months need cash applied.</p>}
      {d && d.baselineMonthly != null && <ForecastStairs data={d} />}
      {d && d.baselineMonthly != null && (
        <TableWrap>
          <table className="table">
            <caption className="visually-hidden">Forecast net cash received by month</caption>
            <thead><tr><th scope="col">Month</th><th scope="col">Forecast net received</th></tr></thead>
            <tbody>{d.forecast.map((f) => <tr key={f.month}><th scope="row">{monthText(f.month)}</th><td>{money(f.amount)}</td></tr>)}</tbody>
          </table>
        </TableWrap>
      )}
      {d && (
        <>
          <p>{accuracyText(d.wape, d.backtests.length)}</p>
          <p>Open receivables {money(d.openReceivables)}, of which {money(d.pastDueReceivables)} is past due ({percentText(d.pastDueShare)}).</p>
          <p className="muted">{d.method} Past months: {d.history.map((h) => `${monthText(h.month)} ${money(h.netReceived)}`).join(', ')}.</p>
        </>
      )}
      {q.data?.meta.warnings?.map((w) => <p key={w} className="muted">{w}</p>)}
    </section>
  )
}
