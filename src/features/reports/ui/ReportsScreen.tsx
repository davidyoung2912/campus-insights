import { useState } from 'react'
import { useNavigate } from 'react-router'
import { approveReport, createReport, createReportExport, createSavedView, deleteSavedView, downloadJob, rejectReport, renameReport, saveSchedule, submitReport, type ExportFormat } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { ExportJob, ReportDefinition, SavedView } from '../../../shared/api/types'
import { filterFromSelection, MODULES, moduleLabel, moduleRoute, selectionFromFilter } from '../../../shared/context/savedViewModel'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { saveBlob } from '../../../shared/ui/download'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FilePlus, FileText, Check, Trash2, Save, X, Pencil, Play, Send, CalendarClock, CircleStop, Download } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { SeasonMark } from '../../../shared/demo/SeasonNote'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ReportSharing } from './ReportSharing'
import { useApprovals, useJobs, useReportMutation, useReports, useSavedViews, useSchedule } from '../hooks/useReports'
import { audienceWord, exportBlocker, failureWord, FORMATS, FREQUENCIES, jobFileName, canEdit, canSubmit, statusWord } from '../logic/reportsModel'
import { SectionedPage } from '../../../shared/sections/SectionedPage'
import { reportModule } from '../../../shared/widgets/logic/exportModel'
import { SCREEN_TABLES } from '../logic/screenTables'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { jobRail } from '../../../domain/pictures'

const problem = (e: unknown): string =>
  isApiError(e) ? (e.code === 'forbidden' ? 'Your role cannot do that.' : e.code === 'conflict' ? 'That is not possible in the report\'s current state.' : e.code === 'offline' ? 'You are offline.' : 'That did not work. Try again.') : 'That did not work. Try again.'

/** Saved views, reports (export, approval, schedule), recent exports and, for approvers, the approval queue. Every rule is the server's; this screen only asks and shows the answer. */
export default function ReportsScreen() {
  const { user } = useWorkspace()
  const canApprove = user?.permissions.includes('REPORTS.APPROVE') ?? false
  const canExport = user?.permissions.includes('REPORTS.EXPORT') ?? false
  return (
    <>
      <PageHeader title="Reports and views" subtext="Saved views, exports and approvals" icon={FileText} />
      <div className="page">
        <SectionedPage page="reports" items={[
          { id: 'views', title: 'Saved views', icon: 'views', bare: true, node: <SavedViews /> },
          ...(canExport ? [{ id: 'reports', title: 'My reports and exports', icon: 'reports' as const, node: <><MyReports /><RecentExports /></> }] : []),
          ...(canApprove ? [{ id: 'approvals', title: 'Waiting for your approval', icon: 'approvals' as const, bare: true, node: <Approvals /> }] : []),
        ]} />
      </div>
    </>
  )
}

function SavedViews() {
  const { selection, filters, setSelection } = useWorkspace()
  const navigate = useNavigate()
  const views = useSavedViews()
  const [name, setName] = useState('')
  const [moduleCode, setModuleCode] = useState('PORTFOLIO')
  const [shared, setShared] = useState(false)
  const create = useReportMutation(createSavedView)
  const remove = useReportMutation(deleteSavedView)
  const items = views.data?.data.items ?? []
  const apply = (v: SavedView) => {
    if (selection && filters) setSelection(selectionFromFilter(v.filter as Record<string, string>, selection, filters))
    void navigate(moduleRoute(v.moduleCode))
  }
  return (
    <Card labelledBy="views-h">
      <h3 id="views-h">Saved views</h3>
      <p className="muted">A view remembers the context bar's choices. It holds no data.</p>
      {views.isError && <Banner kind="danger" title="Saved views could not be loaded" />}
      {views.isSuccess && items.length === 0 && <p>No saved views yet.</p>}
      <ul className="plain-list">
        {items.map((v) => (
          <li key={v.savedViewId} className="item-row">
            <span>{v.viewName} <span className="muted">· {moduleLabel(v.moduleCode)}{v.isShared ? ' · Shared' : ''}{v.isOwner ? '' : ' · From a colleague'}</span></span>
            <span className="button-row">
              <Button icon={Check} variant="secondary" className="btn--small" onClick={() => apply(v)} aria-label={`Apply ${v.viewName}`}>Apply</Button>
              {v.isOwner && <Button icon={Trash2} variant="tertiary" className="btn--small" disabled={remove.isPending} onClick={() => remove.mutate(v.savedViewId)} aria-label={`Delete ${v.viewName}`}>Delete</Button>}
            </span>
          </li>
        ))}
      </ul>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (selection && name.trim()) create.mutate({ viewName: name.trim(), moduleCode, filter: filterFromSelection(selection), isShared: shared }, { onSuccess: () => setName('') }) }}>
        <Field label="Save the current context as" value={name} maxLength={120} onChange={(e) => setName(e.target.value)} />
        <SelectField label="For" value={moduleCode} options={MODULES} onChange={setModuleCode} />
        <label className="check"><input type="checkbox" checked={shared} onChange={(e) => setShared(e.target.checked)} /> Let colleagues use this view</label>
        <Button icon={Save} type="submit" disabled={!selection || !name.trim() || create.isPending}>Save view</Button>
      </form>
      {(create.isError || remove.isError) && <Banner kind="danger" title={problem(create.error ?? remove.error)} />}
    </Card>
  )
}

function MyReports() {
  const reports = useReports()
  const items = reports.data?.data.items ?? []
  return (
    <Card labelledBy="reports-h">
      <h3 id="reports-h">My reports</h3>
      <p className="muted">Save a report from the Download bar on Finance, Facilities or Marketing, or from a screen table below. A saved DataScope analysis is scheduled from where you open it.</p>
      <NewTableReport />
      {reports.isError && <Banner kind="danger" title="Reports could not be loaded" />}
      {reports.isSuccess && items.length === 0 && <p>No reports yet.</p>}
      <ul className="plain-list">{items.map((r) => <li key={r.reportId}><ReportRow report={r} /></li>)}</ul>
    </Card>
  )
}

/** A report over one of the screen tables that have a server export entry. The server builds it under the person's own scope each time; only the choice is saved. */
function NewTableReport() {
  const { user } = useWorkspace()
  const choices = SCREEN_TABLES.filter((t) => t.needs.every((p) => user?.permissions.includes(p)))
  const [pick, setPick] = useState('')
  const [name, setName] = useState('')
  const create = useReportMutation(createReport)
  if (choices.length === 0) return null
  const chosen = choices.find((t) => t.id === pick)
  return (
    <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (chosen && name.trim()) create.mutate({ reportName: name.trim(), moduleCode: reportModule(chosen.dashboard), definition: { dashboard: chosen.dashboard, widget: chosen.widget, filters: {} } }, { onSuccess: () => setName('') }) }}>
      <SelectField label="New report from a table" value={pick} options={[{ value: '', label: 'Choose a table' }, ...choices.map((t) => ({ value: t.id, label: t.label }))]} onChange={setPick} />
      <Field label="Report name" value={name} maxLength={120} onChange={(e) => setName(e.target.value)} />
      <Button icon={FilePlus} type="submit" disabled={!chosen || !name.trim() || create.isPending}>Save report</Button>
      {create.isError && <Banner kind="danger" title={problem(create.error)} />}
    </form>
  )
}

function ReportRow({ report }: { report: ReportDefinition }) {
  const [format, setFormat] = useState<ExportFormat>('CSV')
  const [frequency, setFrequency] = useState('WEEKLY')
  const run = useReportMutation((f: ExportFormat) => createReportExport(report.reportId, f))
  const submit = useReportMutation(() => submitReport(report.reportId))
  const [renaming, setRenaming] = useState(false)
  const [name, setName] = useState(report.reportName)
  const rename = useReportMutation((n: string) => renameReport(report.reportId, n))
  const schedule = useReportMutation((enabled: boolean) => saveSchedule(report.reportId, { frequencyCode: frequency, timeZoneCode: Intl.DateTimeFormat().resolvedOptions().timeZone, isEnabled: enabled, format }))
  const current = useSchedule(report.reportId)
  const blocker = exportBlocker(report)
  const sched = current.data?.data
  return (
    <div className="report-row">
      {renaming ? (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (name.trim()) rename.mutate(name.trim(), { onSuccess: () => setRenaming(false) }) }}>
          <Field label="Report name" value={name} maxLength={160} onChange={(e) => setName(e.target.value)} />
          <Button icon={Save} type="submit" disabled={rename.isPending || !name.trim()}>{rename.isPending ? 'Saving' : 'Save name'}</Button>
          <Button icon={X} variant="secondary" onClick={() => { setRenaming(false); setName(report.reportName) }}>Cancel</Button>
        </form>
      ) : (
        <div className="item-row">
          <p><strong>{report.reportName}</strong> <span className="muted">· {moduleLabel(report.moduleCode)} · {audienceWord(report.audienceCode ?? 'INTERNAL')} · {statusWord(report.approvalStatusCode ?? 'DRAFT')}</span></p>
          {canEdit(report) && <Button icon={Pencil} variant="tertiary" className="btn--small" onClick={() => setRenaming(true)} aria-label={`Rename ${report.reportName}`}>Rename</Button>}
        </div>
      )}
      <div className="button-row">
        <SelectField bare label="Format" value={format} options={FORMATS} onChange={(v) => setFormat(v as ExportFormat)} />
        <Button icon={Play} variant="secondary" disabled={blocker !== null || run.isPending} onClick={() => run.mutate(format)}>Run export</Button>
        {canSubmit(report) && <Button icon={Send} variant="secondary" disabled={submit.isPending} onClick={() => submit.mutate(undefined)}>Submit for approval</Button>}
        {!blocker && (
          <>
            <SelectField bare label="Repeat" value={frequency} options={FREQUENCIES} onChange={setFrequency} />
            <Button icon={CalendarClock} variant="secondary" disabled={schedule.isPending} onClick={() => schedule.mutate(true)}>{sched?.isEnabled ? 'Change schedule' : 'Schedule'}</Button>
            {sched?.isEnabled && <Button icon={CircleStop} variant="tertiary" disabled={schedule.isPending} onClick={() => schedule.mutate(false)}>Stop schedule</Button>}
          </>
        )}
      </div>
      {blocker && <p className="muted">{blocker}</p>}
      {sched?.isEnabled && sched.nextRunAtUtc && <p className="muted">Runs {FREQUENCIES.find((f) => f.value === sched.frequencyCode)?.label.toLowerCase()}; next {new Date(sched.nextRunAtUtc).toLocaleString()}, as {sched.format}. A notice appears when it is ready.</p>}
      {(run.isError || submit.isError || schedule.isError || rename.isError) && <Banner kind="danger" title={problem(run.error ?? submit.error ?? schedule.error ?? rename.error)} />}
      {run.isSuccess && <p role="status" className="muted">Export queued. It appears under Recent exports.</p>}
      <ReportSharing report={report} />
    </div>
  )
}

function RecentExports() {
  const jobs = useJobs()
  const [error, setError] = useState('')
  const items = jobs.data?.data.items ?? []
  const onAsk = useAskAboutMark('Recent exports')
  const download = async (job: ExportJob) => {
    setError('')
    try { saveBlob(await downloadJob(job.jobId), jobFileName(job)) } catch (e) { setError(problem(e)) }
  }
  return (
    <Card labelledBy="jobs-h">
      <h3 id="jobs-h">Recent exports</h3>
      <p className="muted">{jobs.isSuccess && items.length === 0 ? 'No exports yet. ' : ''}A finished export stays for 24 hours. Downloading checks your access again.</p>
      <Picture id="report-jobs" data={jobRail(items, statusWord)} onAsk={onAsk} />
      <ul className="plain-list">
        {items.map((j) => (
          <li key={j.jobId} className="item-row">
            <span>{j.exportType} · {new Date(j.createdAtUtc).toLocaleString()} · <strong>{statusWord(j.status)}</strong> <SeasonMark at={j.createdAtUtc} />{j.status === 'FAILED' && ` · ${failureWord(j.failureCode)}`}</span>
            {j.status === 'SUCCEEDED' && <Button icon={Download} variant="secondary" className="btn--small" onClick={() => void download(j)}>Download</Button>}
          </li>
        ))}
      </ul>
      {error && <Banner kind="danger" title={error} />}
    </Card>
  )
}

function Approvals() {
  const queue = useApprovals(true)
  const items = queue.data?.data.items ?? []
  return (
    <Card labelledBy="approvals-h">
      <h3 id="approvals-h">Waiting for your approval</h3>
      <p className="muted">Partner and investor reports cannot be sent until someone other than the author approves them.</p>
      {queue.isSuccess && items.length === 0 && <p>Nothing is waiting.</p>}
      <ul className="plain-list">{items.map((r) => <li key={r.reportId}><ApprovalRow report={r} /></li>)}</ul>
    </Card>
  )
}

function ApprovalRow({ report }: { report: ReportDefinition }) {
  const [reason, setReason] = useState('')
  const approve = useReportMutation(() => approveReport(report.reportId))
  const reject = useReportMutation(() => rejectReport(report.reportId, reason.trim()))
  return (
    <div className="report-row">
      <p><strong>{report.reportName}</strong> <span className="muted">· {moduleLabel(report.moduleCode)} · {audienceWord(report.audienceCode ?? 'INTERNAL')}</span></p>
      <Field label="Reason (needed to reject)" value={reason} maxLength={500} onChange={(e) => setReason(e.target.value)} />
      <div className="button-row">
        <Button icon={Check} disabled={approve.isPending} onClick={() => approve.mutate(undefined)}>Approve</Button>
        <Button icon={X} variant="danger" disabled={!reason.trim() || reject.isPending} onClick={() => reject.mutate(undefined)}>Reject</Button>
      </div>
      {(approve.isError || reject.isError) && <Banner kind="danger" title={isApiError(approve.error) && approve.error.code === 'forbidden' ? 'You cannot decide your own report.' : problem(approve.error ?? reject.error)} />}
    </div>
  )
}
