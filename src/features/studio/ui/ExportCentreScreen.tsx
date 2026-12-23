import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createReportExport, downloadJob, listJobs, type ExportFormat } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { downloadActionRegister, downloadDatesCalendar } from '../../../shared/api/teamworkEndpoints'
import type { ExportJob } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { LinkList } from '../../../shared/ui/LinkList'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FileDownload } from '../../../shared/ui/FileDownload'
import { CalendarDays, ChartColumn, Download, FileText, Printer, RefreshCw } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { jobRail } from '../../../domain/pictures'

/** One place for files: your report jobs (history, expiry, run again), the action register, your dates calendar, the builder and the printable packs. */
export default function ExportCentreScreen() {
  const { owner, user, filters } = useWorkspace()
  const can = (p: string) => user?.permissions.includes(p) ?? false
  const [propertyId, setPropertyId] = useState('')
  const [initiative, setInitiative] = useState('')
  const register = { propertyId: propertyId || undefined, initiativeCode: initiative.trim() || undefined }
  return (
    <>
      <PageHeader title="Export centre" subtext="Files, packs and calendars" icon={Download} back />
      <div className="page">
        <LinkList listKey="export-centre" label="Where to build and find files" items={[
          can('PORTFOLIO.READ') && { code: 'builder', to: '/me/report-builder', label: 'Report builder', icon: ChartColumn, text: 'Put together a report from the figures you choose.' },
          { code: 'packs', to: '/me/packs', label: 'Printable packs', icon: Printer, text: 'Pages laid out to print or save as a pack.' },
          { code: 'reports', to: '/me/reports', label: 'Reports and schedules', icon: FileText, text: 'Saved views, exports, schedules and report approvals.' },
        ]} />
        <div className="work-actions">
          <FileDownload icon={CalendarDays} label="Calendar of dates" fileName="campus-insights-dates.ics" fetchFile={downloadDatesCalendar} />
        </div>
        {can('REPORTS.EXPORT') && can('PORTFOLIO.READ') && (
          <Card labelledBy="register-h">
            <h2 id="register-h">Action register</h2>
            <SelectField label="Property" value={propertyId} emptyLabel="All your properties" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
            <Field label="Initiative code (optional)" maxLength={60} value={initiative} onChange={(e) => setInitiative(e.target.value)} />
            <div className="work-actions">
              <FileDownload icon={Download} label="Register as CSV" fileName="action-register.csv" fetchFile={() => downloadActionRegister({ ...register, format: 'CSV' })} />
              <FileDownload icon={Download} label="Register as Excel" fileName="action-register.xlsx" fetchFile={() => downloadActionRegister({ ...register, format: 'XLSX' })} />
              <FileDownload icon={Download} label="My actions as Excel" fileName="my-action-plan.xlsx" fetchFile={() => downloadActionRegister({ ...register, assignedToMe: true, format: 'XLSX' })} />
            </div>
          </Card>
        )}
        {can('REPORTS.EXPORT') && <Jobs key={owner.userId} />}
      </div>
    </>
  )
}

function Jobs() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const jobs = useQuery({ queryKey: queryKeys.reports(owner, 'jobs'), queryFn: ({ signal }) => listJobs(signal) })
  const rerun = useMutation({ mutationFn: (job: ExportJob) => createReportExport(job.reportId!, job.exportType as ExportFormat), onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.reports(owner) }) })
  const items = jobs.data?.data.items ?? []
  const onAsk = useAskAboutMark('Report files')
  return (
    <Card labelledBy="jobs-h">
      <h2 id="jobs-h">Report files</h2>
      {(jobs.isError || rerun.isError) && <Banner kind="danger" title="Something went wrong"><p>{saveProblem(jobs.error ?? rerun.error)}</p></Banner>}
      {jobs.isSuccess && items.length === 0 && <p>No report files yet. Create a report from a dashboard table, then run it.</p>}
      <Picture id="export-jobs" data={jobRail(items, (s) => s.toLowerCase())} onAsk={onAsk} />
      <ul className="plain">
        {items.map((j) => (
          <li key={j.jobId} className="work-actions">
            <span>{j.exportType} file <span className="muted">{j.status?.toLowerCase()} · {j.createdAtUtc ? formatDate(j.createdAtUtc) : ''}{j.expiresAtUtc ? ` · expires ${formatDate(j.expiresAtUtc)}` : ''}</span></span>
            {j.status === 'SUCCEEDED' && <FileDownload icon={Download} label={`Download the ${j.exportType} file`} fileName={`report.${j.exportType?.toLowerCase()}`} fetchFile={() => downloadJob(j.jobId!)} />}
            {j.reportId && <Button icon={RefreshCw} variant="tertiary" disabled={rerun.isPending} onClick={() => rerun.mutate(j)}>Run again</Button>}
          </li>
        ))}
      </ul>
    </Card>
  )
}
