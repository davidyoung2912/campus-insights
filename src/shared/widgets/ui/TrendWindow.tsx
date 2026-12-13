import { CalendarRange } from '../../ui/icons'
import { TREND_WINDOWS } from '../logic/trendWindow'

export function TrendWindow({ months, onChange }: { months: number; onChange: (m: number) => void }) {
  return (
    <div className="chart-filters" role="group" aria-label="Trend window">
      <span className="muted">Trend charts</span>
      {TREND_WINDOWS.map((m) => (
        <button key={m} type="button" className="chip" aria-pressed={months === m} onClick={() => onChange(m)}>
          <CalendarRange aria-hidden="true" className="btn__icon" /> Last {m} months
        </button>
      ))}
    </div>
  )
}
