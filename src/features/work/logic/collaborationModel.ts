import type { ActionActivityData, MeasurePoint } from '../../../shared/api/types'
import { formatDate, formatValue } from '../../../shared/widgets/logic/format'

export const ACTION_KINDS: readonly { value: string; label: string }[] = [
  { value: 'GENERAL', label: 'General' }, { value: 'COLLECTIONS', label: 'Collections' }, { value: 'TURN', label: 'Unit turn' }, { value: 'PRICING', label: 'Pricing' },
  { value: 'MAINTENANCE', label: 'Maintenance' }, { value: 'VENDOR', label: 'Vendor' }, { value: 'DATA', label: 'Data' },
]

export const ESCALATION_REASONS: readonly { value: string; label: string }[] = [
  { value: 'OVERDUE', label: 'It is overdue' }, { value: 'BLOCKED', label: 'It is blocked' }, { value: 'NEEDS_DECISION', label: 'It needs a decision' }, { value: 'AT_RISK', label: 'It is at risk' },
]

const ACTIVITY: Record<string, string> = {
  STATUS: 'changed the status', ASSIGNED: 'changed the owner', KIND_SET: 'set the kind', PARTICIPANT_ADDED: 'added someone', PARTICIPANT_REMOVED: 'removed someone',
  MEASURE_SET: 'chose a measure', ACTION_HANDOFF: 'offered a hand-off', HANDOFF_ACCEPTED: 'accepted the hand-off', HANDOFF_RETURNED: 'returned the hand-off',
  ACTION_REQUEST: 'asked a question', ACTION_ANSWERED: 'answered a question', TEAM_SET: 'put it in a team queue', CLAIMED: 'took it',
  CHECKLIST_ADDED: 'added a step', CHECKLIST_DONE: 'ticked a step', CHECKLIST_REOPENED: 'reopened a step', ESCALATED: 'escalated', MENTIONED: 'mentioned someone',
}

export const activityLine = (a: ActionActivityData): string => `${a.byName} ${ACTIVITY[a.activityCode] ?? a.activityCode.toLowerCase().replace(/_/g, ' ')}${a.detail ? `: ${a.detail}` : ''}`

export const MEASURES: readonly { value: string; label: string }[] = [
  { value: 'LEASED_OCCUPANCY', label: 'Leased occupancy' }, { value: 'PHYSICAL_OCCUPANCY', label: 'Physical occupancy' },
  { value: 'RESIDENT_PAST_DUE', label: 'Resident balances past due' }, { value: 'OPEN_WORK_ORDERS', label: 'Open work orders' },
]

export const TEAMS: readonly { value: string; label: string }[] = [
  { value: 'PROPERTY_MANAGER', label: 'Property managers' }, { value: 'REGIONAL_MANAGER', label: 'Regional managers' }, { value: 'LEASING_MANAGER', label: 'Leasing' },
  { value: 'FACILITIES', label: 'Facilities' }, { value: 'FINANCE', label: 'Finance' },
]
export const teamLabel = (code: string): string => TEAMS.find((t) => t.value === code)?.label ?? code

/** A measured point in words. A day that has not arrived and a day with nothing to measure say so, and neither reads as zero. */
export const measureText = (point: MeasurePoint | null | undefined, unit: string): string =>
  point ? `${formatValue(point.value, unit)} on ${formatDate(point.date)}` : 'Not due yet'
