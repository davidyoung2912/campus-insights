/**
 * What a tool does, for the drawer's chips and its search. A tool not named here calculates, which most do; the gate (gates/tools.test.ts) holds every name here to a real tool.
 * Framework-free.
 */
export type ToolCategory = 'CALCULATE' | 'CHECK' | 'DRAFT' | 'DATES'

export const CATEGORY_LABELS: Readonly<Record<ToolCategory, string>> = { CALCULATE: 'Calculate', CHECK: 'Check', DRAFT: 'Draft', DATES: 'Dates' }

/** Words a person might type to find a tool of each kind. */
export const TOOL_KIND_WORDS: Readonly<Record<ToolCategory, string>> = {
  CALCULATE: 'calculate work out sum what-if',
  CHECK: 'check review verify readiness',
  DRAFT: 'draft write copy text note message',
  DATES: 'dates deadline due days schedule',
}

export const CATEGORISED: Readonly<Record<Exclude<ToolCategory, 'CALCULATE'>, readonly string[]>> = {
  CHECK: ['working', 'quote', 'close-check', 'gate-check', 'move-in', 'blast', 'bed-fill', 'penalty-exposure'],
  DRAFT: ['brief', 'notes', 'variance-note', 'visit', 'vendor-sheet', 'payment-plan'],
  DATES: ['dates', 'deadlines', 'deposit-clock', 'licence-runway', 'opening-slip'],
}

export const categoryOf = (code: string): ToolCategory =>
  (Object.keys(CATEGORISED) as (keyof typeof CATEGORISED)[]).find((k) => CATEGORISED[k].includes(code)) ?? 'CALCULATE'
