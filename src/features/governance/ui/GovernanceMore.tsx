import { useState } from 'react'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { useAssumptions, useContracts, useCreateMapping, useEndMapping, useLineage, useMappings, useScorecard, useSetAssumption } from '../hooks/useGovernance'
import { ASSUMPTION_STATUSES, MAPPING_TYPES, coverageView, isIsoDate, rateText } from '../logic/governanceModel'
import { changeProblem } from '../logic/problem'
import { CircleStop, Plus } from '../../../shared/ui/icons'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'

export function AssumptionsAdmin() {
  const q = useAssumptions()
  const set = useSetAssumption()
  const data = q.data?.data
  return (
    <section aria-labelledby="asm-heading" className="page__section">
      <h3 id="asm-heading">Assumption register</h3>
      <p className="muted">Business rules and synthetic defaults that are assumed, not verified. Mark one verified or retired when someone has checked it.</p>
      {q.isError && <p role="alert">The register could not be loaded.</p>}
      {data && (
        <>
          <p>{data.assumed} assumed, {data.verified} verified, {data.retired} retired.</p>
          <ManagedTable
            tableId="governance-assumptions"
            title="Assumptions"
            guideOnly
            columns={[
              { key: 'assumption', label: 'Assumption', dataType: 'TEXT' },
              { key: 'area', label: 'Area', dataType: 'TEXT' },
              { key: 'source', label: 'Source', dataType: 'TEXT' },
              { key: 'reviewed', label: 'Reviewed', dataType: 'TEXT' },
              { key: 'status', label: 'Status', dataType: 'TEXT' },
            ]}
            rows={data.items.map((a) => ({ id: a.assumptionCode, statement: a.statement, assumption: a.assumptionCode, area: a.areaCode, source: a.sourceDocument, reviewed: a.reviewedOn ?? 'Not reviewed', status: a.statusCode.charAt(0) + a.statusCode.slice(1).toLowerCase(), statusCode: a.statusCode }))}
            rowKey={(r) => String(r.id)}
            renderCell={(c, r) => (c.key === 'assumption' ? <>{String(r.assumption)}<br /><span className="muted">{String(r.statement)}</span></> : c.key === 'status' ? (
              <SelectField label={`Status of ${String(r.id)}`} value={String(r.statusCode)} disabled={set.isPending} options={ASSUMPTION_STATUSES.map((s) => ({ value: s, label: s.charAt(0) + s.slice(1).toLowerCase() }))}
                onChange={(v) => set.mutate({ code: String(r.id), status: v })} />
            ) : undefined)}
          />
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
      <h3 id="lin-heading">Metric lineage</h3>
      <p className="muted">Where each metric comes from: the dataset and source system, the warehouse tables and the semantic functions that read them.</p>
      {q.isError && <p role="alert">Lineage could not be loaded.</p>}
      {data && (
        <>
          {data.undocumented > 0 && <Banner kind="warning" title={`${data.undocumented} metrics have no lineage entry`} />}
          <ManagedTable
            tableId="governance-lineage"
            title="Lineage of each metric"
            guideOnly
            columns={[
              { key: 'metric', label: 'Metric', dataType: 'TEXT' },
              { key: 'datasets', label: 'Datasets', dataType: 'TEXT' },
              { key: 'sources', label: 'Sources', dataType: 'TEXT' },
              { key: 'warehouse', label: 'Warehouse', dataType: 'TEXT' },
              { key: 'semantic', label: 'Semantic layer', dataType: 'TEXT' },
            ]}
            rows={data.items.map((m) => ({ id: m.metricCode, name: m.metricName, metric: m.metricCode, datasets: m.datasets.join(', ') || 'None', sources: m.sourceSystems.join(', ') || 'None', warehouse: m.warehouseObjects.join(', ') || 'Not documented', semantic: m.semanticObjects.join(', ') || 'Not documented' }))}
            rowKey={(r) => String(r.id)}
            renderCell={(c, r) => (c.key === 'metric' ? <>{String(r.metric)}<br /><span className="muted">{String(r.name)}</span></> : undefined)}
          />
        </>
      )}
    </section>
  )
}

export function ContractsSection() {
  const q = useContracts()
  return (
    <section aria-labelledby="con-heading" className="page__section">
      <h3 id="con-heading">Source contracts</h3>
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
      <h3 id="map-heading">Effective-dated mappings</h3>
      <p className="muted">How a source value maps to ours, and when. A new mapping for a value that is still mapped is refused: end the old one first.</p>
      <SelectField label="Show" value={type} emptyLabel="All types" options={MAPPING_TYPES.map((t) => ({ value: t, label: t.charAt(0) + t.slice(1).toLowerCase() }))} onChange={setType} />
      {q.isError && <p role="alert">Mappings could not be loaded.</p>}
      {data && (
        <ManagedTable
          tableId="governance-mappings"
          title="Mappings"
          guideOnly
          columns={[
            { key: 'type', label: 'Type', dataType: 'TEXT' },
            { key: 'source', label: 'Source', dataType: 'TEXT' },
            { key: 'target', label: 'Maps to', dataType: 'TEXT' },
            { key: 'from', label: 'From', dataType: 'TEXT' },
            { key: 'until', label: 'Until', dataType: 'TEXT' },
            { key: 'today', label: 'Today', dataType: 'TEXT' },
          ]}
          rows={data.items.map((m) => ({ id: m.mappingId, value: m.sourceValue, open: !m.effectiveEndDate, type: m.mappingTypeCode, source: `${m.sourceCode}: ${m.sourceValue}`, target: m.targetCode, from: m.effectiveStartDate, until: m.effectiveEndDate ?? 'Open', today: m.inEffect ? 'In effect' : 'Not in effect' }))}
          rowKey={(r) => String(r.id)}
          rowActions={{ label: 'End it', render: (r) => (r.open ? (
            <>
              <Field label={`End date for ${String(r.value)}`} placeholder="YYYY-MM-DD" value={endDates[String(r.id)] ?? ''} onChange={(e) => setEndDates({ ...endDates, [String(r.id)]: e.target.value })} />
              <Button icon={CircleStop} variant="secondary" disabled={end.isPending || !isIsoDate(endDates[String(r.id)] ?? '')} onClick={() => end.mutate({ id: String(r.id), end: endDates[String(r.id)] ?? '' })}>End {String(r.value)}</Button>
            </>
          ) : null) }}
        />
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
      <h3 id="sc-heading">Data quality scorecard</h3>
      <p className="muted">Pass rates are passed results over all results. A property is covered in a domain when its latest data is within {d?.coverageWindowDays ?? 45} days of the as-of date.</p>
      {q.isError && <p role="alert">The scorecard could not be loaded.</p>}
      {d && (
        <>
          {[{ title: 'By domain', rows: d.byDomain }, { title: 'By source', rows: d.bySource }, { title: 'By month', rows: d.byPeriod }].map((t) => (
            <ManagedTable
              key={t.title}
              tableId={`governance-scorecard-${t.title.replace('By ', '').toLowerCase()}`}
              title={`Quality results ${t.title.toLowerCase()}`}
              guideOnly
              columns={[
                { key: 'label', label: t.title.replace('By ', ''), dataType: 'TEXT' },
                { key: 'results', label: 'Results', dataType: 'NUMBER' },
                { key: 'passed', label: 'Passed', dataType: 'NUMBER' },
                { key: 'warned', label: 'Warned', dataType: 'NUMBER' },
                { key: 'failed', label: 'Failed', dataType: 'NUMBER' },
                { key: 'rate', label: 'Pass rate', dataType: 'NUMBER' },
              ]}
              rows={t.rows.map((r) => ({ id: r.key, label: r.label, results: r.results, passed: r.passed, warned: r.warned, failed: r.failed, rate: r.passRatePct ?? null }))}
              rowKey={(r) => String(r.id)}
              renderCell={(c, r) => (c.key === 'rate' ? rateText(typeof r.rate === 'number' ? r.rate : null) : undefined)}
            />
          ))}
          <ManagedTable
            tableId="governance-coverage"
            title={`Coverage by property as of ${d.asOfDate}`}
            guideOnly
            columns={[
              { key: 'property', label: 'Property', dataType: 'TEXT' },
              { key: 'occupancy', label: 'Occupancy', dataType: 'TEXT' },
              { key: 'pace', label: 'Pace', dataType: 'TEXT' },
              { key: 'finance', label: 'Finance', dataType: 'TEXT' },
              { key: 'receivables', label: 'Receivables', dataType: 'TEXT' },
              { key: 'coverage', label: 'Coverage', dataType: 'TEXT' },
            ]}
            rows={d.properties.map((p) => ({ id: p.propertyId, property: p.propertyName, occupancy: p.latestOccupancy ?? 'None', pace: p.latestPace ?? 'None', finance: p.latestFinance ?? 'None', receivables: p.latestReceivable ?? 'None', coverage: `${coverageView(p.statusCode).label} (${p.domainsCovered} of ${p.domainsExpected})`, tone: coverageView(p.statusCode).tone }))}
            rowKey={(r) => String(r.id)}
            renderCell={(c, r) => (c.key === 'coverage' ? <span className={`badge badge--${String(r.tone)}`}>{String(r.coverage)}</span> : undefined)}
          />
        </>
      )}
    </section>
  )
}
