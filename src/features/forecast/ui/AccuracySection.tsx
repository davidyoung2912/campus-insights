import { Card } from '../../../shared/ui/Card'
import { useForecastAccuracy } from '../hooks/useForecast'
import { modelWord } from '../logic/forecastModel'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'

/** Published versions scored against what happened, once their target dates have passed. Beds and rates are never added together. */
export function AccuracySection() {
  const q = useForecastAccuracy()
  const d = q.data?.data
  return (
    <section aria-labelledby="accuracy-heading" className="page__section">
      <h3 id="accuracy-heading">Forecast accuracy</h3>
      {q.isPending && <p>Loading…</p>}
      {q.isError && <p role="alert">The accuracy report could not be loaded.</p>}
      {q.data && q.data.meta.warnings?.map((w) => <p key={w} className="muted">{w}</p>)}
      {d && d.versions.length > 0 && (
        <Card>
          <ManagedTable
            tableId="forecast-accuracy"
            exportSpec={{ page: 'forecast', widget: 'accuracy' }}
            title="Published versions against actuals"
            columns={[
              { key: 'forecast', label: 'Forecast', dataType: 'TEXT' },
              { key: 'version', label: 'Version', dataType: 'NUMBER' },
              { key: 'compared', label: 'Compared', dataType: 'NUMBER' },
              { key: 'total', label: 'Of', dataType: 'NUMBER' },
              { key: 'error', label: 'Error', dataType: 'PERCENT' },
              { key: 'bias', label: 'Bias', dataType: 'PERCENT' },
            ]}
            rows={d.versions.map((v) => ({ id: v.versionId, forecast: `${modelWord(v.modelCode)} ${v.subjectCode}`, model: modelWord(v.modelCode), subject: v.subjectCode, version: v.versionNumber, superseded: v.statusCode === 'SUPERSEDED', compared: v.comparedPoints, total: v.totalPoints, error: v.accuracy.wape ?? null, bias: v.accuracy.bias ?? null }))}
            rowKey={(r) => String(r.id)}
            renderCell={(c, r) => (c.key === 'forecast' ? <>{String(r.model)} <span className="muted">{String(r.subject)}</span></> : c.key === 'version' ? <>{String(r.version)}{r.superseded ? ' (superseded)' : ''}</> : c.key === 'bias' && typeof r.bias === 'number' ? `${r.bias >= 0 ? '+' : ''}${(r.bias * 100).toFixed(1)}%` : undefined)}
          />
          <p className="muted">{d.notYetDue} forecast point{d.notYetDue === 1 ? '' : 's'} not yet due. Positive bias means the forecast was too high.</p>
        </Card>
      )}
    </section>
  )
}
