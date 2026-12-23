import { useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { exportDataScope } from '../../../shared/api/dataScopeEndpoints'
import type { DataScopeAnalysisSpec } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { Download } from '../../../shared/ui/icons'
import { saveBlob } from '../../../shared/ui/download'

const FORMATS = [{ value: 'CSV', label: 'CSV' }, { value: 'XLSX', label: 'Excel' }, { value: 'PDF', label: 'PDF' }] as const

/** The server runs the analysis again for the person exporting, so the file holds only what they may see. */
export function ExportDialog({ spec, onClose }: { spec: DataScopeAnalysisSpec; onClose: () => void }) {
  const [format, setFormat] = useState<'CSV' | 'XLSX' | 'PDF'>('CSV')
  const make = useMutation({
    mutationFn: () => exportDataScope({ spec, format }),
    onSuccess: (blob) => saveBlob(blob, `datascope-${spec.dataset?.toLowerCase()}.${format.toLowerCase()}`),
  })
  return (
    <Dialog title="Export" subtext="The table as you see it, with your own access." icon={Download} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); make.mutate() }}>
        <SelectField label="Format" value={format} options={[...FORMATS]} onChange={(v) => setFormat(v as 'CSV')} />
        {make.isSuccess && <p className="muted" role="status">Download started.</p>}
        {make.isError && <Banner kind="danger" title="The export could not be made"><p>{saveProblem(make.error)}</p></Banner>}
        <div className="work-actions"><Button icon={Download} type="submit" disabled={make.isPending}>Download</Button></div>
      </form>
    </Dialog>
  )
}
