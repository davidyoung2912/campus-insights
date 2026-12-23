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
  CHECK: ['myc-failures', 'myc-noisy', 'myc-changed', 'myc-watch', 'winston-low', 'access-reviews', 'fresh-headroom', 'duty-gaps', 'duty-away', 'report-recipients', 'cover-hear', 'slack-failures', 'snapshot-compare', 'decision-follow', 'meeting-carried', 'pack-freshness', 'ack-chase', 'open-items', 'who-to-ask', 'row-history', 'changed-since', 'working', 'quote', 'close-check', 'gate-check', 'move-in', 'blast', 'bed-fill', 'penalty-exposure',
    'where-first', 'stay-overlap', 'slowest-check', 'no-show-window', 'topic-usual', 'who-fits', 'repeat-rate',
    'purchase-approval', 'duplicate-invoice', 'contingency-burn', 'draw-room',
    'diligence-ready', 'pass-margin', 'kit-shortfall',
    'vendor-quality', 'review-age', 'owner-load', 'freshness-next', 'recovery-order', 'kpi-trend', 'capacity-check', 'target-sanity', 'watch-distance', 'intensity-cut', 'repeat-units', 'patrol-short', 'relocation-room', 'sign-off-ready', 'sample-size', 'untested-plan', 'auto-threshold', 'auto-trigger', 'finding-distance', 'ds-tie-out', 'ds-small-groups',
    'absence-gap', 'commentary-missing', 'decision-votes', 'announcement-gap', 'incident-roles', 'notice-coverage', 'notice-plain', 'field-stale', 'field-repeats', 'place-quiet', 'answers-review', 'answers-gaps', 'actions-finish', 'action-worked', 'exception-repeats', 'exception-unowned'],
  DRAFT: ['meeting-timer', 'meeting-preread', 'weekly-note', 'since-changes', 'record-brief', 'row-brief', 'chase-list', 'sort-day', 'draft-message', 'question-owner', 'one-pager', 'brief', 'notes', 'variance-note', 'visit', 'vendor-sheet', 'payment-plan',
    'review-queue', 'lost-reasons', 'stay-quote', 'document-request', 'response-skeleton', 'event-cover', 'fee-disclosure', 'gap-months', 'statement-preview', 'work-plan', 'cover-message', 'warranty-sheet', 'network-notice', 'month-brief', 'noi-branch',
    'turn-calls', 'agreement-brief', 'dpi-trend', 'ds-method', 'ds-arrangement', 'ds-pivot', 'finding-days', 'value-quarter',
    'week-plan', 'overdue-chase', 'status-draft', 'case-summary', 'rollout-chase', 'commentary-facts', 'decision-minute', 'announcement-questions', 'incident-handover', 'day-carry', 'day-brief', 'place-brief', 'thread-action', 'ahead-knockon'],
  DATES: ['myc-backlog', 'myc-digest', 'access-delegations', 'cert-runway', 'report-next', 'slack-shares', 'record-clock', 'dates', 'deadlines', 'deposit-clock', 'licence-runway', 'opening-slip', 'offer-ladder', 'spare-slots', 'accommodation-clock', 'followup-week', 'filing-countdown', 'loan-ladder', 'notice-stake', 'critical-float', 'door-ageing', 'drill-calendar', 'record-expiry', 'plan-runway', 'schedule-slip', 'asof-change', 'date-move', 'case-stages', 'cycle-backplan', 'exception-waiting', 'announcement-lead', 'incident-clock', 'ahead-crunch', 'ahead-workdays', 'share-reply-clock', 'approvals-order', 'pm-catch-up', 'send-date', 'concession-burn', 'delivery-needed'],
}

export const categoryOf = (code: string): ToolCategory =>
  (Object.keys(CATEGORISED) as (keyof typeof CATEGORISED)[]).find((k) => CATEGORISED[k].includes(code)) ?? 'CALCULATE'
