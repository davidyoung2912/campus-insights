import type { Mark } from '../logic/chartInsight'
import type { ChartSeriesInput } from '../logic/chart'
import { multiplesPanels } from '../logic/multiples'
import { useHighlight } from './useHighlight'

const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']

/** One small line chart per series on a shared time axis. Panels share a scale when the series share a unit, so a taller line really is a bigger number; the caption says when they do not. */
export default function MultiplesChart({ series, marks }: { series: readonly ChartSeriesInput[]; marks: readonly Mark[] }) {
  const m = multiplesPanels(series)
  const h = useHighlight(marks)
  if (!m) return <p className="muted">There is not enough data for a set of small charts.</p>
  return (
    <div className="multiples">
      <ul className={`multiples__grid multiples__grid--${m.cols}`}>
        {m.panels.map((p, i) => (
          <li key={p.id} className={h.cls('multiples__panel', p.name, p.id)} {...h.on(p.name)} style={{ ['--i' as string]: i }}>
            <p className="multiples__name">{p.name}</p>
            <p className="multiples__now"><strong>{p.last?.text}</strong>{p.change && <span className="muted"> {p.change}</span>}</p>
            <svg viewBox="0 0 220 90" className="multiples__svg" role="img" aria-label={p.text} focusable="false">
              <path d={p.area} fill={COLOURS[i % 5]} opacity="0.12" />
              <path d={p.line} fill="none" stroke={COLOURS[i % 5]} strokeWidth="2.25" strokeLinejoin="round" strokeLinecap="round" />
              {p.last && <circle cx={p.last.x} cy={p.last.y} r="3.5" fill={COLOURS[i % 5]} stroke="var(--bg)" strokeWidth="1.5" />}
            </svg>
          </li>
        ))}
      </ul>
      <p className="muted multiples__key">{m.shared ? 'All panels use the same scale, so heights can be compared.' : 'Each panel has its own scale because the measures differ; compare shapes, not heights.'}</p>
    </div>
  )
}
