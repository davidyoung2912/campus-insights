import { useQuery } from '@tanstack/react-query'
import { useEffect, useState, useSyncExternalStore } from 'react'
import { useLocation } from 'react-router'
import { queryKeys } from '../../../shared/api/queryKeys'
import { getReviewRowDetail } from '../../../shared/api/reviewEndpoints'
import { pageRows, pageTicked, type RowTable } from '../../../shared/tools/pageRows'
import { pageSubject } from '../../../shared/tools/pageSubject'
import { Button } from '../../../shared/ui/Button'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Plus, RotateCcw, Trash2 } from '../../../shared/ui/icons'
import { safeRoute } from '../../../shared/widgets/logic/widgetModel'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { asOfFor, briefingText } from '../logic/figures'
import {
  DRAFTS, NOT_SENT, changes, chaseText, draftText, dueColumns, groupColumns, historyText, listSummary, onePagerText, questionText, rowBriefText, rowChoices, sortDayText,
  type DraftKind, type RowChoice, type Section,
} from '../logic/rowTools'
import { todayIso } from '../logic/termClock'
import { CopyBox } from './CopyBox'
import type { ToolViewProps } from './toolViews'
import { usePageFigures } from './usePageFigures'
import { useToolState } from './useToolState'

/** The page's own as-of date where it states one, else today; the person may change it. */
function useAsOf(): string {
  const figures = usePageFigures()
  const [today] = useState(() => todayIso(new Date()))
  return asOfFor(figures)?.slice(0, 10) ?? today
}

const useTables = () => useSyncExternalStore(pageRows.subscribe, pageRows.get)
const useSelected = () => useSyncExternalStore(pageSubject.subscribe, pageSubject.get)

/** One view for the tools that follow the selection (docs/tool-expansion-plan.md TE1), so they are one chunk. */
export default function RowTools(props: ToolViewProps) {
  switch (props.tool.code) {
    case 'row-brief': return <OneRow {...props}>{(row) => <RowBrief row={row} />}</OneRow>
    case 'draft-message': return <OneRow {...props}>{(row) => <Draft {...props} row={row} />}</OneRow>
    case 'question-owner': return <OneRow {...props}>{(row) => <Question {...props} row={row} />}</OneRow>
    case 'row-history': return <RowHistory {...props} />
    case 'list-summary': return <ListSummary />
    case 'ticked-rows': return <Ticked />
    case 'chase-list': return <Chase {...props} />
    case 'sort-day': return <SortDay {...props} />
    case 'changed-since': return <Changed {...props} />
    default: return <OnePager {...props} />
  }
}

function OneRow({ memory, tool, children }: ToolViewProps & { children: (row: RowChoice) => React.ReactNode }) {
  const choices = rowChoices(useSelected()?.row, useTables())
  const [s, update] = useToolState(memory, tool.code, { row: '' })
  if (choices.length === 0) return <p>Select a row on the page first.</p>
  const row = choices.find((c) => c.key === s.row) ?? choices[0]!
  return (
    <div className="stack">
      <SelectField label="Row" value={row.key} options={choices.map((c) => ({ value: c.key, label: c.key === 'selected' ? `Selected: ${c.name}` : c.name }))} onChange={(key) => update({ row: key })} />
      {children(row)}
    </div>
  )
}

function RowBrief({ row }: { row: RowChoice }) {
  const location = useLocation()
  const own = safeRoute(typeof row.cells.route === 'string' ? row.cells.route : undefined)
  return <CopyBox label="Row brief" text={rowBriefText(row, window.location.origin + (own ?? location.pathname + location.search))} />
}

function Draft({ row, memory }: ToolViewProps & { row: RowChoice }) {
  const [s, update] = useToolState(memory, 'draft-kind', { kind: 'chase' as DraftKind })
  return (
    <>
      <SelectField label="What it is for" value={s.kind} options={Object.entries(DRAFTS).map(([value, label]) => ({ value, label }))} onChange={(kind) => update({ kind: kind as DraftKind })} />
      <CopyBox label="Message" editable text={draftText(s.kind, row)} note={NOT_SENT} />
    </>
  )
}

function Question({ row, memory }: ToolViewProps & { row: RowChoice }) {
  const asOf = useAsOf()
  const [s, update] = useToolState(memory, 'question', { column: '', question: '' })
  const figures = row.columns.slice(1)
  const column = figures.find((c) => c.key === s.column) ?? figures.find((c) => c.dataType === 'CURRENCY' || c.dataType === 'NUMBER') ?? figures[0]
  return (
    <>
      {column && <SelectField label="Figure to quote" value={column.key} options={figures.map((c) => ({ value: c.key, label: c.label }))} onChange={(key) => update({ column: key })} />}
      <Field label="Your question" maxLength={300} autoComplete="off" value={s.question} onChange={(e) => update({ question: e.target.value })} />
      <CopyBox label="Message" editable text={questionText(row, column?.key ?? '', s.question, asOf)} note={NOT_SENT} />
    </>
  )
}

function RowHistory({ context }: ToolViewProps) {
  const { owner, selection } = useWorkspace()
  const subject = useSelected()
  const reviewCode = context.pageKey?.replace('review-', '') ?? ''
  const rowRef = subject?.type === 'reviewRow' ? subject.id : ''
  const propertyId = selection?.propertyId
  // The row panel's own query, so the two share what is loaded.
  const query = useQuery({ queryKey: queryKeys.analytics(owner, `review-${reviewCode}-row`, { propertyId, rowRef }), queryFn: ({ signal }) => getReviewRowDetail(reviewCode, rowRef, propertyId, signal), enabled: !!rowRef })
  if (!rowRef) return <p>Select a row on this review first.</p>
  if (query.isPending) return <p className="muted">Loading the history…</p>
  if (query.isError) return <p role="status">The history could not be loaded.</p>
  const records = query.data.data.records
  if (records.length === 0) return <p>Nothing has been recorded about {subject!.label || 'this row'} yet.</p>
  return <CopyBox label={`History of ${subject!.label || 'the row'}`} text={historyText(records)} />
}

const summaries = (tables: readonly RowTable[]) => tables.map((t) => listSummary(t).join('\n')).join('\n\n')

function ListSummary() {
  const tables = useTables()
  if (tables.length === 0) return <p>This page shows no list.</p>
  return <CopyBox label="Summary of the rows shown" text={summaries(tables)} />
}

function Ticked() {
  const ticked = useSyncExternalStore(pageTicked.subscribe, pageTicked.get).filter((t) => t.rows.length > 0)
  if (ticked.length === 0) return <p>Tick rows on the page first (Select rows).</p>
  return <CopyBox label="The ticked rows" text={summaries(ticked)} />
}

/** The lists that have a date to chase, and which list and date are chosen. */
function useDated({ memory, tool }: ToolViewProps) {
  const tables = useTables().filter((t) => dueColumns(t.columns).length > 0)
  const asOf = useAsOf()
  const [s, update] = useToolState(memory, tool.code, { list: '', date: '', group: '', asOf: '' })
  const table = tables.find((t) => t.title === s.list) ?? tables[0]
  const dates = table ? dueColumns(table.columns) : []
  const date = dates.find((c) => c.key === s.date) ?? dates[0]
  const controls = table && date && (
    <>
      {tables.length > 1 && <SelectField label="List" value={table.title} options={tables.map((t) => ({ value: t.title, label: t.title }))} onChange={(list) => update({ list })} />}
      {dates.length > 1 && <SelectField label="Date to go by" value={date.key} options={dates.map((c) => ({ value: c.key, label: c.label }))} onChange={(key) => update({ date: key })} />}
      <Field label="As of" type="date" value={s.asOf || asOf} onChange={(e) => update({ asOf: e.target.value })} />
    </>
  )
  return { table, date, asOf: s.asOf || asOf, group: s.group, update, controls }
}

const NO_DATES = 'No list on this page has a due date.'

function Chase(props: ToolViewProps) {
  const { table, date, asOf, group, update, controls } = useDated(props)
  if (!table || !date) return <p>{NO_DATES}</p>
  const groups = groupColumns(table.columns)
  const by = groups.find((c) => c.key === group) ?? groups[0]
  const text = chaseText(table, date.key, by?.key ?? '', asOf)
  return (
    <div className="stack">
      {controls}
      {by && groups.length > 1 && <SelectField label="Group by" value={by.key} options={groups.map((c) => ({ value: c.key, label: c.label }))} onChange={(key) => update({ group: key })} />}
      {text ? <CopyBox label="Chase list" editable text={text} note={NOT_SENT} /> : <p role="status">Nothing is overdue on that date.</p>}
    </div>
  )
}

function SortDay(props: ToolViewProps) {
  const { table, date, asOf, controls } = useDated(props)
  if (!table || !date) return <p>{NO_DATES}</p>
  return (
    <div className="stack">
      {controls}
      <CopyBox label="Checklist" editable text={sortDayText(table, date.key, asOf)} />
    </div>
  )
}

function Changed({ context, memory }: ToolViewProps) {
  const tables = useTables()
  if (tables.length === 0) return <p>This page shows no list.</p>
  return <div className="stack">{tables.map((t) => <ChangedList key={t.title} table={t} memory={memory} at={`seen:${context.pageKey}:${context.propertyId}:${t.title}`} />)}</div>
}

function ChangedList({ table, memory, at }: { table: RowTable; memory: ToolViewProps['memory']; at: string }) {
  const [seen, setSeen] = useState(() => memory.get<RowTable | null>(at, null))
  // The first look is remembered; later ones are compared with it until the person starts again.
  useEffect(() => { if (!memory.get<RowTable | null>(at, null)) memory.set(at, table) }, [memory, at, table])
  const lines = seen ? changes(seen, table) : []
  const again = () => { memory.set(at, table); setSeen(table) }
  return (
    <section className="tool-card stack" aria-label={table.title}>
      <h4>{table.title}</h4>
      {!seen ? <p role="status">Noted {table.rows.length} rows. Open this again later to see what is different.</p>
        : lines.length === 0 ? <p role="status">Nothing is different.</p>
          : <ul>{lines.map((l) => <li key={l}>{l}</li>)}</ul>}
      {seen && lines.length > 0 && <div><Button icon={RotateCcw} variant="secondary" className="btn--small" onClick={again}>Start again from now</Button></div>}
    </section>
  )
}

function OnePager({ context, memory }: ToolViewProps) {
  const figures = usePageFigures()
  const tables = useTables()
  const [s, update] = useToolState(memory, 'one-pager', { sections: [] as Section[] })
  const title = context.pageTitle ?? 'Campus Insights'
  const heading = title === context.line ? title : `${title}: ${context.line}`
  const hasFigures = figures.cards.length > 0 || !!figures.plain?.length
  const add = () => update({ sections: [...s.sections.filter((x) => x.title !== heading), { title: heading, text: briefingText(title, context.line, figures, hasFigures ? [] : tables) }] })
  return (
    <div className="stack">
      <div><Button icon={Plus} className="btn--small" disabled={!hasFigures && tables.length === 0} onClick={add}>Add this page</Button></div>
      {s.sections.length === 0 && <p>Nothing collected yet. Add this page, move to another, and add that one.</p>}
      {s.sections.length > 0 && (
        <>
          <ul className="tool-card">
            {s.sections.map((x) => (
              <li key={x.title}>
                {x.title} <Button icon={Trash2} variant="secondary" className="btn--small" aria-label={`Remove ${x.title}`} onClick={() => update({ sections: s.sections.filter((y) => y !== x) })}>Remove</Button>
              </li>
            ))}
          </ul>
          <CopyBox label="The one-pager" editable text={onePagerText(s.sections)} />
        </>
      )}
    </div>
  )
}
