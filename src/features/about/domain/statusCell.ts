/** Which table cells are drawn as a status label: framework-free, so it is tested apart from the tables. */
export const STATUS_HEADS: ReadonlySet<string> = new Set(['Status', 'Today', 'Checked', 'Next steps', 'Outcome check', 'Does it reach the model?'])

export const STATUS_WORDS = [
  'Built', 'Partly built', 'Proposed', 'Not planned', 'Not built', 'PARTLY', 'OPEN', 'N/A', 'One by one', 'By phase', 'Not checked',
  'Yes', 'Yes, for that request', 'Marks only', 'No', 'Not until approved in writing',
] as const

export type StatusWord = (typeof STATUS_WORDS)[number]

const isWord = (value: string): value is StatusWord => (STATUS_WORDS as readonly string[]).includes(value)

/** The label a cell starts with and any explanation after its colon, or null for a cell that is ordinary words. */
export function statusCell(head: string, value: string): { word: StatusWord; rest: string } | null {
  if (!STATUS_HEADS.has(head)) return null
  if (isWord(value)) return { word: value, rest: '' }
  const at = value.indexOf(': ')
  const word = at < 0 ? '' : value.slice(0, at)
  const rest = value.slice(at + 2)
  return isWord(word) ? { word, rest: rest.charAt(0).toUpperCase() + rest.slice(1) } : null
}
