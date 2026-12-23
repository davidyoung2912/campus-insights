import { useState } from 'react'
import { useParams } from 'react-router'
import type { PropertyStructureData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Building2, Eye, Save, Check, X, Target } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatDate } from '../../../shared/widgets/logic/format'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { NotesPanel } from '../../../shared/notes/ui/NotesPanel'
import { useDecideTarget, useProposeTarget, useRecordLifecycle, useStructure } from '../hooks/useStructure'
import { LIFECYCLE_STATES, configurationText, contactRoleText, documentTypeText, isIsoDate, lifecycleProblems, partyRoleText, stateText, targetProblems, targetStatusView, targetValueText } from '../logic/structureModel'
import { changeProblem } from '../logic/problem'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { SectionedPage } from '../../../shared/sections/SectionedPage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { expiryPicture, lifecyclePicture, sharesPicture } from '../logic/pictures'

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
const Badge = ({ tone, label }: { tone: string; label: string }) => <span className={`badge badge--${tone}`}>{label}</span>
const METRICS = [{ value: 'OCC-005', label: 'Physical occupancy (%)' }, { value: 'OCC-006', label: 'Preleasing (%)' }, { value: 'FIN-003', label: 'Net operating income' }]

/** One property's structure: lifecycle history, who manages, owns and partners with it on a date, its sites, annual targets, contacts and document records. */
export default function PropertyStructureScreen() {
  const { propertyId } = useParams()
  if (!propertyId || !GUID.test(propertyId)) return <NotFound />
  return <Structure propertyId={propertyId} />
}

function Structure({ propertyId }: { propertyId: string }) {
  const { user } = useWorkspace()
  const permissions = user?.permissions ?? []
  const [asOfText, setAsOfText] = useState('')
  const [asOf, setAsOf] = useState('')
  const q = useStructure(propertyId, asOf)
  const d = q.data?.data
  const onAsk = useAskAboutMark('Property structure')
  return (
    <>
      <PageHeader title={d?.propertyName ?? 'Property structure'} subtext="Lifecycle, parties, sites, targets and records" back icon={Building2} />
      <div className="page">
        {q.isError && <p role="alert">The structure could not be loaded. It may be outside your access.</p>}
        {d && (
          <>
            <SectionedPage page="structure" scope={propertyId} items={[
              { id: 'overview', title: 'Overview and lifecycle', icon: 'lifecycle', node: <>
<section aria-labelledby="st-head" className="page__section">
              <h3 id="st-head">{configurationText(d.configurationCode)}, {d.bedCapacity} beds</h3>
              <p>Lifecycle state on {formatDate(d.asOfDate)}: <strong>{d.currentLifecycleState ? stateText(d.currentLifecycleState) : 'not recorded'}</strong>.</p>
              {!d.siteBedsReconcile && <Banner kind="warning" title="The beds across sites do not add up to the property's capacity." />}
              <form className="form-flow" role="search" onSubmit={(e) => { e.preventDefault(); if (asOfText === '' || isIsoDate(asOfText)) setAsOf(asOfText) }}>
                <Field label="Show as of" hint="Leave blank for today. YYYY-MM-DD." placeholder="YYYY-MM-DD" value={asOfText} onChange={(e) => setAsOfText(e.target.value)} {...(asOfText !== '' && !isIsoDate(asOfText) ? { error: 'Use a date as YYYY-MM-DD.' } : {})} />
                <Button icon={Eye} type="submit">Show</Button>
              </form>
            </section>
<section aria-labelledby="st-life" className="page__section">
              <h3 id="st-life">Lifecycle history</h3>
              <Picture id="structure-lifecycle" data={lifecyclePicture(d)} facts={[]} onAsk={onAsk} />
              <ManagedTable
                tableId="structure-lifecycle"
                title="Lifecycle history"
                guideOnly
                columns={[
                  { key: 'state', label: 'State', dataType: 'TEXT' },
                  { key: 'from', label: 'From', dataType: 'DATE' },
                  { key: 'until', label: 'Until', dataType: 'DATE' },
                  { key: 'note', label: 'Note', dataType: 'TEXT' },
                  { key: 'inEffect', label: 'In effect', dataType: 'TEXT' },
                ]}
                rows={d.lifecycle.map((l) => ({ id: `${l.stateCode}-${l.effectiveStartDate}`, state: stateText(l.stateCode), from: l.effectiveStartDate, until: l.effectiveEndDate ?? null, note: l.note ?? '', inEffect: l.inEffect ? 'Yes' : 'No' }))}
                rowKey={(r) => String(r.id)}
                renderCell={(c, r) => (c.key === 'until' && !r.until ? 'Open' : c.key === 'note' ? String(r.note) : undefined)}
              />
              {canAdministerData(permissions) && <LifecycleForm propertyId={propertyId} current={d.currentLifecycleState} />}
            </section>
</> },
              { id: 'parties', title: 'Parties and sites', icon: 'parties', node: <>
<section aria-labelledby="st-parties" className="page__section">
              <h3 id="st-parties">Managers, legal entities and universities</h3>
              <Picture id="structure-shares" data={sharesPicture(d)} onAsk={onAsk} />
              <ManagedTable
                tableId="structure-parties"
                title="Managers, legal entities and universities"
                guideOnly
                columns={[
                  { key: 'role', label: 'Role', dataType: 'TEXT' },
                  { key: 'name', label: 'Name', dataType: 'TEXT' },
                  { key: 'relationship', label: 'Relationship', dataType: 'TEXT' },
                  { key: 'share', label: 'Share', dataType: 'PERCENT' },
                  { key: 'from', label: 'From', dataType: 'DATE' },
                  { key: 'until', label: 'Until', dataType: 'DATE' },
                  { key: 'inEffect', label: 'In effect', dataType: 'TEXT' },
                ]}
                rows={d.parties.map((p) => ({ id: `${p.roleCode}-${p.name}-${p.effectiveStartDate}`, role: partyRoleText(p.roleCode), name: p.name, relationship: p.relationshipCode?.toLowerCase().replaceAll('_', ' ') ?? '', share: p.ownershipPercent ?? null, from: p.effectiveStartDate, until: p.effectiveEndDate ?? null, inEffect: p.inEffect ? 'Yes' : 'No' }))}
                rowKey={(r) => String(r.id)}
                renderCell={(c, r) => (c.key === 'until' && !r.until ? 'Open' : c.key === 'relationship' ? String(r.relationship) : c.key === 'share' && r.share === null ? '' : undefined)}
              />
            </section>
<section aria-labelledby="st-sites" className="page__section">
              <h3 id="st-sites">Sites</h3>
              <ManagedTable
                tableId="structure-sites"
                title="Sites"
                guideOnly
                columns={[
                  { key: 'site', label: 'Site', dataType: 'TEXT' },
                  { key: 'type', label: 'Type', dataType: 'TEXT' },
                  { key: 'beds', label: 'Beds', dataType: 'NUMBER' },
                  { key: 'distance', label: 'Distance to campus (km)', dataType: 'NUMBER' },
                ]}
                rows={d.sites.map((s) => ({ id: s.siteName, site: s.siteName, type: configurationText(s.siteTypeCode), beds: s.bedCount, distance: s.distanceToCampusKm ?? null }))}
                rowKey={(r) => String(r.id)}
              />
            </section>
</> },
              { id: 'targets', title: 'Annual targets', icon: 'targets', bare: true, node: <Targets propertyId={propertyId} targets={d.targets} canPropose={permissions.includes('FORECAST.MANAGE')} /> },
              { id: 'records', title: 'Contacts and document records', icon: 'records', bare: true, node: <section aria-labelledby="st-people" className="page__section">
              <h3 id="st-people">Contacts and document records</h3>
              <Picture id="structure-expiry" data={expiryPicture(d)} onAsk={onAsk} />
              <Card>
                <ul className="plain">{d.contacts.map((c) => <li key={c.roleCode}>{contactRoleText(c.roleCode)}: {c.name}, {c.emailAddress}</li>)}</ul>
              </Card>
              <ManagedTable
                tableId="structure-documents"
                title="Document records"
                guideOnly
                columns={[
                  { key: 'document', label: 'Document', dataType: 'TEXT' },
                  { key: 'type', label: 'Type', dataType: 'TEXT' },
                  { key: 'reference', label: 'Reference', dataType: 'TEXT' },
                  { key: 'dated', label: 'Dated', dataType: 'DATE' },
                  { key: 'validTo', label: 'Valid to', dataType: 'DATE' },
                ]}
                rows={d.documents.map((x) => ({ id: x.referenceCode, document: x.title, type: documentTypeText(x.documentTypeCode), reference: x.referenceCode, dated: x.documentDate, validTo: x.validToDate ?? null, expired: x.expired }))}
                rowKey={(r) => String(r.id)}
                renderCell={(c, r) => (c.key === 'validTo' ? <>{r.validTo ? formatDate(String(r.validTo)) : 'No end'}{r.expired ? <> <Badge tone="bad" label="Expired" /></> : null}</> : undefined)}
              />
              <p className="muted">These are records of documents (title and reference). The documents themselves are not held here.</p>
            </section> },
              { id: 'notes', title: 'Notes', icon: 'notes', bare: true, node: <NotesPanel anchor={{ propertyId }} heading="Notes on this property" /> },
            ]} />
          </>
        )}
      </div>
    </>
  )
}

function LifecycleForm({ propertyId, current }: { propertyId: string; current: string | null | undefined }) {
  const change = useRecordLifecycle(propertyId)
  const [f, setF] = useState({ state: '', date: '', note: '' })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found = lifecycleProblems(f, current)
    setErrors(found)
    if (Object.keys(found).length) return
    change.mutate({ stateCode: f.state, effectiveDate: f.date, note: f.note.trim() || undefined }, { onSuccess: () => setF({ state: '', date: '', note: '' }) })
  }
  return (
    <Card>
      <h3>Record a change of state</h3>
      <form className="form-flow" onSubmit={submit} noValidate>
        <SelectField label="New state" value={f.state} emptyLabel="Choose a state" options={LIFECYCLE_STATES.map((s) => ({ value: s, label: stateText(s) }))} onChange={(v) => setF({ ...f, state: v })} {...(errors.state ? { error: errors.state } : {})} />
        <Field label="Starts on" placeholder="YYYY-MM-DD" value={f.date} onChange={(e) => setF({ ...f, date: e.target.value })} {...(errors.date ? { error: errors.date } : {})} />
        <Field label="Note" value={f.note} maxLength={300} onChange={(e) => setF({ ...f, note: e.target.value })} {...(errors.note ? { error: errors.note } : {})} />
        <Button icon={Save} type="submit" disabled={change.isPending}>{change.isPending ? 'Saving' : 'Record change'}</Button>
      </form>
      {change.isError && <Banner kind="danger" title="The change was not recorded">{changeProblem(change.error)}</Banner>}
    </Card>
  )
}

function Targets({ propertyId, targets, canPropose }: { propertyId: string; targets: PropertyStructureData['targets']; canPropose: boolean }) {
  const propose = useProposeTarget(propertyId)
  const decide = useDecideTarget(propertyId)
  const [f, setF] = useState({ year: '2026-27', metric: '', value: '' })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found = targetProblems(f)
    setErrors(found)
    if (Object.keys(found).length) return
    propose.mutate({ academicYearCode: f.year.trim(), metricCode: f.metric, targetValue: Number(f.value) }, { onSuccess: () => setF({ ...f, value: '' }) })
  }
  return (
    <section aria-labelledby="st-targets" className="page__section">
      <h3 id="st-targets">Annual targets</h3>
      <p className="muted">A target is proposed by one person and approved by another. An approved target stays in force until a new one is approved.</p>
      {targets.length === 0 ? <p>No targets yet.</p> : (
        <ManagedTable
          tableId="structure-targets"
          title="Annual targets"
          guideOnly
          columns={[
            { key: 'year', label: 'Year', dataType: 'TEXT' },
            { key: 'measure', label: 'Measure', dataType: 'TEXT' },
            { key: 'target', label: 'Target', dataType: 'NUMBER' },
            { key: 'state', label: 'State', dataType: 'TEXT' },
            { key: 'proposedBy', label: 'Proposed by', dataType: 'TEXT' },
          ]}
          rows={targets.map((t) => ({ id: t.targetId, t, year: t.academicYearCode, measure: t.metricName, target: t.targetValue, state: targetStatusView(t.statusCode).label, proposedBy: t.proposedByName }))}
          rowKey={(r) => String(r.id)}
          renderCell={(c, r) => {
            const t = r.t as PropertyStructureData['targets'][number]
            if (c.key === 'target') return targetValueText(t.targetValue, t.unit)
            if (c.key === 'state') return <><Badge tone={targetStatusView(t.statusCode).tone} label={targetStatusView(t.statusCode).label} />{t.decidedByName && <><br /><span className="muted">by {t.decidedByName}</span></>}</>
            return undefined
          }}
          rowActions={{ label: 'Action', render: (r) => {
            const t = r.t as PropertyStructureData['targets'][number]
            return t.canDecide ? (
              <div className="row">
                <Button icon={Check} disabled={decide.isPending} onClick={() => decide.mutate({ targetId: t.targetId, approve: true })}>Approve {t.metricCode} {t.academicYearCode}</Button>
                <Button icon={X} variant="secondary" disabled={decide.isPending} onClick={() => decide.mutate({ targetId: t.targetId, approve: false })}>Reject {t.metricCode} {t.academicYearCode}</Button>
              </div>
            ) : null
          } }}
        />
      )}
      {decide.isError && <Banner kind="danger" title="The decision was not recorded">{changeProblem(decide.error)}</Banner>}
      {canPropose && (
        <Card>
          <h3>Propose a target</h3>
          <form className="form-flow" onSubmit={submit} noValidate>
            <Field label="Academic year" value={f.year} onChange={(e) => setF({ ...f, year: e.target.value })} {...(errors.year ? { error: errors.year } : {})} />
            <SelectField label="Measure" value={f.metric} emptyLabel="Choose a measure" options={METRICS} onChange={(v) => setF({ ...f, metric: v })} {...(errors.metric ? { error: errors.metric } : {})} />
            <Field label="Target" inputMode="decimal" value={f.value} onChange={(e) => setF({ ...f, value: e.target.value })} {...(errors.value ? { error: errors.value } : {})} />
            <Button icon={Target} type="submit" disabled={propose.isPending}>{propose.isPending ? 'Sending' : 'Propose target'}</Button>
          </form>
          {propose.isError && <Banner kind="danger" title="The target was not proposed">{changeProblem(propose.error)}</Banner>}
        </Card>
      )}
    </section>
  )
}
