import { useState } from 'react'
import type { CertificationCalendarItem, DatasetGovernanceData, ServiceNoticeData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { CircleUser, Megaphone, CircleCheck, Save, ClipboardCheck } from '../../../shared/ui/icons'
import { Mascot } from '../../../shared/ui/Mascot'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatDate } from '../../../shared/widgets/logic/format'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useCalendar, useCreateNotice, useDataGovernance, useNotices, useResolveNotice, useReview, useUpdateClass, useUpdateDataset } from '../hooks/useGovernance'
import { NOTICE_SEVERITIES, hoursText, isRunbookCode, parseHours, reviewView } from '../logic/governanceModel'
import { changeProblem } from '../logic/problem'
import { AssumptionsAdmin, ContractsSection, LineageSection, MappingsSection, ScorecardSection } from './GovernanceMore'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { SectionedPage } from '../../../shared/sections/SectionedPage'

const Badge = ({ tone, label }: { tone: string; label: string }) => <span className={`badge badge--${tone}`}>{label}</span>

/** Governance for data administrators: service notices, who owns each dataset and how fresh it must be, the metric review calendar, assumptions, lineage, source contracts, mappings and the quality scorecard. */
export default function GovernanceScreen() {
  const { user } = useWorkspace()
  if (!canAdministerData(user?.permissions ?? [])) {
    return (
      <>
        <PageHeader title="Governance" subtext="Ownership, review and lineage" icon={CircleUser} back />
        <div className="page"><Card><Mascot pose="permissions" size={96} /><p>Governance is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  return (
    <>
      <PageHeader title="Governance" subtext="Who owns, reviews and defines the data" icon={CircleUser} back />
      <div className="page">
        <SectionedPage page="governance" items={[
          { id: 'notices', title: 'Service notices', icon: 'notices', bare: true, node: <NoticesSection /> },
          { id: 'ownership', title: 'Ownership, freshness and review', icon: 'ownership', node: <><FreshnessSection /><CalendarSection /></> },
          { id: 'definitions', title: 'Assumptions and lineage', icon: 'definitions', node: <><AssumptionsAdmin /><LineageSection /></> },
          { id: 'integrations', title: 'Integrations and mappings', icon: 'integrations', node: <><ContractsSection /><MappingsSection /></> },
          { id: 'scorecard', title: 'Quality scorecard', icon: 'scorecard', bare: true, node: <ScorecardSection /> },
        ]} />
      </div>
    </>
  )
}

function NoticesSection() {
  const notices = useNotices()
  const create = useCreateNotice()
  const resolve = useResolveNotice()
  const [severity, setSeverity] = useState<string>('INFO')
  const [title, setTitle] = useState('')
  const [body, setBody] = useState('')
  const [runbook, setRunbook] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found: Record<string, string> = {}
    if (!title.trim()) found.title = 'Enter a title.'
    if (!body.trim()) found.body = 'Enter the message people will read.'
    if (!isRunbookCode(runbook)) found.runbook = 'Use the runbook file name in lower case, with hyphens.'
    setErrors(found)
    if (Object.keys(found).length) return
    create.mutate({ severityCode: severity, title: title.trim(), body: body.trim(), runbookCode: runbook.trim() || undefined }, { onSuccess: () => { setTitle(''); setBody(''); setRunbook('') } })
  }
  const items: ServiceNoticeData[] = notices.data?.data.items ?? []
  return (
    <section aria-labelledby="notices-heading" className="page__section">
      <h3 id="notices-heading">Service notices</h3>
      <p className="muted">A notice appears as a banner for everyone signed in until it ends or you resolve it.</p>
      <Card>
        <form className="form-flow" onSubmit={submit} noValidate>
          <SelectField label="Kind" value={severity} options={NOTICE_SEVERITIES.map((s) => ({ value: s, label: s.charAt(0) + s.slice(1).toLowerCase() }))} onChange={setSeverity} />
          <Field label="Title" value={title} maxLength={160} onChange={(e) => setTitle(e.target.value)} {...(errors.title ? { error: errors.title } : {})} />
          <Field label="Message" value={body} maxLength={1000} onChange={(e) => setBody(e.target.value)} {...(errors.body ? { error: errors.body } : {})} />
          <Field label="Runbook" hint="Optional, for example data-feed-failure." value={runbook} onChange={(e) => setRunbook(e.target.value)} {...(errors.runbook ? { error: errors.runbook } : {})} />
          <Button icon={Megaphone} type="submit" disabled={create.isPending}>{create.isPending ? 'Raising' : 'Raise notice'}</Button>
        </form>
        {create.isError && <Banner kind="danger" title="The notice was not raised">{changeProblem(create.error)}</Banner>}
      </Card>
      {notices.isError && <p role="alert">Notices could not be loaded.</p>}
      {items.length > 0 && (
        <TableWrap>
          <table className="table">
            <caption className="visually-hidden">Service notices</caption>
            <thead><tr><th scope="col">Notice</th><th scope="col">Kind</th><th scope="col">Started</th><th scope="col">State</th><th scope="col">Action</th></tr></thead>
            <tbody>
              {items.map((n) => (
                <tr key={n.noticeId}>
                  <th scope="row">{n.title}<br /><span className="muted">{n.body}</span></th>
                  <td>{n.severityCode}</td>
                  <td>{formatDate(n.startsAtUtc)}</td>
                  <td>{n.resolvedAtUtc ? 'Resolved' : n.isActive ? 'Showing' : 'Not showing'}</td>
                  <td>{!n.resolvedAtUtc && <Button icon={CircleCheck} variant="secondary" disabled={resolve.isPending} onClick={() => resolve.mutate(n.noticeId)}>Resolve “{n.title}”</Button>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </TableWrap>
      )}
      {resolve.isError && <Banner kind="danger" title="The notice was not resolved">{changeProblem(resolve.error)}</Banner>}
    </section>
  )
}

function FreshnessSection() {
  const q = useDataGovernance()
  const updateClass = useUpdateClass()
  const updateDataset = useUpdateDataset()
  const [hours, setHours] = useState<Record<string, string>>({})
  const [problem, setProblem] = useState<string | null>(null)
  const data = q.data?.data
  const saveClass = (code: string) => {
    const n = parseHours(hours[code] ?? '')
    if (n === null) { setProblem('Enter whole hours from 1 to 87600.'); return }
    setProblem(null)
    updateClass.mutate({ classCode: code, maxAgeHours: n }, { onSuccess: () => setHours({ ...hours, [code]: '' }) })
  }
  return (
    <section aria-labelledby="fresh-heading" className="page__section">
      <h3 id="fresh-heading">Ownership and freshness</h3>
      <p className="muted">Each dataset has an owner, a steward and a custodian, and a freshness class: the longest it may go without a refresh before it is overdue. A dataset can carry its own limit for critical metrics.</p>
      {q.isError && <p role="alert">Dataset governance could not be loaded.</p>}
      {data && (
        <>
          <Banner kind={data.overdueCount > 0 ? 'warning' : 'success'} title={data.overdueCount > 0 ? `${data.overdueCount} dataset${data.overdueCount === 1 ? ' is' : 's are'} past the freshness limit` : 'Every dataset is within its freshness limit'} />
          <TableWrap>
            <table className="table">
              <caption className="visually-hidden">Freshness classes</caption>
              <thead><tr><th scope="col">Class</th><th scope="col">Longest age</th><th scope="col">Change to (hours)</th></tr></thead>
              <tbody>
                {data.classes.map((c) => (
                  <tr key={c.classCode}>
                    <th scope="row">{c.className}<br /><span className="muted">{c.classCode}</span></th>
                    <td>{hoursText(c.maxAgeHours)}</td>
                    <td>
                      <Field label={`Hours for ${c.classCode}`} inputMode="numeric" value={hours[c.classCode] ?? ''} onChange={(e) => setHours({ ...hours, [c.classCode]: e.target.value })} />
                      <Button icon={Save} variant="secondary" disabled={updateClass.isPending} onClick={() => saveClass(c.classCode)}>Save {c.classCode}</Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
          {problem && <p role="alert">{problem}</p>}
          {updateClass.isError && <Banner kind="danger" title="The class was not changed">{changeProblem(updateClass.error)}</Banner>}
          <TableWrap>
            <table className="table">
              <caption className="visually-hidden">Dataset ownership and freshness</caption>
              <thead><tr><th scope="col">Dataset</th><th scope="col">Owner</th><th scope="col">Steward</th><th scope="col">Custodian</th><th scope="col">Class</th><th scope="col">Age</th><th scope="col">Limit</th><th scope="col">State</th></tr></thead>
              <tbody>
                {data.datasets.map((d: DatasetGovernanceData) => (
                  <tr key={d.datasetCode}>
                    <th scope="row">{d.datasetCode}<br /><span className="muted">{d.sourceCode}</span></th>
                    <td>{d.businessOwnerRoleCode}</td><td>{d.dataStewardRoleCode}</td><td>{d.technicalCustodianRoleCode}</td>
                    <td>
                      <SelectField label={`Class for ${d.datasetCode}`} value={d.freshnessClassCode} options={data.classes.map((c) => ({ value: c.classCode, label: c.className }))}
                        onChange={(v) => updateDataset.mutate({ datasetCode: d.datasetCode, body: { freshnessClassCode: v } })} disabled={updateDataset.isPending} />
                    </td>
                    <td>{hoursText(d.ageHours)}</td>
                    <td>{hoursText(d.limitHours)}<br /><span className="muted">{d.limitSource === 'DATASET' ? 'its own limit' : 'class limit'}</span></td>
                    <td>{d.isOverdue ? <Badge tone="bad" label="Overdue" /> : <Badge tone="good" label="Within limit" />}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
          {updateDataset.isError && <Banner kind="danger" title="The dataset was not changed">{changeProblem(updateDataset.error)}</Banner>}
        </>
      )}
    </section>
  )
}

function CalendarSection() {
  const q = useCalendar()
  const review = useReview()
  const data = q.data?.data
  return (
    <section aria-labelledby="cal-heading" className="page__section">
      <h3 id="cal-heading">Certification review calendar</h3>
      <p className="muted">Each metric definition is reviewed on a cycle (180 days to start). Recording a review sets its next date. Certified here means certified for the synthetic demonstration.</p>
      {q.isError && <p role="alert">The calendar could not be loaded.</p>}
      {data && (
        <>
          <Banner kind={data.overdue + data.neverReviewed > 0 ? 'warning' : 'success'} title={`${data.overdue} overdue, ${data.neverReviewed} never reviewed, ${data.dueSoon} due within 30 days`} />
          <TableWrap>
            <table className="table">
              <caption className="visually-hidden">Metric review calendar</caption>
              <thead><tr><th scope="col">Metric</th><th scope="col">Owner</th><th scope="col">Steward</th><th scope="col">Custodian</th><th scope="col">Last review</th><th scope="col">Next review</th><th scope="col">State</th><th scope="col">Action</th></tr></thead>
              <tbody>
                {data.items.map((m: CertificationCalendarItem) => {
                  const v = reviewView(m.reviewStatusCode)
                  return (
                    <tr key={m.metricCode}>
                      <th scope="row">{m.metricCode}<br /><span className="muted">{m.metricName}</span></th>
                      <td>{m.ownerRoleCode}</td><td>{m.stewardRoleCode}</td><td>{m.custodianRoleCode}</td>
                      <td>{m.lastReviewedOn ?? 'Never'}</td><td>{m.nextReviewOn ?? 'Not set'}</td>
                      <td><Badge tone={v.tone} label={v.label} /></td>
                      <td><Button icon={ClipboardCheck} variant="secondary" disabled={review.isPending} onClick={() => review.mutate(m.metricCode)}>Record review of {m.metricCode}</Button></td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </TableWrap>
          {review.isError && <Banner kind="danger" title="The review was not recorded">{changeProblem(review.error)}</Banner>}
        </>
      )}
    </section>
  )
}

