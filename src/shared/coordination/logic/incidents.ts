/** Words for incidents and resident notices (collaboration C6). Framework-free. */
export const incidentState = (state: string): string => (state === 'OPEN' ? 'Open' : state === 'STOOD_DOWN' ? 'Stood down, review due' : 'Closed')

export const severityTone = (severity: string): 'bad' | 'watch' | 'info' => (severity === 'CRITICAL' ? 'bad' : severity === 'SERIOUS' ? 'watch' : 'info')

export const noticeState = (state: string): string =>
  state === 'PENDING' ? 'Waiting for approval' : state === 'PUBLISHED' ? 'Published' : state === 'RETURNED' ? 'Returned' : 'Withdrawn'

export const NOTICE_AUDIENCES = [
  { value: 'PROPERTY', label: 'The whole property' }, { value: 'BUILDING', label: 'One building' }, { value: 'UNIT', label: 'One unit' }, { value: 'PHASE', label: 'One lease phase' },
] as const

export const LEASE_PHASES = [
  { value: 'PRE_ARRIVAL', label: 'Before arrival' }, { value: 'MOVE_IN', label: 'Moving in' }, { value: 'DAILY', label: 'Daily living' },
  { value: 'COMMUNITY', label: 'Community' }, { value: 'RENEWAL', label: 'Renewal' }, { value: 'MOVE_OUT', label: 'Moving out' },
] as const

export const RECORDED_NOT_SENT = 'Residents see this in Campus Living. Email, text and push are recorded, not sent.'

/** A multi-line box becomes a list: one item to a line, blanks dropped. */
export const lines = (text: string): string[] => text.split('\n').map((l) => l.trim()).filter(Boolean)
