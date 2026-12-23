import { useState } from 'react'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { SelectField } from '../../../shared/ui/Field'
import { toChart } from '../logic/result'
import type { DataScopeResult } from '../../../shared/api/types'
import type { Dataset } from '../logic/types'

export function ResultChart({ d, result }: { d: Dataset; result: DataScopeResult }) {
  const [measure, setMeasure] = useState('')
  const index = Math.max(0, result.measures.findIndex((m) => m.code === measure))
  const chart = toChart(result, d, index)
  return (
    <>
      {result.measures.length > 1 && <SelectField label="Figure in the chart" value={result.measures[index]!.code} options={result.measures.map((m) => ({ value: m.code, label: m.label }))} onChange={setMeasure} />}
      {chart ? <ChartWidget chart={chart} chartId="datascope" headingLevel={3} /> : <p>There is nothing to chart. Add a field to rows or columns.</p>}
      {result.rowFields.length > 1 && <p className="muted">The chart shows the first row field. Step into a row in the table to chart what is under it.</p>}
    </>
  )
}
