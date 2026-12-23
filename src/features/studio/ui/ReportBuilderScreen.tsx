import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { createReport } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { buildReport, downloadBuiltReport, getBuilderCatalogue } from '../../../shared/api/teamworkEndpoints'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FileDownload } from '../../../shared/ui/FileDownload'
import { CalendarClock, ChartColumn, Download, Save } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { builderCharts } from '../logic/builderCharts'
import { builderQuery, cellText as measureText, readBuilder } from '../logic/studioModel'
import { describeSaved, keepReport, readSaved } from './savedReports'

/** The table's column type for a measure's unit; the cell text itself still comes from the unit's own formatter. */
const unitType = (unit: string): 'CURRENCY' | 'PERCENT' | 'RATIO' | 'NUMBER' => (unit === 'CURRENCY' ? 'CURRENCY' : unit === 'PERCENT' ? 'PERCENT' : unit === 'RATIO' ? 'RATIO' : 'NUMBER')

const GROUPS: Record<string, string> = { PROPERTY: 'Property', REGION: 'Region', PORTFOLIO: 'All together' }
const COMPARES: Record<string, string> = { NONE: 'Nothing', PRIOR_YEAR: 'A year earlier' }

/** A table from an approved list of measures. The choices live in the address, so a saved report is a bookmark that is rebuilt under the reader's own access. */
export default function ReportBuilderScreen() {
  const { owner, user } = useWorkspace()
  const [params, setParams] = useSearchParams()
  const choice = readBuilder(params)
  const set = (patch: Partial<typeof choice>) => { const next = { ...choice, ...patch }; setParams(builderQuery(next.measures, next.groupBy, next.compare), { replace: true }) }
  const catalogue = useQuery({ queryKey: queryKeys.team(owner, 'builder-catalogue'), queryFn: ({ signal }) => getBuilderCatalogue(signal) })
  const query = builderQuery(choice.measures, choice.groupBy, choice.compare)
  const result = useQuery({ queryKey: queryKeys.team(owner, 'builder', query), queryFn: ({ signal }) => buildReport(query, signal), enabled: choice.measures.length > 0 })
  const [saved, setSaved] = useState<string | null>(null)
  const [name, setName] = useState('')
  const asReport = useMutation({
    mutationFn: () => createReport({
      reportName: name.trim(),
      moduleCode: 'PORTFOLIO',
      definition: { dashboard: 'builder', widget: 'table', filters: { measures: choice.measures.join(','), groupBy: choice.groupBy, compare: choice.compare } },
    }),
    onSuccess: () => setName(''),
  })
  const canExport = user?.permissions.includes('REPORTS.EXPORT') ?? false
  const data = result.data?.data
  return (
    <>
      <PageHeader title="Report builder" subtext="Choose measures, grouping and comparison" icon={ChartColumn} back />
      <div className="page">
        <Card>
          <fieldset className="check-list">
            <legend>Measures</legend>
            {(catalogue.data?.data.measures ?? []).map((m) => (
              <label key={m.code}>
                <input type="checkbox" checked={choice.measures.includes(m.code)} onChange={() => set({ measures: choice.measures.includes(m.code) ? choice.measures.filter((x) => x !== m.code) : [...choice.measures, m.code] })} /> {m.label}
              </label>
            ))}
          </fieldset>
          <SelectField label="Group by" value={choice.groupBy} options={(catalogue.data?.data.groupings ?? []).map((g) => ({ value: g, label: GROUPS[g] ?? g }))} onChange={(groupBy) => set({ groupBy })} />
          <SelectField label="Compare with" value={choice.compare} options={(catalogue.data?.data.comparisons ?? []).map((c) => ({ value: c, label: COMPARES[c] ?? c }))} onChange={(compare) => set({ compare })} />
        </Card>
        {choice.measures.length === 0 && <p>Choose at least one measure.</p>}
        {result.isError && <Banner kind="danger" title="The report could not be built"><p>{saveProblem(result.error)}</p></Banner>}
        {data && (
          <Card>
            {builderCharts(data).map((c) => <ChartWidget key={c.series[0]!.seriesId} chart={c} headingLevel={2} />)}
            <ManagedTable
              tableId="report-builder"
              title={`Built report as of ${data.asOfDate}`}
              columns={[{ key: 'name', label: 'Name', dataType: 'TEXT' }, ...data.columns.map((c) => ({ key: `m:${c.key}`, label: c.label, dataType: unitType(c.unit) }))]}
              rows={data.rows.map((r) => ({ name: r.name, ...Object.fromEntries(data.columns.map((c) => [`m:${c.key}`, r.values[c.key] ?? null])) }))}
              rowKey={(r) => String(r.name)}
              renderCell={(col, r) => { const c = data.columns.find((x) => `m:${x.key}` === col.key); return c ? measureText(r[col.key] as number | null, c.unit) : undefined }}
            />
            <p className="muted">{data.basis} As of {data.asOfDate}.</p>
            <div className="work-actions">
              {canExport && <FileDownload icon={Download} label="Download CSV" fileName="report.csv" fetchFile={() => downloadBuiltReport(query, 'CSV')} />}
              {canExport && <FileDownload icon={Download} label="Download Excel" fileName="report.xlsx" fetchFile={() => downloadBuiltReport(query, 'XLSX')} />}
              <Button icon={Save} variant="secondary" onClick={() => setSaved(keepReport(owner.userId, query))}>Keep this report</Button>
            </div>
            {saved && <p role="status">{saved}</p>}
            {canExport && (
              <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (name.trim()) asReport.mutate() }}>
                <Field label="Report name" maxLength={120} value={name} onChange={(e) => setName(e.target.value)} />
                <div className="work-actions"><Button icon={CalendarClock} variant="secondary" type="submit" disabled={!name.trim() || asReport.isPending}>Save as a report</Button></div>
                {asReport.isSuccess && <p role="status">Saved. <Link to="/me/reports">Schedule or share it under My reports.</Link></p>}
                {asReport.isError && <p role="alert" className="field__error">{saveProblem(asReport.error)}</p>}
              </form>
            )}
          </Card>
        )}
        <SavedReports />
      </div>
    </>
  )
}

function SavedReports() {
  const { owner } = useWorkspace()
  const [params] = useSearchParams()
  const kept = readSaved(owner.userId)
  if (kept.length === 0) return null
  return (
    <Card labelledBy="kept-h">
      <h2 id="kept-h">Kept on this device</h2>
      <ul className="plain">
        {kept.map((k) => <li key={k}><Link to={{ search: k }} aria-current={k === params.toString() ? 'page' : undefined}>{describeSaved(k)}</Link></li>)}
      </ul>
    </Card>
  )
}
