/**
 * Named views of a table: save what is on screen under a name, use it again, choose one to open first, delete it. Pure; display state only.
 * A named view holds the table's own column keys, sorts, filters and rows shown, and goes through `sanitiseView` when read back, so nothing stored can name a column or value the table does not have.
 */
import { cleanViewName, MAX_NAMED, type NamedView, type TableView } from './tableFilters'

export interface NamedResult { view: TableView; problem: string | null }

const same = (a: string, b: string) => a.toLowerCase() === b.toLowerCase()

/** The table's present choices as a named view. */
export const asNamed = (name: string, v: TableView): NamedView => ({ name, order: [...v.order], hidden: [...v.hidden], sorts: v.sorts.map((s) => ({ ...s })), filters: { ...v.filters }, rows: v.rows })

/** Saves the present choices under a name. The same name (any capitals) is replaced; a sixth name is refused. */
export function saveNamed(v: TableView, rawName: string): NamedResult {
  const name = cleanViewName(rawName)
  if (!name) return { view: v, problem: 'Give the view a name.' }
  const at = v.named.findIndex((n) => same(n.name, name))
  if (at < 0 && v.named.length >= MAX_NAMED) return { view: v, problem: `A table keeps at most ${MAX_NAMED} named views. Delete one first.` }
  const made = asNamed(at >= 0 ? (v.named[at] as NamedView).name : name, v)
  const named = at >= 0 ? v.named.map((n, i) => (i === at ? made : n)) : [...v.named, made]
  return { view: { ...v, named }, problem: null }
}

/** Takes a named view off; if it was the opening view, nothing opens first any more. */
export const removeNamed = (v: TableView, name: string): TableView => ({ ...v, named: v.named.filter((n) => !same(n.name, name)), opening: v.opening && same(v.opening, name) ? null : v.opening })

/** Marks a named view to open first (or, with null, none). A name the table does not hold changes nothing. */
export const setOpening = (v: TableView, name: string | null): TableView => (name === null ? { ...v, opening: null } : v.named.some((n) => same(n.name, name)) ? { ...v, opening: name } : v)

/** The table with a named view's columns, sorts, filters and rows in place. Its remembered flag and the other named views stay as they are. */
export function applyNamed(v: TableView, name: string): TableView {
  const n = v.named.find((x) => same(x.name, name))
  return n ? { ...v, order: [...n.order], hidden: [...n.hidden], sorts: n.sorts.map((s) => ({ ...s })), filters: { ...n.filters }, rows: n.rows } : v
}
