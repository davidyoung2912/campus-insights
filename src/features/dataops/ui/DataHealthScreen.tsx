import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { DataHealthData, DataOpsScenario, DatasetRefreshData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { CircleUser, TriangleAlert, RotateCcw, ClipboardCheck } from '../../../shared/ui/icons'
import { Mascot } from '../../../shared/ui/Mascot'
import { DemoDateCard } from '../../../shared/demo/DemoDateCard'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useCertification, useDataHealth, useDatasetChange, usePipelineRuns, useQualityResults } from '../hooks/useDataOps'
import { ExceptionRulesPanel } from './ExceptionRulesPanel'
import { ChartLoopPanel } from '../../../shared/winston/ChartLoopPanel'
import { WinstonUsePanel } from '../../../shared/winston/WinstonUsePanel'
import { SCENARIOS, actionErrorMessage, canRecover, canSimulate, certificationSummary, formatRows, isMetricCode, statusView } from '../logic/dataOpsModel'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { SectionedPage } from '../../../shared/sections/SectionedPage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { qualityPicture, runsPicture } from '../logic/pictures'

const Badge = ({ code }: { code: string | null | undefined }) => {
  const v = statusView(code)
  return <span className={`badge badge--${v.tone}`}>{v.label}</span>
}

/** Data operations: is the data fresh and complete, what loaded when, which quality rules failed, whether a metric's certification agrees with its code, and the SCN-010 stale or partial feed demonstration. */
export default function DataHealthScreen() {
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const health = useDataHealth()
  const runs = usePipelineRuns()
  const quality = useQualityResults()
  const onAskRuns = useAskAboutMark('Refresh history')
  if (!allowed) {
    return (
      <>
        <PageHeader title="Data health" subtext="Freshness, quality and certification" icon={CircleUser} back />
        <div className="page"><Card><Mascot pose="permissions" size={96} /><p>Data operations is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const runsNode = (
    <section aria-labelledby="runs-heading" className="page__section">
          <h3 id="runs-heading">Refresh history</h3>
          {runs.isError && <p role="alert">Run history could not be loaded.</p>}
          {runs.data && <Picture id="data-health-runs" data={runsPicture(runs.data.data.items)} onAsk={onAskRuns} />}
          {runs.data && (
            <ManagedTable
              tableId="data-health-runs"
              title="Most recent pipeline runs"
              guideOnly
              columns={[
                { key: 'run', label: 'Run', dataType: 'TEXT' },
                { key: 'started', label: 'Started', dataType: 'DATE' },
                { key: 'status', label: 'Status', dataType: 'TEXT' },
                { key: 'read', label: 'Read', dataType: 'NUMBER' },
                { key: 'written', label: 'Written', dataType: 'NUMBER' },
                { key: 'rejected', label: 'Rejected', dataType: 'NUMBER' },
                { key: 'note', label: 'Note', dataType: 'TEXT' },
              ]}
              rows={runs.data.data.items.map((r, i) => ({ id: `${r.pipelineCode}-${r.startedAtUtc}-${i}`, code: r.statusCode, run: r.pipelineCode, started: r.startedAtUtc, status: statusView(r.statusCode).label, read: r.rowsRead ?? null, written: r.rowsWritten ?? null, rejected: r.rowsRejected ?? null, note: r.errorSummary ?? 'None' }))}
              rowKey={(r) => String(r.id)}
              renderCell={(c, r) => (c.key === 'status' ? <Badge code={r.code as string} /> : c.key === 'read' || c.key === 'written' || c.key === 'rejected' ? formatRows(typeof r[c.key] === 'number' ? (r[c.key] as number) : null) : c.key === 'note' ? (r.note === 'None' ? '' : String(r.note)) : undefined)}
            />
          )}
        </section>
  )
  const qualityNode = (
    <section aria-labelledby="quality-heading" className="page__section">
          <h3 id="quality-heading">Data quality rules</h3>
          {quality.isError && <p role="alert">Quality results could not be loaded.</p>}
          {quality.data && (
            <ManagedTable
              tableId="data-health-quality"
              title="Latest result of each data quality rule"
              guideOnly
              columns={[
                { key: 'rule', label: 'Rule', dataType: 'TEXT' },
                { key: 'dataset', label: 'Dataset', dataType: 'TEXT' },
                { key: 'severity', label: 'Severity', dataType: 'TEXT' },
                { key: 'result', label: 'Latest result', dataType: 'TEXT' },
                { key: 'failed', label: 'Failed records', dataType: 'NUMBER' },
                { key: 'summary', label: 'Summary', dataType: 'TEXT' },
              ]}
              rows={quality.data.data.items.map((q) => ({ id: q.ruleCode, code: q.statusCode, rule: q.ruleName, ruleCode: q.ruleCode, dataset: q.datasetCode, severity: q.severityCode, result: statusView(q.statusCode).label, failed: q.failedRecordCount ?? null, summary: q.resultSummary ?? 'None' }))}
              rowKey={(r) => String(r.id)}
              renderCell={(c, r) => (c.key === 'rule' ? <>{String(r.rule)}<br /><span className="muted">{String(r.ruleCode)}</span></> : c.key === 'result' ? <Badge code={r.code as string} /> : c.key === 'failed' ? formatRows(typeof r.failed === 'number' ? r.failed : null) : c.key === 'summary' ? (r.summary === 'None' ? '' : String(r.summary)) : undefined)}
            />
          )}
        </section>
  )
  return (
    <>
      <PageHeader title="Data health" subtext="Freshness, quality and certification of the data behind every figure" icon={CircleUser} back />
      <div className="page">
        <SectionedPage page="data-health" items={[
          {
            id: 'datasets', title: 'Datasets and refreshes', icon: 'datasets',
            node: (
              <>
                {health.isPending && <p role="status">Loading data health&hellip;</p>}
                {health.isError && <Banner kind="danger" title="Data health could not be loaded">Try again shortly.</Banner>}
                {health.data && <Overview data={health.data.data} />}
                {runsNode}
              </>
            ),
          },
          { id: 'quality', title: 'Quality and certification', icon: 'quality', badge: health.data && health.data.data.qualityFailures > 0 ? { count: health.data.data.qualityFailures, noun: 'quality rules failing', attention: true } : undefined, node: <>{qualityNode}<Certification /></> },
          { id: 'rules', title: 'Exception rules', icon: 'rules', bare: true, node: <ExceptionRulesPanel /> },
          { id: 'demo', title: 'Demonstration and usage', icon: 'demo', node: <><DemoDateCard /><WinstonUsePanel /><ChartLoopPanel /></> },
        ]} />
      </div>
    </>
  )
}

function Overview({ data }: { data: DataHealthData }) {
  const change = useDatasetChange()
  const [choice, setChoice] = useState<Record<string, DataOpsScenario>>({})
  const [message, setMessage] = useState<{ kind: 'success' | 'danger'; text: string } | null>(null)
  const run = (datasetCode: string, scenario: DataOpsScenario | 'RECOVER') => {
    setMessage(null)
    change.mutate({ datasetCode, scenario }, {
      onSuccess: (r) => setMessage({ kind: 'success', text: `${r.data.datasetCode}: ${r.data.message}` }),
      onError: (e) => setMessage({ kind: 'danger', text: isApiError(e) ? actionErrorMessage(e.code, e.message) : actionErrorMessage(undefined) }),
    })
  }
  const overall = statusView(data.overallStatus)
  const onAsk = useAskAboutMark('Data quality')
  return (
    <>
      <Banner kind={data.needsAttention ? 'warning' : 'success'} title={data.needsAttention ? `Needs attention: the worst dataset is ${overall.label.toLowerCase()}` : 'All datasets are current and every quality rule passes'}>
        {data.datasetCounts.map((c) => `${c.count} ${statusView(c.statusCode).label.toLowerCase()}`).join(', ')}. {data.qualityFailures} of {data.qualityRules} quality rules failing.
      </Banner>
      <p className="muted">{data.notice}</p>
      <Picture id="data-health-quality" data={qualityPicture(data)} onAsk={onAsk} />
      {message && <Banner kind={message.kind} title={message.text} />}
      <section aria-labelledby="datasets-heading" className="page__section">
        <h3 id="datasets-heading">Datasets</h3>
        <ManagedTable
          tableId="data-health-datasets"
          title="Refresh state of each dataset"
          guideOnly
          columns={[
            { key: 'dataset', label: 'Dataset', dataType: 'TEXT' },
            { key: 'status', label: 'Status', dataType: 'TEXT' },
            { key: 'last', label: 'Last refresh', dataType: 'DATE' },
            { key: 'next', label: 'Next expected', dataType: 'DATE' },
            { key: 'rows', label: 'Rows', dataType: 'NUMBER' },
            { key: 'means', label: 'What it means', dataType: 'TEXT' },
          ]}
          rows={data.datasets.map((d) => ({ id: d.datasetCode, d, dataset: d.datasetCode, status: statusView(d.statusCode).label, last: d.lastRefreshAtUtc, next: d.nextExpectedAtUtc, rows: d.rowsLoaded ?? null, means: d.guidance }))}
          rowKey={(r) => String(r.id)}
          renderCell={(c, r) => {
            const d = r.d as DatasetRefreshData
            switch (c.key) {
              case 'dataset': return <>{d.datasetCode}<br /><span className="muted">{d.sourceName}</span></>
              case 'status': return <Badge code={d.statusCode} />
              case 'rows': return formatRows(d.rowsLoaded)
              case 'means': return <>{d.guidance}{d.lastRunError ? <><br /><span className="muted">{d.lastRunError}</span></> : null}</>
              default: return undefined
            }
          }}
          rowActions={{ label: 'Demonstration', render: (r) => {
            const d = r.d as DatasetRefreshData
            const scenario = choice[d.datasetCode] ?? 'STALE'
            return (
              <>
                {canSimulate(d.statusCode) && (
                  <>
                    <SelectField label={`Problem to start on ${d.datasetCode}`} value={scenario} options={SCENARIOS} onChange={(v) => setChoice({ ...choice, [d.datasetCode]: v as DataOpsScenario })} />
                    <Button icon={TriangleAlert} variant="secondary" disabled={change.isPending} onClick={() => run(d.datasetCode, scenario)}>Start problem</Button>
                  </>
                )}
                {canRecover(d.statusCode) && <Button icon={RotateCcw} disabled={change.isPending} onClick={() => run(d.datasetCode, 'RECOVER')}>Recover {d.datasetCode}</Button>}
              </>
            )
          } }}
        />
      </section>
    </>
  )
}

function Certification() {
  const [text, setText] = useState('')
  const [code, setCode] = useState<string | null>(null)
  const [problem, setProblem] = useState<string | null>(null)
  const result = useCertification(code)
  const c = result.data?.data
  return (
    <section aria-labelledby="cert-heading" className="page__section">
      <h3 id="cert-heading">Metric certification</h3>
      <Card>
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (!isMetricCode(text)) { setProblem('Enter a metric code such as OCC-004.'); return } setProblem(null); setCode(text.trim().toUpperCase()) }} noValidate>
          <Field label="Metric code" hint="For example OCC-004 (leased occupancy)." value={text} onChange={(e) => setText(e.target.value)} maxLength={8} {...(problem ? { error: problem } : {})} />
          <Button icon={ClipboardCheck} type="submit" disabled={result.isFetching}>Check</Button>
        </form>
        {result.isError && <p role="alert">{isApiError(result.error) && result.error.code === 'notFound' ? 'No metric has that code.' : 'The check could not run. Try again.'}</p>}
        {c && (
          <>
            <h3>{c.metricCode}: {c.metricName}</h3>
            <p>{certificationSummary(c)}</p>
            <p className="muted">Version {c.definitionVersion}. Recorded as {c.certificationStatusCode ?? 'not recorded'}{c.registryCertification ? `; the code says ${c.registryCertification}` : ''}. Owner {c.ownerRoleCode ?? 'not recorded'}.</p>
            {c.caveats.length > 0 && <ul>{c.caveats.map((x) => <li key={x}>{x}</li>)}</ul>}
          </>
        )}
      </Card>
    </section>
  )
}
