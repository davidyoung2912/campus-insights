/**
 * Winston sets up a table (docs/table-experience-plan.md, P8). A typed request such as "sort by cost, highest first, only late, show 10 rows" is read against the table's own columns and
 * the values its rows hold, and becomes a change to the table's display state. Pure and framework-free. The words stay in the browser; what leaves it is the structured, validated change
 * (column keys, a sort, filters, rows), which the server checks again and describes. Nothing here makes a figure, and nothing is written except what the person chooses to keep.
 */
import type { ColumnInput, Row, Sort } from './table'
import { MAX_SORTS } from './tableLayout'
import { distinctValues, filterKind, NAME_MAX, ROW_CHOICES, sanitiseChoices, withColumnFilter, type ColumnFilter, type ColumnFilters, type TableView } from './tableFilters'

export interface TableChange {
  sorts?: Sort[]
  filters?: Record<string, ColumnFilter>
  clearFilters?: boolean
  /** null means all rows. */
  rows?: number | null
  hide?: string[]
  show?: string[]
  name?: string
}

export interface Interpretation { change: TableChange; lines: string[]; unmatched: string[] }

/** Whether the change asks for any arrangement at all (a name alone is not one). */
export const isEmptyChange = (c: TableChange): boolean => !c.sorts?.length && !Object.keys(c.filters ?? {}).length && !c.clearFilters && c.rows === undefined && !c.hide?.length && !c.show?.length

const POLITE = /^(?:(?:please|can you|could you|winston,?|i want to|i would like to|i'd like to|let's|lets)\s+)+/
const esc = (s: string) => s.replace(/[.*+?^$()|[\]\\{}]/g, '\\$&')
const GLUE = '\x01'
const NUM = '-?\\$?\\s?[\\d,]*\\.?\\d+\\s?[km%]?'
const DAY = '\\d{4}-\\d{2}-\\d{2}'

/** The longest column whose label (or key) appears as whole words in the text. */
export function findColumn(text: string, cols: readonly ColumnInput[]): ColumnInput | null {
  const t = text.toLowerCase()
  let best: ColumnInput | null = null
  let bestLength = 0
  for (const c of cols) {
    for (const name of [c.label.toLowerCase(), c.key.toLowerCase()]) {
      if (name.length < 2) continue
      if (new RegExp('(^|[^a-z0-9])' + esc(name) + 's?($|[^a-z0-9])').test(t) && name.length > bestLength) { best = c; bestLength = name.length }
    }
  }
  return best
}

const DESC = /\b(desc(ending)?|high(est)? to low|(highest|largest|biggest|most|newest|latest) first|z to a|reverse)\b/
const ASC = /\b(asc(ending)?|low(est)? to high|(lowest|smallest|least|oldest|earliest) first|a to z)\b/
const DESC_LEAD = /\b(highest|largest|biggest|most|newest|latest)\b/
const ASC_LEAD = /\b(lowest|smallest|least|oldest|earliest)\b/

export function parseNumber(s: string): number | null {
  const m = /^(-?)\$?\s?([\d,]*\.?\d+)\s?([km%]?)$/.exec(s.trim().toLowerCase())
  if (!m) return null
  const n = Number((m[2] ?? '').replace(/,/g, '')) * (m[3] === 'k' ? 1000 : m[3] === 'm' ? 1_000_000 : 1) * (m[1] === '-' ? -1 : 1)
  return Number.isFinite(n) ? n : null
}

const isNumeric = (c: ColumnInput) => filterKind(c) === 'range'

const MONEY_WORD = /\b(cost|amount|money|value|spend)s?\b/

/** The column meant by "cost" or "amount" where none is called that: the only money column, or the one called Total. Several others is a guess, so none. */
function moneyColumn(clause: string, cols: readonly ColumnInput[]): ColumnInput | null {
  if (!MONEY_WORD.test(clause)) return null
  const money = cols.filter((c) => c.dataType === 'CURRENCY')
  return money.length === 1 ? money[0]! : money.find((c) => c.label.toLowerCase() === 'total') ?? null
}

function sortFrom(clause: string, cols: readonly ColumnInput[]): Sort | 'none' | null {
  const col = findColumn(clause, cols) ?? moneyColumn(clause, cols)
  if (!col) return null
  if (col.sortable === false) return 'none'
  const desc = DESC.test(clause) || (DESC_LEAD.test(clause) && !ASC.test(clause))
  const asc = ASC.test(clause) || ASC_LEAD.test(clause)
  return { key: col.key, dir: desc ? 'desc' : asc ? 'asc' : isNumeric(col) ? 'desc' : 'asc' }
}

const glued = (clause: string) => clause.replaceAll(' and ', ' ' + GLUE + ' ')

function numericFilter(clause: string, cols: readonly ColumnInput[]): [string, ColumnFilter] | null {
  const col = findColumn(clause, cols)
  if (!col || filterKind(col) !== 'range') return null
  const between = new RegExp('(?:between|from)\\s+(' + NUM + ')\\s+(?:and|to|' + GLUE + ')\\s+(' + NUM + ')').exec(glued(clause))
  if (between) {
    const a = parseNumber(between[1]!)
    const b = parseNumber(between[2]!)
    if (a !== null && b !== null) return [col.key, { kind: 'range', min: Math.min(a, b), max: Math.max(a, b) }]
  }
  const over = new RegExp('(?:over|above|more than|greater than|at least|exceeds?|exceeding|>=?|from)\\s*(' + NUM + ')').exec(clause)
  const under = new RegExp('(?:under|below|less than|at most|up to|no more than|<=?)\\s*(' + NUM + ')').exec(clause)
  const lo = over ? parseNumber(over[1]!) : null
  const hi = under ? parseNumber(under[1]!) : null
  if (lo === null && hi === null) return null
  return [col.key, { kind: 'range', ...(lo !== null ? { min: lo } : {}), ...(hi !== null ? { max: hi } : {}) }]
}

function dateFilter(clause: string, cols: readonly ColumnInput[]): [string, ColumnFilter] | null {
  const col = findColumn(clause, cols)
  if (!col || filterKind(col) !== 'dates') return null
  const both = new RegExp('(?:between|from)\\s+(' + DAY + ')\\s+(?:and|to|' + GLUE + ')\\s+(' + DAY + ')').exec(glued(clause))
  if (both) return [col.key, { kind: 'dates', from: both[1]!, to: both[2]! }]
  const from = new RegExp('(?:after|since|from|on or after)\\s+(' + DAY + ')').exec(clause)
  const to = new RegExp('(?:before|until|up to|by|on or before)\\s+(' + DAY + ')').exec(clause)
  if (!from && !to) return null
  return [col.key, { kind: 'dates', ...(from ? { from: from[1]! } : {}), ...(to ? { to: to[1]! } : {}) }]
}

const NEGATE = /\b(not|except|exclude|excluding|without|other than|isn't|aren't)\b/

/** Values the clause names, in one column. A value shared by two columns goes to the column the clause names, else the first. */
function valueFilter(clause: string, cols: readonly ColumnInput[], rows: readonly Row[]): { key: string; values: string[]; note?: string } | null {
  const named = findColumn(clause, cols)
  const found: { col: ColumnInput; value: string }[] = []
  for (const c of cols) {
    if (filterKind(c) !== 'values') continue
    for (const v of distinctValues(rows, c)) {
      if (v.length >= 2 && new RegExp('(^|[^a-z0-9])' + esc(v.toLowerCase()) + '($|[^a-z0-9])').test(clause)) found.push({ col: c, value: v })
    }
  }
  // Keep the longest match where one value holds another ("In progress" over "progress").
  const kept = found.filter((f) => !found.some((g) => g !== f && g.col === f.col && g.value.length > f.value.length && g.value.toLowerCase().includes(f.value.toLowerCase())))
  if (kept.length === 0) return null
  const owner = named && kept.some((f) => f.col === named) ? named : kept[0]!.col
  const values = [...new Set(kept.filter((f) => f.col === owner).map((f) => f.value))]
  const spread = new Set(kept.map((f) => f.col.key)).size > 1
  const chosen = NEGATE.test(clause) ? distinctValues(rows, owner).filter((v) => !values.includes(v)) : values
  return chosen.length > 0 ? { key: owner.key, values: chosen, ...(spread ? { note: 'Used the ' + owner.label + ' column.' } : {}) } : null
}

function columnsIn(text: string, cols: readonly ColumnInput[]): ColumnInput[] {
  const out: ColumnInput[] = []
  let rest = text.toLowerCase()
  for (const c of [...cols].sort((a, b) => b.label.length - a.label.length)) {
    const re = new RegExp('(^|[^a-z0-9])' + esc(c.label.toLowerCase()) + 's?($|[^a-z0-9])')
    if (re.test(rest)) { out.push(c); rest = rest.replace(re, ' ') }
  }
  return cols.filter((c) => out.includes(c))
}

/** Whether the text is nothing but these columns' names (and "columns"). */
function onlyColumns(text: string, found: readonly ColumnInput[]): boolean {
  let rest = text.toLowerCase()
  for (const c of [...found].sort((a, b) => b.label.length - a.label.length)) rest = rest.replace(new RegExp('(^|[^a-z0-9])' + esc(c.label.toLowerCase()) + 's?($|[^a-z0-9])'), ' ')
  return rest.replace(/\b(?:the|columns?)\b/g, '').trim() === ''
}

/** A name to keep the result under: ", save as West late items". Its case is kept; the rest of the text is returned without it. */
function takeName(text: string): { rest: string; name?: string } {
  const m = /(?:^|[\s,;]+)(?:and\s+)?(?:then\s+)?(?:save|keep)(?:\s+(?:it|this|that|the view|this view))?\s+(?:as|called|named)\s+["“]?(.+?)["”]?\s*$/i.exec(text)
  if (!m) return { rest: text }
  const name = m[1]!.trim().slice(0, NAME_MAX).trim()
  return { rest: text.slice(0, m.index), ...(name ? { name } : {}) }
}

function describeRange(f: ColumnFilter): string {
  if (f.kind !== 'range') return ''
  return f.min !== undefined && f.max !== undefined ? 'from ' + f.min + ' to ' + f.max : f.min !== undefined ? 'at least ' + f.min : 'at most ' + f.max
}

function describeDates(f: ColumnFilter): string {
  if (f.kind !== 'dates') return ''
  return f.from && f.to ? 'from ' + f.from + ' to ' + f.to : f.from ? 'on or after ' + f.from : 'on or before ' + f.to
}

/**
 * Reads what the person asked for. Clauses split at commas, semicolons, "then" and "and" (a column label or value that holds "and" stays whole). A clause that names nothing the table has
 * is returned in "unmatched" rather than guessed at; "late first" is not a sort, so it is unmatched too, with the plain way to ask.
 */
export function interpretTableRequest(raw: string, cols: readonly ColumnInput[], rows: readonly Row[]): Interpretation {
  const { rest, name } = takeName(raw.trim())
  // A thousands separator is not a clause break ("$1,000").
  let text = rest.toLowerCase().replace(/\s+/g, ' ').trim().replace(POLITE, '').replace(/(\d),(?=\d{3}\b)/g, '$1')
  // Keep "between A and B" and any label or value holding " and " in one piece.
  const holding = [...cols.map((c) => c.label.toLowerCase()), ...cols.flatMap((c) => (filterKind(c) === 'values' ? distinctValues(rows, c).map((v) => v.toLowerCase()) : []))].filter((p) => p.includes(' and '))
  for (const p of holding) text = text.replaceAll(p, p.replaceAll(' and ', ' ' + GLUE + ' '))
  text = text.replace(new RegExp('between\\s+(' + NUM + '|' + DAY + ')\\s+and\\s+', 'g'), (m) => m.replace(' and ', ' ' + GLUE + ' '))
  const clauses = text.split(/\s*[,;]\s*|\s+then\s+|\s+and\s+/).map((c) => c.replaceAll(GLUE, 'and').trim()).filter(Boolean)

  const change: TableChange = {}
  const lines: string[] = []
  const unmatched: string[] = []
  let filters: Record<string, ColumnFilter> = {}
  const sorts: Sort[] = []
  const label = (key: string) => cols.find((c) => c.key === key)?.label ?? key
  // "hide due and cost": a clause that is only column names carries on the hide or show before it.
  let carry: 'hide' | 'show' | null = null

  for (const clause of clauses) {
    const listed = carry ? columnsIn(clause, cols) : []
    if (carry && listed.length > 0 && onlyColumns(clause, listed)) {
      const keys = listed.map((c) => c.key)
      if (carry === 'hide') change.hide = [...(change.hide ?? []), ...keys]
      else change.show = [...(change.show ?? []), ...keys]
      lines.push((carry === 'hide' ? 'Hide ' : 'Show ') + listed.map((c) => c.label).join(', ') + '.')
      continue
    }
    carry = null
    const bare = clause.replace(/^(?:show|display|list|give|get)(?:\s+me)?\s+/, '').replace(/^(?:the|all the)\s+/, '')
    if (/^(?:clear|remove|reset|drop)\s+(?:all\s+|the\s+|my\s+)*(?:filters?|view|table)$/.test(clause)) { change.clearFilters = true; lines.push('Clear the filters.'); continue }
    if (/^(?:all|everything|all rows|every row)$/.test(bare) || /^(?:show|display)\s+(?:me\s+)?(?:all|everything)(?:\s+rows)?$/.test(clause)) { change.rows = null; lines.push('Show all rows.'); continue }
    const n = /^(?:(?:show|display|list|limit(?: to)?|first|top)\s+)+(?:the\s+)?(?:first\s+|top\s+)?(\d+)(?:\s+rows?)?$/.exec(clause)?.[1] ?? /^(\d+)\s+rows?$/.exec(clause)?.[1]
    if (n) {
      const count = Number(n)
      if (ROW_CHOICES.includes(count)) { change.rows = count; lines.push('Show the first ' + count + ' rows.') } else unmatched.push(clause + ' (a table shows 10, 25 or all rows)')
      continue
    }
    const hide = /^(?:hide|remove|drop)\s+(?:the\s+)?(.+?)(?:\s+columns?)?$/.exec(clause)
    if (hide) {
      const found = columnsIn(hide[1]!, cols)
      if (found.length) { change.hide = [...(change.hide ?? []), ...found.map((c) => c.key)]; lines.push('Hide ' + found.map((c) => c.label).join(', ') + '.'); carry = 'hide' } else unmatched.push(clause)
      continue
    }
    const unhide = /^(?:unhide|show|add|bring back)\s+(?:the\s+)?(.+?)\s+columns?$/.exec(clause) ?? /^unhide\s+(?:the\s+)?(.+)$/.exec(clause)
    if (unhide) {
      const found = columnsIn(unhide[1]!, cols)
      if (found.length) { change.show = [...(change.show ?? []), ...found.map((c) => c.key)]; lines.push('Show ' + found.map((c) => c.label).join(', ') + '.'); carry = 'show' } else unmatched.push(clause)
      continue
    }
    const asksSort = /^(?:sort|order|arrange|rank)\b/.test(clause) || /\b(?:highest|lowest|largest|smallest|biggest|newest|oldest|earliest|latest|descending|ascending)\b.*\bfirst\b|\b(?:high to low|low to high)\b/.test(clause)
    if (asksSort) {
      const s = sortFrom(clause, cols)
      if (s === 'none') unmatched.push(clause + ' (that column cannot be sorted)')
      else if (s && sorts.length < MAX_SORTS && !sorts.some((x) => x.key === s.key)) { sorts.push(s); lines.push('Sort by ' + label(s.key) + ', ' + (s.dir === 'desc' ? 'high to low' : 'low to high') + '.') } else unmatched.push(clause)
      continue
    }
    const num = numericFilter(clause, cols)
    if (num) { filters = { ...filters, [num[0]]: num[1] }; lines.push('Keep ' + label(num[0]) + ' ' + describeRange(num[1]) + '.'); continue }
    const dated = dateFilter(clause, cols)
    if (dated) { filters = { ...filters, [dated[0]]: dated[1] }; lines.push('Keep ' + label(dated[0]) + ' ' + describeDates(dated[1]) + '.'); continue }
    const value = valueFilter(clause, cols, rows)
    if (value && !/\bfirst\b/.test(clause)) {
      filters = { ...filters, [value.key]: { kind: 'values', values: value.values } }
      lines.push('Keep rows where ' + label(value.key) + ' is ' + value.values.join(' or ') + '.' + (value.note ? ' ' + value.note : ''))
      continue
    }
    unmatched.push(value ? clause + ' (I can keep only rows with a value, not put one first: try "only ' + value.values[0]!.toLowerCase() + '")' : clause)
  }
  if (sorts.length) change.sorts = sorts
  if (Object.keys(filters).length) change.filters = filters
  if (name) { change.name = name; lines.push('Keep it as the view “' + name + '”.') }
  return { change, lines, unmatched }
}

/**
 * The table with the change in place, read back through the same sanitiser a stored view goes through: a column the table lacks, a filter of the wrong kind or a value out of range drops out,
 * and at least one column always stays showing. The remembered flag, the layout order and the named views are untouched.
 */
export function applyChange(view: TableView, change: TableChange, cols: readonly ColumnInput[]): TableView {
  let filters: ColumnFilters = change.clearFilters ? {} : view.filters
  for (const [key, f] of Object.entries(change.filters ?? {})) filters = withColumnFilter(filters, key, f)
  const choices = sanitiseChoices({ sorts: change.sorts ?? view.sorts, filters, rows: change.rows === undefined ? view.rows : change.rows }, cols)
  const keys = new Set(cols.map((c) => c.key))
  const before = view.hidden.filter((k) => keys.has(k))
  const hidden = new Set(before)
  for (const k of change.hide ?? []) if (keys.has(k)) hidden.add(k)
  for (const k of change.show ?? []) hidden.delete(k)
  return { ...view, ...choices, hidden: hidden.size >= keys.size ? before : [...hidden] }
}

/** The change as the server's TABLE_VIEW proposal carries it: the table's own column keys, kinds that match each column, rows as 0, 10 or 25. */
export function toWireView(change: TableChange, cols: readonly ColumnInput[], keepAs?: string) {
  return {
    columns: cols.map((c) => ({ key: c.key, label: c.label, dataType: c.dataType as string })),
    ...(change.sorts?.length ? { sorts: change.sorts.map((s) => ({ key: s.key, dir: s.dir })) } : {}),
    ...(change.filters && Object.keys(change.filters).length
      ? {
          filters: Object.entries(change.filters).map(([key, f]) =>
            f.kind === 'values' ? { key, kind: 'VALUES' as const, values: f.values }
              : f.kind === 'range' ? { key, kind: 'RANGE' as const, ...(f.min !== undefined ? { min: f.min } : {}), ...(f.max !== undefined ? { max: f.max } : {}) }
                : { key, kind: 'DATES' as const, ...(f.from ? { from: f.from } : {}), ...(f.to ? { to: f.to } : {}) }),
        }
      : {}),
    ...(change.rows !== undefined ? { rows: (change.rows ?? 0) as 0 | 10 | 25 } : {}),
    ...(change.hide?.length ? { hidden: change.hide } : {}),
    ...(change.show?.length ? { shown: change.show } : {}),
    ...(change.clearFilters ? { clearFilters: true } : {}),
    ...(keepAs ? { name: keepAs } : {}),
  }
}

/** Whether the typed words are a request to arrange a table. Only the start of the sentence counts, so "how do I sort a table?" stays a question. */
export const TABLE_COMMAND = /^(?:sort|order|arrange|rank)\b|^(?:only|just)\s+\S|^(?:show|display|list)\s+(?:me\s+)?(?:only|just|all|the first|the top|first|top|\d+)\b|^(?:hide|unhide)\s+\S|^(?:clear|remove|reset)\s+(?:all\s+|the\s+|my\s+)*filters?\b|^filter\b|^limit\b/
