import { useId, useState } from 'react'
import { createReport, downloadTable, type DashboardPage } from '../../api/endpoints'
import { isApiError } from '../../api/errors'
import type { Widget } from '../../api/types'
import { Button } from '../../ui/Button'
import { Download, Printer } from '../../ui/icons'
import { csvFileName, exportFilters, exportableTables, reportModule } from '../logic/exportModel'

/** Print the page, or download one of its tables as a CSV the server builds for this user (permissions and scope are checked there, so a refusal is shown, not hidden). */
export function ExportBar({ page, widgets, filters, asOf }: { page: DashboardPage; widgets: readonly Widget[]; filters: Record<string, string>; asOf: string }) {
  const tables = exportableTables(widgets)
  const id = useId()
  const [key, setKey] = useState(tables[0]?.key ?? '')
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')
  const [name, setName] = useState('')
  const nameId = useId()

  const download = async () => {
    setBusy(true)
    setMessage('')
    try {
      const blob = await downloadTable(page, key, exportFilters(filters), 'CSV')
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = csvFileName(page, key, asOf)
      a.click()
      URL.revokeObjectURL(url)
      setMessage('Download started.')
    } catch (e) {
      setMessage(isApiError(e) && e.code === 'forbidden' ? 'Your role cannot export this table.' : 'The export could not be made. Try again.')
    } finally {
      setBusy(false)
    }
  }

  const saveReport = async () => {
    setBusy(true)
    setMessage('')
    try {
      await createReport({ reportName: name.trim(), moduleCode: reportModule(page), definition: { dashboard: page, widget: key, filters: exportFilters(filters) } })
      setName('')
      setMessage('Saved. Find it under Me, Reports and views.')
    } catch (e) {
      setMessage(isApiError(e) && e.code === 'forbidden' ? 'Your role cannot save reports.' : 'The report could not be saved. Try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="export-bar no-print">
      <Button variant="tertiary" icon={Printer} onClick={() => window.print()}>Print</Button>
      {tables.length > 0 && (
        <>
          <label htmlFor={id} className="visually-hidden">Table to export</label>
          <select id={id} value={key} onChange={(e) => setKey(e.target.value)}>
            {tables.map((t) => <option key={t.key} value={t.key}>{t.title}</option>)}
          </select>
          <Button variant="secondary" icon={Download} onClick={() => void download()} disabled={busy || !key}>Download CSV</Button>
        </>
      )}
      {tables.length > 0 && (
        <>
          <label htmlFor={nameId} className="visually-hidden">Report name</label>
          <input id={nameId} value={name} maxLength={120} placeholder="Report name" onChange={(e) => setName(e.target.value)} />
          <Button variant="tertiary" onClick={() => void saveReport()} disabled={busy || !key || !name.trim()}>Save as report</Button>
          <span className="muted">A report keeps the chosen table and your filters, not the figures.</span>
        </>
      )}
      <span role="status" className="muted">{message}</span>
    </div>
  )
}
