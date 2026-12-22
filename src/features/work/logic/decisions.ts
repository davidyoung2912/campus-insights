import type { DecisionAskSummary } from '../../../shared/api/types'

/** Wording and field rules for decision requests (collaboration C8). The server decides what is allowed. */
export const STATUS_LABEL: Record<string, string> = { OPEN: 'Waiting for a decision', RETURNED: 'Returned with a question', DECIDED: 'Decided', WITHDRAWN: 'Withdrawn' }
export const PART_LABEL: Record<string, string> = { DECIDER: 'You decide', REQUESTER: 'You asked', CONSULTED: 'Your view is asked', VOTER: 'You vote', COVER: 'You are covering' }
export const RESPONSE_LABEL: Record<string, string> = { AGREE: 'Agrees', DISAGREE: 'Disagrees', NO_VIEW: 'No view', VOTE: 'Voted', ABSTAIN: 'Abstained' }
export const OUTCOMES = [
  { value: 'AS_EXPECTED', label: 'It did what was expected' },
  { value: 'PARTLY', label: 'Partly' },
  { value: 'NOT', label: 'It did not' },
  { value: 'TOO_EARLY', label: 'Too early to say' },
] as const
export const HISTORY_LABEL: Record<string, string> = { ASKED: 'asked', RETURNED: 'returned it with a question', ANSWERED: 'answered', DECIDED: 'decided', WITHDRAWN: 'withdrew it', REVIEWED: 'reviewed the outcome' }
export const MAX_OPTIONS = 5

export const statusBadge = (status: string, late: boolean): string => (late ? 'badge--warn' : status === 'DECIDED' ? 'badge--good' : 'badge--info')

/** Requests that need this person first, then the rest in the order given. */
export const needsMeFirst = (items: readonly DecisionAskSummary[]): DecisionAskSummary[] => [...items.filter((i) => i.needsMe), ...items.filter((i) => !i.needsMe)]

/** The options typed one per line, without blank lines. */
export const optionLines = (text: string): string[] => text.split('\n').map((l) => l.trim()).filter((l) => l !== '')
