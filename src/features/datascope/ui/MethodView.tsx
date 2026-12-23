import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { runDataScopeMethod } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeMethod } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDate, formatValue, formatVariance } from '../../../shared/widgets/logic/format'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Button } from '../../../shared/ui/Button'
import { Layers } from '../../../shared/ui/icons'
import { MIN_IN_SET } from '../logic/sets'
import { SaveSetDialog } from './SaveSetDialog'
import { fieldsFor, figuresFor, methodRequest, methodSettings, WHAT_IF_CHOICES, type MethodCode } from '../logic/method'
import { COMPARE_LABELS, type Analysis } from '../logic/spec'
import type { Dataset } from '../logic/types'

interface MethodProps { d: Dataset; a: Analysis; method: MethodCode; change: (next: Analysis) => void }

const written = (value: number | null | undefined, unit: string, signed: boolean) => (signed ? formatVariance(value, undefined, unit) : formatValue(value, unit))
const signedText = (v: number) => (v > 0 ? `+${v}` : String(v))
const WHAT_IF_FIELDS = [
  { key: 'paceShift', label: 'Leasing pace, points' },
  { key: 'rentChange', label: 'Rent, percent' },
  { key: 'offlineBeds', label: 'Beds out of use' },
] as const
const TYPES: Readonly<Record<string, 'CURRENCY' | 'PERCENT'>> = { CURRENCY: 'CURRENCY', PERCENT: 'PERCENT' }

/** One method's settings and its answer. The server sends the figures, the charts and the table; this only draws them. */
export default function MethodView({ d, a, method, change }: MethodProps) {
  const { owner } = useWorkspace()
  const settings = methodSettings(d, a, method)
  const request = methodRequest(d, a, method)
  const query = useQuery({
    queryKey: queryKeys.team(owner, 'datascope-method', JSON.stringify(request)),
    queryFn: ({ signal }) => runDataScopeMethod(request, signal),
    // The answer stays on screen while the next one is fetched, but not across methods.
    placeholderData: (previous, previousQuery) => (String(previousQuery?.queryKey.at(-1) ?? '').includes(`"method":"${method}"`) ? keepPreviousData(previous) : undefined),
  })
  const data = query.data?.data
  const figures = figuresFor(d, method)
  const fields = fieldsFor(d, method)
  const options = (list: readonly { code: string; label: string }[]) => list.map((x) => ({ value: x.code, label: x.label }))

  return (
    <div className="ds-result" aria-busy={query.isFetching}>
      <Card>
        <div className="form-flow">
          {method === 'WHATIF' && WHAT_IF_FIELDS.map(({ key, label }) => (
            <SelectField key={key} label={label} value={String(a[key] ?? 0)}
              options={WHAT_IF_CHOICES[key].map((v) => ({ value: String(v), label: key === 'offlineBeds' ? String(v) : signedText(v) }))}
              onChange={(value) => change({ ...a, [key]: Number(value) || undefined })} />
          ))}
          {figures.length > 0 && <SelectField label="Figure" value={settings.measure ?? ''} options={options(figures)} onChange={(of) => change({ ...a, of })} />}
          {method === 'RELATIONSHIP' && <SelectField label="Against" value={settings.against ?? ''} options={options(figures.filter((m) => m.code !== settings.measure))} onChange={(against) => change({ ...a, against })} />}
          {fields.length > 0 && <SelectField label={method === 'TREND' ? 'Period by' : method === 'COHORT' ? 'Inquiry' : 'By'} value={settings.field ?? ''} options={options(fields)} onChange={(field) => change({ ...a, field })} />}
          {method === 'BRIDGE' && <SelectField label="Starting from" value={settings.compare ?? ''} options={settings.compares.map((c) => ({ value: c, label: COMPARE_LABELS[c] ?? c }))} onChange={(compare) => change({ ...a, compare })} />}
          {method === 'CONTRIBUTION' && <SelectField label="Split by" value={settings.by ?? ''} emptyLabel="Nothing" options={options(fields.filter((x) => x.code !== settings.field))} onChange={(by) => change({ ...a, by: by || undefined })} />}
          {method === 'COMPARE' && settings.field === 'PROPERTY' && <SelectField label="Peers" value={settings.peers ?? ''} emptyLabel="All of them" options={[{ value: 'TYPE', label: 'Same property type' }]} onChange={(peers) => change({ ...a, peers: peers || undefined })} />}
        </div>
        <p className="muted" role="status">
          {query.isFetching ? 'Working it out.' : data ? `${formatDate(data.fromDate)} to ${formatDate(data.toDate)}, as of ${formatDate(data.asOfDate)}. Illustrative data.` : ''}
        </p>
        {data?.compareNote && <p className="muted">{data.compareNote}</p>}
      </Card>
      {query.isError && <Banner kind="danger" title="The method could not be run"><p>{saveProblem(query.error)}</p></Banner>}
      {query.isPending && <Skeleton height="16rem" />}
      {data && !query.isError && <Answer data={data} />}
    </div>
  )
}

function Answer({ data }: { data: DataScopeMethod }) {
  const [saving, setSaving] = useState(false)
  // Rows that name a property can go into a set.
  const properties = data.rows.flatMap((r) => (r.key ? [{ id: r.key, label: r.label }] : []))
  const columns = [{ key: 'label', label: data.rowHeading, dataType: 'TEXT' as const },
    ...data.columns.map((c, i) => ({ key: `v${i}`, label: c.label, dataType: TYPES[c.unit] ?? ('NUMBER' as const) })),
    ...(data.rows.some((r) => r.note) ? [{ key: 'note', label: 'Note', dataType: 'TEXT' as const }] : [])]
  const rows = data.rows.map((r) => ({ label: r.label, note: r.note ?? '', unit: r.unit ?? '', ...Object.fromEntries(r.values.map((v, i) => [`v${i}`, v])) }))
  return (
    <Card labelledBy="ds-method">
      <h2 id="ds-method">{data.title}</h2>
      {data.figures.length > 0 && (
        <dl className="ds-figures">
          {data.figures.map((f) => <div key={f.label}><dt>{f.label}</dt><dd>{written(f.value, f.unit, f.signed)}</dd></div>)}
        </dl>
      )}
      {data.charts.map((chart, i) => <ChartWidget key={`${data.method}-${chart.widgetType}`} chart={chart} chartId={`datascope-${data.method}-${i}`} headingLevel={3} />)}
      {data.rows.length > 0 && (
        <ManagedTable title="The figures" tableId={`datascope-${data.method}-${data.dataset}`} headingLevel={3} columns={columns} rows={rows}
          renderCell={(col, row) => {
            const column = col.key.startsWith('v') ? data.columns[Number(col.key.slice(1))] : undefined
            return column ? written(row[col.key] as number | null, String(row.unit || column.unit), column.signed) : undefined
          }} />
      )}
      {properties.length >= MIN_IN_SET && <div className="work-actions"><Button icon={Layers} variant="secondary" onClick={() => setSaving(true)}>Save a property set</Button></div>}
      {saving && <SaveSetDialog properties={properties} onClose={() => setSaving(false)} />}
      {data.notes.map((note) => <p key={note} className="muted">{note}</p>)}
    </Card>
  )
}
