import type { CommSettings, CommSettingsRequest, DeliveryActivity } from '../../../shared/api/types'

/** Notice choices, and delivery lines: framework-free. */
export const ALL_KINDS = '*'
export const EMAIL = 'EMAIL'
export const SLACK = 'SLACK'

/** The kinds that can come as a Slack direct message; the server's `SlackRules.DirectEvents`. */
export const DIRECT_KINDS: readonly string[] = ['ACTION_ASSIGNED', 'ACTION_HANDOFF', 'ACTION_REQUEST', 'THREAD_QUESTION', 'DUTY_HANDOFF', 'CASE_LEAD_OFFER', 'EXCEPTION_OWNER']

export const MODE_CHOICES: readonly { value: string; label: string }[] = [
  { value: 'NOW', label: 'As it happens' },
  { value: 'DAILY', label: 'Daily summary' },
  { value: 'OFF', label: 'Off' },
]

/** The chosen mode by kind, for one channel. A kind with no choice follows the one for everything: until chosen, email is off and Slack is as it happens. */
export const modesOf = (settings: CommSettings, channel: string = EMAIL): Record<string, string> =>
  Object.fromEntries(settings.preferences.filter((p) => p.channelCode === channel).map((p) => [p.kindCode, p.modeCode]))

export const minutesToTime = (minutes: number | null | undefined): string =>
  minutes == null ? '' : `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`

export const timeToMinutes = (time: string): number | null => {
  const m = /^([01]\d|2[0-3]):([0-5]\d)$/.exec(time)
  return m ? Number(m[1]) * 60 + Number(m[2]) : null
}

/** The whole choice set is saved at once: an empty mode leaves that kind without a choice. */
export function settingsRequest(modes: Readonly<Record<string, string>>, start: string, end: string, slackModes: Readonly<Record<string, string>> = {}): CommSettingsRequest {
  const of = (channelCode: string, chosen: Readonly<Record<string, string>>) =>
    Object.entries(chosen).filter(([, mode]) => mode !== '').map(([kindCode, modeCode]) => ({ kindCode, channelCode, modeCode }))
  return {
    preferences: [...of(EMAIL, modes), ...of(SLACK, slackModes)],
    quietStartMinute: timeToMinutes(start),
    quietEndMinute: timeToMinutes(end),
  }
}

const MUTE_ROUTES: Readonly<Record<string, (id: string) => string>> = {
  ACTION: (id) => `/work/actions/${id}`,
  EXCEPTION: (id) => `/work/exceptions/${id}`,
  FINDING: (id) => `/findings/${id}`,
  PROPERTY: (id) => `/portfolio/properties/${id}`,
}
export const muteRoute = (subjectType: string, id: string): string | null => MUTE_ROUTES[subjectType]?.(id) ?? null

const words = (code: string) => { const t = code.toLowerCase().replace(/_/g, ' '); return t.charAt(0).toUpperCase() + t.slice(1) }
const CHANNELS: Readonly<Record<string, string>> = { IN_APP: 'In the app', EMAIL: 'Email', SMS: 'Text message', PUSH: 'Push', SLACK: 'Slack' }

/** One delivery as a line. A simulated channel always says so: nothing leaves the app. */
export const deliveryText = (d: DeliveryActivity): string =>
  `${CHANNELS[d.channelCode] ?? words(d.channelCode)}: ${words(d.outcomeCode).toLowerCase()}${d.simulated ? ' (simulated, not sent)' : ''}${d.reasonCode === 'COVER' ? ', as cover' : ''}`
