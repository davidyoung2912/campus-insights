/**
 * The fixed questions behind the "Ask Winston" buttons (Winston everywhere, section 2). They are product text plus a card's own title and registry code, never a record's free text, and
 * each is one the plain mode can serve.
 */
const CODE = /^[A-Z]{3}-\d{3}$/

export const definitionQuestion = (title: string, code: string): string | null => (CODE.test(code) ? `What does ${title} (${code}) mean?` : null)

export const EXCEPTIONS_QUESTION = 'Summarise my open exceptions'
export const ACTIONS_QUESTION = 'What actions are overdue?'

/** The question for a ranking row, by where the row leads. Null for a row that is not a property. */
export function rowQuestion(route: string): string | null {
  if (route.startsWith('/finance/properties/')) return 'Why is NOI off?'
  if (route.startsWith('/performance/properties/')) return 'Why did leased occupancy change in the last 30 days?'
  return null
}
