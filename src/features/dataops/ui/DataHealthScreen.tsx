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
import { formatDate } from '../../../shared/widgets/logic/format'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useCertification, useDataHealth, useDatasetChange, usePipelineRuns, useQualityResults } from '../hooks/useDataOps'
import { ExceptionRulesPanel } from './ExceptionRulesPanel'
import { WinstonUsePanel } from './WinstonUsePanel'
import { SCENARIOS, actionErrorMessage, canRecover, canSimulate, certificationSummary, formatRows, isMetricCode, statusView } from '../logic/dataOpsModel'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { SectionedPage } from '../../../shared/sections/SectionedPage'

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
          {runs.data && (
            <TableWrap>
              <table className="table">
                <caption className="visually-hidden">Most recent pipeline runs</caption>
                <thead><tr><th scope="col">Run</th><th scope="col">Started</th><th scope="col">Status</th><th scope="col" className="num">Read</th><th scope="col" className="num">Written</th><th scope="col" className="num">Rejected</th><th scope="col">Note</th></tr></thead>
                <tbody>
                  {runs.data.data.items.map((r, i) => (
                    <tr key={`${r.pipelineCode}-${r.startedAtUtc}-${i}`}>
                      <th scope="row">{r.pipelineCode}</th>
                      <td>{formatDate(r.startedAtUtc)}</td>
                      <td><Badge code={r.statusCode} /></td>
                      <td className="num">{formatRows(r.rowsRead)}</td>
                      <td className="num">{formatRows(r.rowsWritten)}</td>
                      <td className="num">{formatRows(r.rowsRejected)}</td>
                      <td>{r.errorSummary ?? ''}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </TableWrap>
          )}
        </section>
  )
  const qualityNode = (
    <section aria-labelledby="quality-heading" className="page__section">
          <h3 id="quality-heading">Data quality rules</h3>
          {quality.isError && <p role="alert">Quality results could not be loaded.</p>}
          {quality.data && (
            <TableWrap>
              <table className="table">
                <caption className="visually-hidden">Latest result of each data quality rule</caption>
                <thead><tr><th scope="col">Rule</th><th scope="col">Dataset</th><th scope="col">Severity</th><th scope="col">Latest result</th><th scope="col" className="num">Failed records</th><th scope="col">Summary</th></tr></thead>
                <tbody>
                  {quality.data.data.items.map((q) => (
                    <tr key={q.ruleCode}>
                      <th scope="row">{q.ruleName}<br /><span className="muted">{q.ruleCode}</span></th>
                      <td>{q.datasetCode}</td>
                      <td>{q.severityCode}</td>
                      <td><Badge code={q.statusCode} /></td>
                      <td className="num">{formatRows(q.failedRecordCount)}</td>
                      <td>{q.resultSummary ?? ''}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </TableWrap>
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
          { id: 'demo', title: 'Demonstration and usage', icon: 'demo', node: <><DemoDateCard /><WinstonUsePanel /></> },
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
  return (
    <>
      <Banner kind={data.needsAttention ? 'warning' : 'success'} title={data.needsAttention ? `Needs attention: the worst dataset is ${overall.label.toLowerCase()}` : 'All datasets are current and every quality rule passes'}>
        {data.datasetCounts.map((c) => `${c.count} ${statusView(c.statusCode).label.toLowerCase()}`).join(', ')}. {data.qualityFailures} of {data.qualityRules} quality rules failing.
      </Banner>
      <p className="muted">{data.notice}</p>
      {message && <Banner kind={message.kind} title={message.text} />}
      <section aria-labelledby="datasets-heading" className="page__section">
        <h3 id="datasets-heading">Datasets</h3>
        <TableWrap>
          <table className="table">
            <caption className="visually-hidden">Refresh state of each dataset, with the demonstration controls</caption>
            <thead><tr><th scope="col">Dataset</th><th scope="col">Status</th><th scope="col">Last refresh</th><th scope="col">Next expected</th><th scope="col" className="num">Rows</th><th scope="col">What it means</th><th scope="col">Demonstration</th></tr></thead>
            <tbody>
              {data.datasets.map((d) => (
                <DatasetRow key={d.datasetCode} d={d} busy={change.isPending} scenario={choice[d.datasetCode] ?? 'STALE'}
                  onScenario={(s) => setChoice({ ...choice, [d.datasetCode]: s })} onRun={run} />
              ))}
            </tbody>
          </table>
        </TableWrap>
      </section>
    </>
  )
}

function DatasetRow({ d, busy, scenario, onScenario, onRun }: { d: DatasetRefreshData; busy: boolean; scenario: DataOpsScenario; onScenario: (s: DataOpsScenario) => void; onRun: (code: string, s: DataOpsScenario | 'RECOVER') => void }) {
  return (
    <tr>
      <th scope="row">{d.datasetCode}<br /><span className="muted">{d.sourceName}</span></th>
      <td><Badge code={d.statusCode} /></td>
      <td>{formatDate(d.lastRefreshAtUtc)}</td>
      <td>{formatDate(d.nextExpectedAtUtc)}</td>
      <td className="num">{formatRows(d.rowsLoaded)}</td>
      <td>{d.guidance}{d.lastRunError ? <><br /><span className="muted">{d.lastRunError}</span></> : null}</td>
      <td>
        {canSimulate(d.statusCode) && (
          <>
            <SelectField label={`Problem to start on ${d.datasetCode}`} value={scenario} options={SCENARIOS} onChange={(v) => onScenario(v as DataOpsScenario)} />
            <Button icon={TriangleAlert} variant="secondary" disabled={busy} onClick={() => onRun(d.datasetCode, scenario)}>Start problem</Button>
          </>
        )}
        {canRecover(d.statusCode) && <Button icon={RotateCcw} disabled={busy} onClick={() => onRun(d.datasetCode, 'RECOVER')}>Recover {d.datasetCode}</Button>}
      </td>
    </tr>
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
