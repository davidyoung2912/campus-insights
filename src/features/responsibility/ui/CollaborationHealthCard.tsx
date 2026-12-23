import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { getCollaborationHealth } from '../../../shared/api/knowledgeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { groupLabel, measureText } from '../logic/measures'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { shareGauges } from '../logic/pictures'

/** Collaboration health (C10): how work moves across the apps. Groups are kinds and properties, never people. */
export function CollaborationHealthCard() {
  const { owner } = useWorkspace()
  const onAsk = useAskAboutMark('Collaboration health')
  const [days, setDays] = useState('30')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'collaboration-health', { days }), queryFn: ({ signal }) => getCollaborationHealth(Number(days), signal) })
  return (
    <Card>
      <h2 className="chart__title">Collaboration health</h2>
      <p className="muted">These describe the process and never rank people.</p>
      <SelectField label="Period" value={days} options={[['7', 'Last 7 days'], ['30', 'Last 30 days'], ['90', 'Last 90 days']].map(([value, label]) => ({ value: value!, label: label! }))} onChange={setDays} />
      {query.isError && <p>{saveProblem(query.error)}</p>}
      {query.data && <Picture id="collaboration-health" data={shareGauges('Collaboration health: shares', query.data.data.measures)} onAsk={onAsk} />}
      {query.data && (
        <dl>
          {query.data.data.measures.map((m) => (
            <div key={m.code}>
              <dt><strong>{m.label}: {measureText(m)}</strong></dt>
              <dd className="muted">{m.definition}</dd>
              {m.rows.length > 1 && (
                <dd>
                  <details>
                    <summary>By group</summary>
                    <ul>{m.rows.map((r) => <li key={r.label}>{groupLabel(r.label)}: {measureText({ unit: m.unit, value: r.value })}</li>)}</ul>
                  </details>
                </dd>
              )}
            </div>
          ))}
        </dl>
      )}
    </Card>
  )
}
