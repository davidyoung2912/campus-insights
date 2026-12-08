import { Card } from '../../../shared/ui/Card'
import { useForecastAccuracy } from '../hooks/useForecast'
import { modelWord, percent } from '../logic/forecastModel'
import { TableWrap } from '../../../shared/ui/TableWrap'

/** Published versions scored against what happened, once their target dates have passed. Beds and rates are never added together. */
export function AccuracySection() {
  const q = useForecastAccuracy()
  const d = q.data?.data
  return (
    <section aria-labelledby="accuracy-heading" className="page__section">
      <h2 id="accuracy-heading">Forecast accuracy</h2>
      {q.isPending && <p>Loading…</p>}
      {q.isError && <p role="alert">The accuracy report could not be loaded.</p>}
      {q.data && q.data.meta.warnings?.map((w) => <p key={w} className="muted">{w}</p>)}
      {d && d.versions.length > 0 && (
        <Card>
          <TableWrap>
            <table className="table">
              <caption className="visually-hidden">Published forecast versions against actuals</caption>
              <thead><tr><th scope="col">Forecast</th><th scope="col">Version</th><th scope="col" className="num">Compared</th><th scope="col" className="num">Error</th><th scope="col" className="num">Bias</th></tr></thead>
              <tbody>
                {d.versions.map((v) => (
                  <tr key={v.versionId}>
                    <th scope="row">{modelWord(v.modelCode)} <span className="muted">{v.subjectCode}</span></th>
                    <td>{v.versionNumber}{v.statusCode === 'SUPERSEDED' ? ' (superseded)' : ''}</td>
                    <td className="num">{v.comparedPoints} of {v.totalPoints}</td>
                    <td className="num">{percent(v.accuracy.wape)}</td>
                    <td className="num">{v.accuracy.bias == null ? 'n/a' : `${v.accuracy.bias >= 0 ? '+' : ''}${(v.accuracy.bias * 100).toFixed(1)}%`}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
          <p className="muted">{d.notYetDue} forecast point{d.notYetDue === 1 ? '' : 's'} not yet due. Positive bias means the forecast was too high.</p>
        </Card>
      )}
    </section>
  )
}
