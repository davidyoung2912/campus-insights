import { useState } from 'react'
import { Link } from 'react-router'
import { createReport, downloadJob, saveSchedule, updateReportDefinition, type ExportFormat } from '../../../shared/api/endpoints'
import type { DataScopeSaved, ReportDefinition } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { saveBlob } from '../../../shared/ui/download'
import { SelectField } from '../../../shared/ui/Field'
import { CalendarClock, CircleStop, Download } from '../../../shared/ui/icons'
import { useJobs, useReportMutation, useReports, useSchedule } from '../hooks/useReports'
import { failureWord, FORMATS, FREQUENCIES, jobFileName, statusWord } from '../logic/reportsModel'
import { definitionFor, hasFixedPeriod, isConfirmed, reportFor } from '../logic/analysisSchedule'
import { ReportSharing } from './ReportSharing'

/** Runs a saved analysis on a schedule, delivered in the app. It is an ordinary report over the analysis, so it is also listed under Reports. */
export default function ScheduleDialog({ saved, onClose }: { saved: DataScopeSaved; onClose: () => void }) {
  const reports = useReports()
  const report = reportFor(reports.data?.data.items ?? [], saved.analysisId)
  return (
    <Dialog title="Schedule" subtext="A file in the app on a timetable, read with your own access. Nothing is sent outside." icon={CalendarClock} onClose={onClose}>
      {reports.isError && <Banner kind="danger" title="Your reports could not be loaded" />}
      {reports.isSuccess && <ScheduleForm saved={saved} report={report} />}
      {report && (
        <>
          <Runs reportId={report.reportId} />
          {saved.visibility === 'PERSONAL' && <p className="muted">Only you can open this analysis, so a recipient's run would make no file. Change who can open it first.</p>}
          <ReportSharing report={report} />
        </>
      )}
    </Dialog>
  )
}

function ScheduleForm({ saved, report }: { saved: DataScopeSaved; report: ReportDefinition | undefined }) {
  const fixed = hasFixedPeriod(saved.address)
  const [agreed, setAgreed] = useState(false)
  const [frequency, setFrequency] = useState<string>()
  const [format, setFormat] = useState<ExportFormat>()
  const current = useSchedule(report?.reportId ?? '', report !== undefined)
  const schedule = current.data?.data
  const chosenFrequency = frequency ?? schedule?.frequencyCode ?? 'WEEKLY'
  const chosenFormat = format ?? (schedule?.format as ExportFormat | undefined) ?? 'CSV'
  const confirmed = !fixed || agreed || (report !== undefined && isConfirmed(report))

  const save = useReportMutation(async (enabled: boolean) => {
    let id = report?.reportId
    if (id === undefined) id = (await createReport({ reportName: saved.name, moduleCode: 'PORTFOLIO', definition: definitionFor(saved.analysisId, fixed) })).data.reportId
    // Stopping changes nothing but the timetable, so it works even when the analysis can no longer run.
    else if (enabled && fixed && !isConfirmed(report!)) await updateReportDefinition(id, definitionFor(saved.analysisId, true))
    return saveSchedule(id, { frequencyCode: chosenFrequency, timeZoneCode: Intl.DateTimeFormat().resolvedOptions().timeZone, isEnabled: enabled, format: chosenFormat })
  })

  return (
    <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (confirmed) save.mutate(true) }}>
      <SelectField label="Repeat" value={chosenFrequency} options={FREQUENCIES} onChange={setFrequency} />
      <SelectField label="Format" value={chosenFormat} options={FORMATS} onChange={(v) => setFormat(v as ExportFormat)} />
      {fixed
        ? <label className="check"><input type="checkbox" checked={confirmed} disabled={report !== undefined && isConfirmed(report)} onChange={(e) => setAgreed(e.target.checked)} /> This analysis has chosen dates. Repeat the same period each time.</label>
        : <p className="muted">It has no chosen end date, so each run reads up to the current date.</p>}
      <p className="muted">Each run reads the analysis as it is then, including changes made since.</p>
      {save.isError && <Banner kind="danger" title="It was not scheduled"><p>{saveProblem(save.error)}</p></Banner>}
      {schedule?.isEnabled && schedule.nextRunAtUtc && <p role="status">Scheduled. Next run {new Date(schedule.nextRunAtUtc).toLocaleString()}.</p>}
      {schedule && !schedule.isEnabled && <p role="status">Stopped. Nothing runs until you schedule it again.</p>}
      <div className="work-actions">
        <Button icon={CalendarClock} type="submit" disabled={!confirmed || save.isPending}>{schedule?.isEnabled ? 'Change schedule' : 'Schedule'}</Button>
        {schedule?.isEnabled && <Button icon={CircleStop} variant="secondary" disabled={save.isPending} onClick={() => save.mutate(false)}>Stop schedule</Button>}
      </div>
    </form>
  )
}

/** The last run and its file. Run by hand from Reports, these are listed here too. */
function Runs({ reportId }: { reportId: string }) {
  const jobs = useJobs()
  const [failed, setFailed] = useState(false)
  const last = jobs.data?.data.items.find((j) => j.reportId === reportId)
  return (
    <section aria-label="Last run">
      <h3>Last run</h3>
      {jobs.isSuccess && !last && <p>No recent run. <Link to="/me/reports">Reports and views</Link></p>}
      {last && <p>{new Date(last.createdAtUtc).toLocaleString()}: <strong>{statusWord(last.status)}</strong>{last.status === 'FAILED' && `. ${failureWord(last.failureCode)}`}</p>}
      {last?.status === 'SUCCEEDED' && (
        <div className="work-actions">
          <Button icon={Download} variant="secondary" onClick={() => { setFailed(false); downloadJob(last.jobId).then((b) => saveBlob(b, jobFileName(last)), () => setFailed(true)) }}>Download</Button>
        </div>
      )}
      {failed && <Banner kind="danger" title="It could not be downloaded" />}
    </section>
  )
}
