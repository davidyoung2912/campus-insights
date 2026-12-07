import { useId, useState } from 'react'
import { downloadTableCsv, type DashboardPage } from '../../api/endpoints'
import { isApiError } from '../../api/errors'
import type { Widget } from '../../api/types'
import { Button } from '../../ui/Button'
import { Download, Printer } from '../../ui/icons'
import { csvFileName, exportFilters, exportableTables } from '../logic/exportModel'

/** Print the page, or download one of its tables as a CSV the server builds for this user (permissions and scope are checked there, so a refusal is shown, not hidden). */
export function ExportBar({ page, widgets, filters, asOf }: { page: DashboardPage; widgets: readonly Widget[]; filters: Record<string, string>; asOf: string }) {
  const tables = exportableTables(widgets)
  const id = useId()
  const [key, setKey] = useState(tables[0]?.key ?? '')
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')

  const download = async () => {
    setBusy(true)
    setMessage('')
    try {
      const blob = await downloadTableCsv(page, key, exportFilters(filters))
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
      <span role="status" className="muted">{message}</span>
    </div>
  )
}
