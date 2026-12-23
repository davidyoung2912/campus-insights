import { cellText, type ColumnInput, type Row } from '../../../shared/widgets/logic/table'

/** A note to start from for one row of a review: what the row says and what can be done. It claims no cause and promises nothing; the person edits it. */
export function rowDraft(listTitle: string, columns: readonly ColumnInput[], cells: Row, actions: readonly { label: string }[]): string {
  const [first, ...rest] = columns
  if (!first) return ''
  const figures = rest.filter((c) => cells[c.key] != null && cells[c.key] !== '').map((c) => `${c.label}: ${cellText(c, cells)}`)
  const next = actions.length > 0 ? ` Next step to decide: ${actions.map((a) => a.label.toLowerCase()).join(' or ')}.` : ''
  return `${listTitle}, ${cellText(first, cells)}. ${figures.join('; ')}.${next}`
}
