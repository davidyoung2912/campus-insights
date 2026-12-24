import { useId } from 'react'
import { MetricDefinitionText } from '../../../shared/widgets/ui/MetricDefinitionText'
import { valueText, workingFor } from '../logic/figures'
import { NO_FIGURES, usePageFigures } from './usePageFigures'
import { useToolState } from './useToolState'
import type { ToolViewProps } from './toolViews'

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
      <MetricDefinitionText code={card.metric.code} />
    </div>
  )
}
