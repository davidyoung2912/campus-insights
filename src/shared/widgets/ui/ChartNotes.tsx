import { useState } from 'react'
import type { ChartSeriesInput } from '../logic/chart'
import { markOf, type ChartNote } from '../logic/chartNotes'
import { Button } from '../../ui/Button'
import { SelectField } from '../../ui/Field'
import { MessageSquare, X } from '../../ui/icons'
import { ThreadPanel } from '../../threads/ui/ThreadPanel'

/** Comments on a chart's points (CHT-01): the points already talked about, and a way to start on any other that works by keyboard. */
export function ChartNotes({ title, chartKey, propertyId, series, notes }: { title: string; chartKey: string; propertyId: string; series: readonly ChartSeriesInput[]; notes: readonly ChartNote[] }) {
  const [open, setOpen] = useState<string | null>(null)
  const [choosing, setChoosing] = useState(false)
  const points = series.flatMap((s) => s.points.map((p) => ({ value: markOf(chartKey, s.id, String(p.label ?? p.x)), label: series.length > 1 ? `${s.name}, ${p.label ?? p.x}` : String(p.label ?? p.x) })))
  const nameOf = (mark: string) => points.find((p) => p.value === mark)?.label ?? mark.split('|').slice(2).join('|')
  return (
    <div className="chart__notes">
      {notes.length > 0 && (
        <ul className="chart__notes-list" aria-label={`Points with comments on ${title}`}>
          {notes.map((n) => (
            <li key={n.mark}><Button icon={MessageSquare} variant="tertiary" aria-expanded={open === n.mark} onClick={() => setOpen(open === n.mark ? null : n.mark)}>{`${nameOf(n.mark)}: ${n.count} comment${n.count === 1 ? '' : 's'}`}</Button></li>
          ))}
        </ul>
      )}
      <Button icon={choosing ? X : MessageSquare} variant="tertiary" aria-expanded={choosing} onClick={() => setChoosing(!choosing)}>{choosing ? 'Close' : 'Comment on a point'}</Button>
      {choosing && <SelectField label={`Point on ${title}`} value={open ?? ''} emptyLabel="Choose a point" options={points} onChange={(v) => setOpen(v || null)} />}
      {open && <ThreadPanel subjectType="CHART" subjectId={propertyId} mark={open} title={`About ${nameOf(open)}`} />}
    </div>
  )
}
