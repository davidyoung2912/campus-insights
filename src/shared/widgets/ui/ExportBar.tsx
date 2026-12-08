import { useId, useState } from 'react'
import { createReport, downloadTable, type DashboardPage } from '../../api/endpoints'
import { isApiError } from '../../api/errors'
import type { Widget } from '../../api/types'
import { Button } from '../../ui/Button'
import { ChevronDown, Download, Printer, FilePlus } from '../../ui/icons'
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
  const panelId = useId()
  const [open, setOpen] = useState(false)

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
      <div className="export-bar__row">
        {tables.length > 0 && (
          <Button variant="secondary" icon={Download} aria-expanded={open} aria-controls={open ? panelId : undefined} onClick={() => setOpen((v) => !v)}>
            Download or save a table <ChevronDown aria-hidden="true" />
          </Button>
        )}
        <Button variant="tertiary" icon={Printer} onClick={() => window.print()}>Print page</Button>
      </div>
      {open && (
        <div id={panelId} className="export-bar__panel">
          <div className="field">
            <div className="field__top"><label htmlFor={id}>Table from this page</label></div>
            <select id={id} className="field__input" value={key} onChange={(e) => setKey(e.target.value)}>
              {tables.map((t) => <option key={t.key} value={t.key}>{t.title}</option>)}
            </select>
          </div>
          <div><Button icon={Download} onClick={() => void download()} disabled={busy || !key}>Download CSV</Button></div>
          <div className="field">
            <div className="field__top"><label htmlFor={nameId}>Or save it as a report</label></div>
            <p id={`${nameId}-hint`} className="field__hint">Name it to run it again later. A report keeps this table and your filters, not today’s figures.</p>
            <input id={nameId} aria-describedby={`${nameId}-hint`} className="field__input" value={name} maxLength={120} onChange={(e) => setName(e.target.value)} />
          </div>
          <div><Button icon={FilePlus} variant="secondary" onClick={() => void saveReport()} disabled={busy || !key || !name.trim()}>Save as report</Button></div>
        </div>
      )}
      <p role="status" className="muted export-bar__said">{message}</p>
    </div>
  )
}
