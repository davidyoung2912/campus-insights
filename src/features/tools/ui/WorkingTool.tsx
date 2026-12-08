import { useId } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getMetricDefinition } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { valueText, workingFor } from '../logic/figures'
import { NO_FIGURES, usePageFigures } from './usePageFigures'
import { useToolState } from './useToolState'
import type { ToolViewProps } from './toolViews'

/** The definition's words, for roles the server lets read them. */
function Definition({ code }: { code: string }) {
  const { owner, user } = useWorkspace()
  const allowed = user?.permissions.includes('PORTFOLIO.READ') ?? false
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'metric-definition', { code }), queryFn: ({ signal }) => getMetricDefinition(code, signal), enabled: allowed })
  if (!allowed) return <p className="muted">The written definition is not part of your access.</p>
  if (q.isPending) return <p className="muted">Loading the definition…</p>
  if (q.isError) return <p className="muted">The written definition could not be loaded.</p>
  const d = q.data.data
  return (
    <section className="tool-card">
      <h4>Definition</h4>
      <p>{d.definitionText}</p>
      {d.formulaText && <p><strong>Formula:</strong> {d.formulaText}</p>}
      {(d.caveats ?? []).map((c) => <p key={c} className="muted">{c}</p>)}
    </section>
  )
}

export default function WorkingTool({ memory }: ToolViewProps) {
  const { cards } = usePageFigures()
  const [s, update] = useToolState(memory, 'working', { key: '' })
  const id = useId()
  if (cards.length === 0) return <p>{NO_FIGURES}</p>
  const card = cards.find((c) => c.key === s.key) ?? cards[0]
  return (
    <div className="stack">
      <div className="field">
        <div className="field__top"><label htmlFor={id}>Figure on this page</label></div>
        <select id={id} className="field__input" value={card.key} onChange={(e) => update({ key: e.target.value })}>
          {cards.map((c) => <option key={c.key} value={c.key}>{c.title}: {valueText(c.metric)}</option>)}
        </select>
      </div>
      <dl className="tool-facts tool-card tool-card--answer">{workingFor(card).map((l) => <div key={l.label}><dt>{l.label}</dt><dd>{l.value}</dd></div>)}</dl>
      <Definition code={card.metric.code} />
    </div>
  )
}
