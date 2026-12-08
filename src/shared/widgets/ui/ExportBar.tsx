import { useId, useState } from 'react'
import { createReport, downloadTable, type DashboardPage, type ExportFormat } from '../../api/endpoints'
import { isApiError } from '../../api/errors'
import type { Widget } from '../../api/types'
import { Button } from '../../ui/Button'
import { SelectField } from '../../ui/Field'
import { ChevronDown, Download, Printer, FilePlus, Images } from '../../ui/icons'
import { createSnapshot } from '../../api/expansionEndpoints'
import { ShareButton } from '../../share/ShareButton'
import { exportFileName, exportFilters, exportableTables, reportModule } from '../logic/exportModel'

/** The pages the server will freeze (`FollowThroughRules.SnapshotDashboards`). */
const FREEZABLE: readonly string[] = ['leasing', 'regional', 'finance', 'facilities', 'marketing', 'procurement']
const FORMATS = [{ value: 'CSV', label: 'CSV' }, { value: 'XLSX', label: 'Excel' }, { value: 'PDF', label: 'PDF' }]

/** Print or send the page, or download one of its tables as a CSV, Excel or PDF file the server builds for this user (permissions and scope are checked there, so a refusal is shown, not hidden). */
export function ExportBar({ page, widgets, filters, asOf }: { page: DashboardPage; widgets: readonly Widget[]; filters: Record<string, string>; asOf: string }) {
  const tables = exportableTables(widgets)
  const id = useId()
  const [key, setKey] = useState(tables[0]?.key ?? '')
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')
  const [name, setName] = useState('')
  const [format, setFormat] = useState<ExportFormat>('CSV')
  const nameId = useId()
  const panelId = useId()
  const [open, setOpen] = useState(false)

  const download = async () => {
    setBusy(true)
    setMessage('')
    try {
      const blob = await downloadTable(page, key, exportFilters(filters), format)
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = exportFileName(page, key, asOf, format)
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

  const freeze = async () => {
    setBusy(true)
    setMessage('')
    try {
      await createSnapshot({ title: name.trim(), dashboard: page, widget: key, filters: exportFilters(filters) })
      setName('')
      setMessage('Kept. Someone else approves it under Me, Snapshots.')
    } catch (e) {
      setMessage(isApiError(e) && e.code === 'forbidden' ? 'Your role cannot keep snapshots.' : 'The snapshot could not be kept. Try again.')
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
        <ShareButton />
      </div>
      {open && (
        <div id={panelId} className="export-bar__panel">
          <div className="field">
            <div className="field__top"><label htmlFor={id}>Table from this page</label></div>
            <select id={id} className="field__input" value={key} onChange={(e) => setKey(e.target.value)}>
              {tables.map((t) => <option key={t.key} value={t.key}>{t.title}</option>)}
            </select>
          </div>
          <SelectField label="File type" value={format} options={FORMATS} onChange={(v) => setFormat(v as ExportFormat)} />
          <div><Button icon={Download} onClick={() => void download()} disabled={busy || !key}>Download</Button></div>
          <div className="field">
            <div className="field__top"><label htmlFor={nameId}>Or name it, to save a report or keep a snapshot</label></div>
            <p id={`${nameId}-hint`} className="field__hint">Name it to run it again later. A report keeps this table and your filters, not today’s figures.</p>
            <input id={nameId} aria-describedby={`${nameId}-hint`} className="field__input" value={name} maxLength={120} onChange={(e) => setName(e.target.value)} />
          </div>
          <div><Button icon={FilePlus} variant="secondary" onClick={() => void saveReport()} disabled={busy || !key || !name.trim()}>Save as report</Button></div>
          {FREEZABLE.includes(page) && <div><Button icon={Images} variant="secondary" onClick={() => void freeze()} disabled={busy || !key || !name.trim()}>Keep today’s figures</Button></div>}
        </div>
      )}
      <p role="status" className="muted export-bar__said">{message}</p>
    </div>
  )
}
