import { useState } from 'react'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { useAssumptions, useContracts, useCreateMapping, useEndMapping, useLineage, useMappings, useScorecard, useSetAssumption } from '../hooks/useGovernance'
import { ASSUMPTION_STATUSES, MAPPING_TYPES, coverageView, isIsoDate, rateText } from '../logic/governanceModel'
import { changeProblem } from '../logic/problem'
import { CircleStop, Plus } from '../../../shared/ui/icons'
import { TableWrap } from '../../../shared/ui/TableWrap'

export function AssumptionsAdmin() {
  const q = useAssumptions()
  const set = useSetAssumption()
  const data = q.data?.data
  return (
    <section aria-labelledby="asm-heading" className="page__section">
      <h2 id="asm-heading">Assumption register</h2>
      <p className="muted">Business rules and synthetic defaults that are assumed, not verified. Mark one verified or retired when someone has checked it.</p>
      {q.isError && <p role="alert">The register could not be loaded.</p>}
      {data && (
        <>
          <p>{data.assumed} assumed, {data.verified} verified, {data.retired} retired.</p>
          <TableWrap>
            <table className="table">
              <caption className="visually-hidden">Assumptions</caption>
              <thead><tr><th scope="col">Assumption</th><th scope="col">Area</th><th scope="col">Source</th><th scope="col">Reviewed</th><th scope="col">Status</th></tr></thead>
              <tbody>
                {data.items.map((a) => (
                  <tr key={a.assumptionCode}>
                    <th scope="row">{a.assumptionCode}<br /><span className="muted">{a.statement}</span></th>
                    <td>{a.areaCode}</td><td>{a.sourceDocument}</td><td>{a.reviewedOn ?? 'Not reviewed'}</td>
                    <td><SelectField label={`Status of ${a.assumptionCode}`} value={a.statusCode} disabled={set.isPending} options={ASSUMPTION_STATUSES.map((s) => ({ value: s, label: s.charAt(0) + s.slice(1).toLowerCase() }))}
                      onChange={(v) => set.mutate({ code: a.assumptionCode, status: v })} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
          {set.isError && <Banner kind="danger" title="The status was not changed">{changeProblem(set.error)}</Banner>}
        </>
      )}
    </section>
  )
}

export function LineageSection() {
  const q = useLineage()
  const data = q.data?.data
  return (
    <section aria-labelledby="lin-heading" className="page__section">
      <h2 id="lin-heading">Metric lineage</h2>
      <p className="muted">Where each metric comes from: the dataset and source system, the warehouse tables and the semantic functions that read them.</p>
      {q.isError && <p role="alert">Lineage could not be loaded.</p>}
      {data && (
        <>
          {data.undocumented > 0 && <Banner kind="warning" title={`${data.undocumented} metrics have no lineage entry`} />}
          <TableWrap>
            <table className="table">
              <caption className="visually-hidden">Lineage of each metric</caption>
              <thead><tr><th scope="col">Metric</th><th scope="col">Datasets</th><th scope="col">Sources</th><th scope="col">Warehouse</th><th scope="col">Semantic layer</th></tr></thead>
              <tbody>
                {data.items.map((m) => (
                  <tr key={m.metricCode}>
                    <th scope="row">{m.metricCode}<br /><span className="muted">{m.metricName}</span></th>
                    <td>{m.datasets.join(', ') || 'None'}</td><td>{m.sourceSystems.join(', ') || 'None'}</td>
                    <td>{m.warehouseObjects.join(', ') || 'Not documented'}</td><td>{m.semanticObjects.join(', ') || 'Not documented'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
        </>
      )}
    </section>
  )
}

export function ContractsSection() {
  const q = useContracts()
  return (
    <section aria-labelledby="con-heading" className="page__section">
      <h2 id="con-heading">Source contracts</h2>
      <p className="muted">The agreed shape of each feed. These are specifications: the demonstration is loaded by script, so nothing enforces them at run time.</p>
      {q.isError && <p role="alert">Contracts could not be loaded.</p>}
      {q.data?.data.items.map((c) => (
        <Card key={c.sourceCode}>
          <h3>{c.sourceCode}</h3>
          <p>{c.purpose}</p>
          <dl className="facts">
            <dt>Datasets</dt><dd>{c.datasets.join(', ') || 'None'}</dd>
            <dt>Delivery</dt><dd>{c.deliveryFrequency.toLowerCase()}</dd>
            <dt>Key fields</dt><dd>{c.keyFields.join(', ')}</dd>
            <dt>Required fields</dt><dd>{c.requiredFields.join(', ')}</dd>
            <dt>Rejection</dt><dd>{c.rejectionRule}</dd>
            <dt>Version</dt><dd>{c.contractVersion}</dd>
          </dl>
        </Card>
      ))}
    </section>
  )
}

export function MappingsSection() {
  const [type, setType] = useState('')
  const q = useMappings(type)
  const create = useCreateMapping()
  const end = useEndMapping()
  const [form, setForm] = useState({ type: 'STATUS', source: '', value: '', target: '', start: '' })
  const [endDates, setEndDates] = useState<Record<string, string>>({})
  const [errors, setErrors] = useState<Record<string, string>>({})
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found: Record<string, string> = {}
    if (!form.source.trim()) found.source = 'Enter the source system code.'
    if (!form.value.trim()) found.value = 'Enter the source value.'
    if (!form.target.trim()) found.target = 'Enter the target.'
    if (!isIsoDate(form.start)) found.start = 'Use a date as YYYY-MM-DD.'
    setErrors(found)
    if (Object.keys(found).length) return
    create.mutate({ mappingTypeCode: form.type, sourceCode: form.source.trim(), sourceValue: form.value.trim(), targetCode: form.target.trim(), effectiveStartDate: form.start }, { onSuccess: () => setForm({ ...form, value: '', target: '' }) })
  }
  const data = q.data?.data
  return (
    <section aria-labelledby="map-heading" className="page__section">
      <h2 id="map-heading">Effective-dated mappings</h2>
      <p className="muted">How a source value maps to ours, and when. A new mapping for a value that is still mapped is refused: end the old one first.</p>
      <SelectField label="Show" value={type} emptyLabel="All types" options={MAPPING_TYPES.map((t) => ({ value: t, label: t.charAt(0) + t.slice(1).toLowerCase() }))} onChange={setType} />
      {q.isError && <p role="alert">Mappings could not be loaded.</p>}
      {data && (
        <TableWrap>
          <table className="table">
            <caption className="visually-hidden">Mappings</caption>
            <thead><tr><th scope="col">Type</th><th scope="col">Source</th><th scope="col">Maps to</th><th scope="col">From</th><th scope="col">Until</th><th scope="col">Today</th><th scope="col">End it</th></tr></thead>
            <tbody>
              {data.items.map((m) => (
                <tr key={m.mappingId}>
                  <th scope="row">{m.mappingTypeCode}</th>
                  <td>{m.sourceCode}: {m.sourceValue}</td><td>{m.targetCode}</td><td>{m.effectiveStartDate}</td><td>{m.effectiveEndDate ?? 'Open'}</td>
                  <td>{m.inEffect ? 'In effect' : 'Not in effect'}</td>
                  <td>{!m.effectiveEndDate && (
                    <>
                      <Field label={`End date for ${m.sourceValue}`} placeholder="YYYY-MM-DD" value={endDates[m.mappingId] ?? ''} onChange={(e) => setEndDates({ ...endDates, [m.mappingId]: e.target.value })} />
                      <Button icon={CircleStop} variant="secondary" disabled={end.isPending || !isIsoDate(endDates[m.mappingId] ?? '')} onClick={() => end.mutate({ id: m.mappingId, end: endDates[m.mappingId] ?? '' })}>End {m.sourceValue}</Button>
                    </>
                  )}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </TableWrap>
      )}
      {end.isError && <Banner kind="danger" title="The mapping was not ended">{changeProblem(end.error)}</Banner>}
      <Card>
        <h3>New mapping</h3>
        <form className="form-flow" onSubmit={submit} noValidate>
          <SelectField label="Type" value={form.type} options={MAPPING_TYPES.map((t) => ({ value: t, label: t.charAt(0) + t.slice(1).toLowerCase() }))} onChange={(v) => setForm({ ...form, type: v })} />
          <Field label="Source system" hint="For example SYN-LEASE." value={form.source} onChange={(e) => setForm({ ...form, source: e.target.value })} {...(errors.source ? { error: errors.source } : {})} />
          <Field label="Source value" value={form.value} maxLength={120} onChange={(e) => setForm({ ...form, value: e.target.value })} {...(errors.value ? { error: errors.value } : {})} />
          <Field label="Maps to" value={form.target} maxLength={120} onChange={(e) => setForm({ ...form, target: e.target.value })} {...(errors.target ? { error: errors.target } : {})} />
          <Field label="Effective from" placeholder="YYYY-MM-DD" value={form.start} onChange={(e) => setForm({ ...form, start: e.target.value })} {...(errors.start ? { error: errors.start } : {})} />
          <Button icon={Plus} type="submit" disabled={create.isPending}>{create.isPending ? 'Saving' : 'Add mapping'}</Button>
        </form>
        {create.isError && <Banner kind="danger" title="The mapping was not added">{changeProblem(create.error)}</Banner>}
      </Card>
    </section>
  )
}

export function ScorecardSection() {
  const q = useScorecard()
  const d = q.data?.data
  return (
    <section aria-labelledby="sc-heading" className="page__section">
      <h2 id="sc-heading">Data quality scorecard</h2>
      <p className="muted">Pass rates are passed results over all results. A property is covered in a domain when its latest data is within {d?.coverageWindowDays ?? 45} days of the as-of date.</p>
      {q.isError && <p role="alert">The scorecard could not be loaded.</p>}
      {d && (
        <>
          {[{ title: 'By domain', rows: d.byDomain }, { title: 'By source', rows: d.bySource }, { title: 'By month', rows: d.byPeriod }].map((t) => (
            <TableWrap key={t.title}>
              <table className="table">
                <caption>{t.title}</caption>
                <thead><tr><th scope="col">{t.title.replace('By ', '')}</th><th scope="col" className="num">Results</th><th scope="col" className="num">Passed</th><th scope="col" className="num">Warned</th><th scope="col" className="num">Failed</th><th scope="col" className="num">Pass rate</th></tr></thead>
                <tbody>
                  {t.rows.map((r) => <tr key={r.key}><th scope="row">{r.label}</th><td className="num">{r.results}</td><td className="num">{r.passed}</td><td className="num">{r.warned}</td><td className="num">{r.failed}</td><td className="num">{rateText(r.passRatePct)}</td></tr>)}
                </tbody>
              </table>
            </TableWrap>
          ))}
          <TableWrap>
            <table className="table">
              <caption>Coverage by property as of {d.asOfDate}</caption>
              <thead><tr><th scope="col">Property</th><th scope="col">Occupancy</th><th scope="col">Pace</th><th scope="col">Finance</th><th scope="col">Receivables</th><th scope="col">Coverage</th></tr></thead>
              <tbody>
                {d.properties.map((p) => {
                  const v = coverageView(p.statusCode)
                  return <tr key={p.propertyId}><th scope="row">{p.propertyName}</th><td>{p.latestOccupancy ?? 'None'}</td><td>{p.latestPace ?? 'None'}</td><td>{p.latestFinance ?? 'None'}</td><td>{p.latestReceivable ?? 'None'}</td><td><span className={`badge badge--${v.tone}`}>{v.label} ({p.domainsCovered} of {p.domainsExpected})</span></td></tr>
                })}
              </tbody>
            </table>
          </TableWrap>
        </>
      )}
    </section>
  )
}
