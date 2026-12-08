import { formatDate } from '../../../shared/widgets/logic/format'
import { asOfFor, quoteCheck } from '../logic/figures'
import { NO_FIGURES, usePageFigures } from './usePageFigures'

export default function QuoteTool() {
  const figures = usePageFigures()
  if (figures.cards.length === 0 && figures.statuses.length === 0) return <p>{NO_FIGURES}</p>
  const check = quoteCheck(figures)
  const asOf = asOfFor(figures)
  return (
    <div className="stack">
      <div className="tool-card tool-card--answer">
        <p role="status"><strong>{check.headline}</strong></p>
        {asOf && <p>Oldest data on this page is as of {formatDate(asOf)}.</p>}
      </div>
      {check.concerns.length > 0 && <ul className="tool-card">{check.concerns.map((c) => <li key={c}>{c}</li>)}</ul>}
      <p className="muted">This reads the page’s own labels. It does not check the figures again.</p>
    </div>
  )
}
