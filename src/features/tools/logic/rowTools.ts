/**
 * The tools that follow the selection (docs/tool-expansion-plan.md TE1): they rearrange the rows on screen into text. The only arithmetic is a count and a sum of the rows shown;
 * a ratio, a rate or a price is never added up. Framework-free.
 */
import type { ReviewRecordDetail } from '../../../shared/api/types'
import type { RowTable } from '../../../shared/tools/pageRows'
import type { SubjectRow } from '../../../shared/tools/pageSubject'
import { formatDate, formatPlain, formatValue, isNumber, NOT_AVAILABLE } from '../../../shared/widgets/logic/format'
import { cellText, type ColumnInput, type Row } from '../../../shared/widgets/logic/table'

export const SOURCE = 'Source: Campus Insights, synthetic demonstration data.'
export const NOT_SENT = 'Copy. Nothing is sent.'

/** Rows offered in a row picker, and listed in a text. Untuned. */
export const ROWS_OFFERED = 100

export interface RowChoice extends SubjectRow {
  key: string
  /** The first column, which names the row. */
  name: string
}

const nameOf = (columns: readonly ColumnInput[], cells: Row): string => (columns[0] ? cellText(columns[0], cells) : 'Row')

/** The selected row first, then every listed row. */
export function rowChoices(selected: SubjectRow | undefined, tables: readonly RowTable[]): RowChoice[] {
  const listed = tables.flatMap((t, i) => t.rows.map((cells, j) => ({ key: `${i}-${j}`, name: nameOf(t.columns, cells), title: t.title, columns: t.columns, cells, actions: [] as string[] })))
  const first = selected ? [{ ...selected, key: 'selected', name: nameOf(selected.columns, selected.cells) }] : []
  return [...first, ...listed.slice(0, ROWS_OFFERED)]
}

const rowLines = (row: RowChoice): string[] => row.columns.map((c) => `${c.label}: ${cellText(c, row.cells)}`)

export function rowBriefText(row: RowChoice, link: string): string {
  return [`${row.title}: ${row.name}`, ...rowLines(row), ...(row.actions.length ? [`Can be done: ${row.actions.join(', ')}`] : []), `Link: ${link}`, '', SOURCE].join('\n')
}

/** Columns a total means something for: amounts and counts, never a rate, price, age or score. */
const ADDS = /amount|balance|exposure|cost|spend|value|total|beds|count|blockers|late|done|charges|fees?|owed|overdue|open/i
const NEVER_ADDS = /rent|price|\bper\b|per[A-Z]|rate|average|median|days|\bage\b|ageDays|percent|rank|score/i

export const additive = (columns: readonly ColumnInput[]): ColumnInput[] =>
  columns.filter((c) => (c.dataType === 'CURRENCY' || c.dataType === 'NUMBER') && [c.key, c.label].some((t) => ADDS.test(t)) && ![c.key, c.label].some((t) => NEVER_ADDS.test(t)))

const amount = (c: ColumnInput, n: number) => (c.dataType === 'CURRENCY' ? formatValue(n, 'CURRENCY') : formatPlain(n))

const dateOf = (v: unknown): string | null => (typeof v === 'string' && /^\d{4}-\d{2}-\d{2}/.test(v) ? v.slice(0, 10) : null)

/** Count, totals, oldest and largest of one list as it is shown. */
export function listSummary({ title, columns, rows, total }: RowTable): string[] {
  const lines = [`${title}: ${rows.length} ${rows.length === 1 ? 'row' : 'rows'}${total > rows.length ? ` shown of ${total}, so the figures below cover only those shown` : ''}`]
  if (rows.length === 0) return lines
  const mixed = new Set(rows.map((r) => r.currencyCode).filter(Boolean)).size > 1
  for (const c of additive(columns)) {
    if (mixed && c.key !== 'count') { lines.push(`${c.label}: not totalled, the rows use more than one currency`); continue }
    const held = rows.flatMap((r) => (isNumber(r[c.key]) ? [{ row: r, n: r[c.key] as number }] : []))
    if (held.length === 0) { lines.push(`${c.label}: ${NOT_AVAILABLE}`); continue }
    const largest = held.reduce((a, b) => (b.n > a.n ? b : a))
    const missing = rows.length - held.length
    lines.push(`${c.label}: ${amount(c, held.reduce((sum, x) => sum + x.n, 0))} in total${missing ? ` (${missing} without a value)` : ''}; largest ${amount(c, largest.n)}, ${nameOf(columns, largest.row)}`)
  }
  for (const c of columns.filter((x) => x.dataType === 'DATE')) {
    const dated = rows.flatMap((r) => { const d = dateOf(r[c.key]); return d ? [{ row: r, d }] : [] })
    if (dated.length === 0) continue
    const oldest = dated.reduce((a, b) => (b.d < a.d ? b : a))
    lines.push(`Earliest ${c.label.toLowerCase()}: ${formatDate(oldest.d)}, ${nameOf(columns, oldest.row)}`)
  }
  return lines
}

const DUE_KEY = /due|neededby|nextdate|review|expiry|deadline|by date/i

export const dueColumns = (columns: readonly ColumnInput[]): ColumnInput[] => columns.filter((c) => c.dataType === 'DATE' && (DUE_KEY.test(c.key) || DUE_KEY.test(c.label)))

const WHO_KEY = /owner|assigned|lead|decider|withname|requester|fromname|property/i

export const groupColumns = (columns: readonly ColumnInput[]): ColumnInput[] => columns.filter((c) => c.dataType === 'TEXT' && WHO_KEY.test(c.key))

const DONE = /complete|closed|resolved|cancel|^done$/i
const isDone = (columns: readonly ColumnInput[], row: Row) => columns.some((c) => /status|state|stage/i.test(c.key) && DONE.test(String(row[c.key] ?? '')))

/** Rows past their date on `asOf`, finished ones left out, under each owner or property; oldest first. */
export function chaseText({ title, columns, rows, total }: RowTable, dateKey: string, groupKey: string, asOf: string): string | null {
  const date = columns.find((c) => c.key === dateKey)
  if (!date) return null
  const late = rows
    .flatMap((row) => { const d = dateOf(row[dateKey]); return d && d < asOf && !isDone(columns, row) ? [{ row, d }] : [] })
    .sort((a, b) => a.d.localeCompare(b.d))
  if (late.length === 0) return null
  const groups = new Map<string, typeof late>()
  for (const x of late) {
    const who = String(x.row[groupKey] ?? '').trim() || 'Not named'
    groups.set(who, [...(groups.get(who) ?? []), x])
  }
  const lines = [`${title}: ${late.length} overdue as of ${formatDate(asOf)}${total > rows.length ? `, from the ${rows.length} of ${total} rows shown` : ''}`]
  for (const [who, list] of [...groups].sort(([a], [b]) => a.localeCompare(b))) {
    lines.push('', who)
    for (const { row, d } of list) lines.push(`- ${nameOf(columns, row)} (${date.label.toLowerCase()} ${formatDate(d)})`)
  }
  return lines.join('\n')
}

const PRIORITY: Readonly<Record<string, number>> = { CRITICAL: 0, URGENT: 0, HIGH: 1, MEDIUM: 2, NORMAL: 2, LOW: 3 }

/** A checklist: by date, then priority where the list has one; rows with no date last. */
export function sortDayText({ title, columns, rows }: RowTable, dateKey: string, asOf: string): string {
  const priority = columns.find((c) => /priority|severity/i.test(c.key))
  const rank = (r: Row) => (priority ? PRIORITY[String(r[priority.key] ?? '').toUpperCase()] ?? 4 : 0)
  const open = rows.filter((r) => !isDone(columns, r))
  const sorted = [...open].sort((a, b) => (dateOf(a[dateKey]) ?? '9999').localeCompare(dateOf(b[dateKey]) ?? '9999') || rank(a) - rank(b))
  return [`${title}: ${formatDate(asOf)}`, ...sorted.slice(0, ROWS_OFFERED).map((r) => {
    const d = dateOf(r[dateKey])
    const notes = [d ? `${d < asOf ? 'overdue, was due' : 'due'} ${formatDate(d)}` : 'no date', ...(priority && r[priority.key] ? [cellText(priority, r).toLowerCase()] : [])]
    return `[ ] ${nameOf(columns, r)} (${notes.join(', ')})`
  })].join('\n')
}

export const DRAFTS = { chase: 'Chase it', update: 'Give an update', request: 'Ask for help' } as const
export type DraftKind = keyof typeof DRAFTS

const DRAFT_WORDS: Readonly<Record<DraftKind, [string, string]>> = {
  chase: ['Could you tell me where this stands and when you expect to finish it?', 'If something is holding it up, please say what.'],
  update: ['Here is where this stands.', 'I will say if anything changes.'],
  request: ['I need help to move this on.', 'Could you say whether you can take it, or who should?'],
}

export function draftText(kind: DraftKind, row: RowChoice): string {
  const [ask, close] = DRAFT_WORDS[kind]
  return [`Hello,`, '', `About ${row.name} (${row.title}).`, ...rowLines(row).slice(1), '', ask, close, '', 'Thank you.'].join('\n')
}

export function questionText(row: RowChoice, columnKey: string, question: string, asOf: string): string {
  const figure = row.columns.find((c) => c.key === columnKey)
  return [
    `Question about ${row.name} (${row.title})`,
    ...(figure ? [`${figure.label}: ${cellText(figure, row.cells)}`] : []),
    `As of ${formatDate(asOf)}`,
    '',
    question.trim() || '(type your question)',
    '',
    SOURCE,
  ].join('\n')
}

/** Each row under its name; a repeated name is numbered so two rows never merge. */
function byName({ columns, rows }: RowTable): Map<string, Row> {
  const map = new Map<string, Row>()
  for (const row of rows) {
    const name = nameOf(columns, row)
    let key = name
    for (let n = 2; map.has(key); n++) key = `${name} (${n})`
    map.set(key, row)
  }
  return map
}

export function changes(before: RowTable, now: RowTable): string[] {
  const was = byName(before)
  const is = byName(now)
  const lines: string[] = []
  for (const [name, row] of is) {
    const old = was.get(name)
    if (!old) { lines.push(`New: ${name}`); continue }
    const moved = now.columns.slice(1).filter((c) => cellText(c, old) !== cellText(c, row))
    if (moved.length) lines.push(`Changed: ${name} (${moved.map((c) => `${c.label} ${cellText(c, old)} to ${cellText(c, row)}`).join('; ')})`)
  }
  for (const name of was.keys()) if (!is.has(name)) lines.push(`No longer listed: ${name}`)
  return lines
}

export function historyText(records: readonly ReviewRecordDetail[]): string {
  return records.flatMap((r) => [
    r.title,
    `Stages: ${r.stages.map((s) => (s.current ? `[${s.label}]` : s.label)).join(' > ')}`,
    ...r.lines.map((l) => `Line: ${l.description}, ${formatValue(l.amount, 'CURRENCY')}`),
    ...r.evidence.map((e) => `Evidence: ${e.title} (${e.referenceCode})`),
    ...r.history.map((h) => `${formatDate(h.date)}: ${h.label} by ${h.byName}${h.note ? `, ${h.note}` : ''}`),
    '',
  ]).join('\n').trim()
}

export interface Section {
  title: string
  text: string
}

export const onePagerText = (sections: readonly Section[]): string => [...sections.map((s) => s.text.replace(`\n\n${SOURCE}`, '')), SOURCE].join('\n\n')
