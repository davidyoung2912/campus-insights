import { useState } from 'react'
import { Field } from '../../../shared/ui/Field'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useOptionalWorkspace } from '../../../shared/workspace/useWorkspace'
import { addDays, daysBetween, spanText, termsInScope, todayIso, untilText } from '../logic/termClock'
import { useToolState } from './useToolState'
import type { ToolViewProps } from './toolViews'

/** Terms listed before the rest are summed up, so a wide scope does not bury the date arithmetic. */
const MAX_TERMS = 9

export default function DatesTool({ context, memory }: ToolViewProps) {
  const workspace = useOptionalWorkspace()
  const filters = workspace?.filters
  const usesContext = workspace?.usesContext ?? false
  const [today] = useState(() => todayIso(new Date()))
  const [s, update] = useToolState(memory, 'dates', { from: today, to: '', add: '' })
  const terms = usesContext && filters ? termsInScope(filters, context) : []
  const between = s.to ? daysBetween(s.from, s.to) : null
  const added = s.add.trim() ? addDays(s.from, Number(s.add)) : null

  return (
    <div className="stack">
      <p className="muted">Counted from today, {formatDate(today)}.</p>
      {terms.slice(0, MAX_TERMS).map((t) => (
        <section key={t.academicTermId} className="tool-card">
          <h4>{t.campusName ?? 'Campus'}, {t.academicTermName ?? t.academicTermCode}</h4>
          <dl className="tool-facts">
            <div><dt>Term starts</dt><dd>{formatDate(t.startDate)}, {untilText(daysBetween(today, t.startDate) ?? 0)}</dd></div>
            {t.moveInDate && <div><dt>Move-in</dt><dd>{formatDate(t.moveInDate)}, {untilText(daysBetween(today, t.moveInDate) ?? 0)}</dd></div>}
          </dl>
        </section>
      ))}
      {terms.length > MAX_TERMS && <p className="muted">{terms.length - MAX_TERMS} more terms are in scope. Pick a property to narrow them.</p>}
      {usesContext && filters && terms.length === 0 && <p>No term is recorded for this scope, year and term type.</p>}
      <section className="tool-card">
        <h4>Date arithmetic</h4>
        <Field label="Start date" type="date" value={s.from} onChange={(e) => update({ from: e.target.value })} />
        <Field label="Days until this date" type="date" value={s.to} onChange={(e) => update({ to: e.target.value })} />
        <p role="status">{between === null ? '' : between === 0 ? 'The same day.' : `${spanText(between)} ${between > 0 ? 'after' : 'before'} the start date.`}</p>
        <Field label="Or add days (a minus sign counts back)" inputMode="numeric" value={s.add} onChange={(e) => update({ add: e.target.value })} />
        <p role="status">{!s.add.trim() ? '' : added ? `That is ${formatDate(added)}.` : 'Type a whole number of days.'}</p>
      </section>
    </div>
  )
}
