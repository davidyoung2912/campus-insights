/** What a data status or certification means to the reader. The labels match the Help sheet legend. */

export type DataStatus = 'CURRENT' | 'STALE' | 'PARTIAL' | 'UNCERTIFIED' | 'UNAVAILABLE' | 'ILLUSTRATIVE'
export type Certification = 'CERTIFIED' | 'PROVISIONAL' | 'ILLUSTRATIVE' | 'UNCERTIFIED'
export type BadgeTone = 'good' | 'info' | 'watch' | 'bad' | 'neutral'
export type TrustIcon = 'check' | 'info' | 'warning' | 'alert'

export interface Trust {
  label: string
  tone: BadgeTone
  icon: TrustIcon
  /** One sentence for the popover or tooltip. */
  explain: string
  /** Higher is worse; the badge for a group of values shows the worst. */
  rank: number
}

const STATUS: Readonly<Record<DataStatus, Trust>> = {
  CURRENT: { label: 'Current', tone: 'good', icon: 'check', explain: 'Refreshed on schedule.', rank: 0 },
  ILLUSTRATIVE: { label: 'Illustrative demo data', tone: 'info', icon: 'info', explain: 'Every figure is synthetic. It does not describe a real company.', rank: 1 },
  UNCERTIFIED: { label: 'Not certified', tone: 'neutral', icon: 'info', explain: 'Not yet reviewed by the data owner. Treat as provisional.', rank: 2 },
  STALE: { label: 'Stale', tone: 'watch', icon: 'warning', explain: 'Older than expected. Check the as-of time before relying on it.', rank: 3 },
  PARTIAL: { label: 'Partial', tone: 'watch', icon: 'warning', explain: 'Some sources are missing, so totals may be low and some comparisons are switched off.', rank: 4 },
  UNAVAILABLE: { label: 'Unavailable', tone: 'bad', icon: 'alert', explain: 'No value can be worked out. It is never shown as zero.', rank: 5 },
}

const CERT: Readonly<Record<Certification, DataStatus>> = {
  CERTIFIED: 'CURRENT',
  PROVISIONAL: 'UNCERTIFIED',
  UNCERTIFIED: 'UNCERTIFIED',
  ILLUSTRATIVE: 'ILLUSTRATIVE',
}

/** Anything the server sends that this build does not know is treated as Not certified: shown, labelled, never trusted silently. */
export function trustFor(status?: string): Trust {
  return STATUS[status as DataStatus] ?? STATUS.UNCERTIFIED
}

export const trustForCertification = (c?: string): Trust => trustFor(CERT[c as Certification])

/** The worst of several statuses, for a card or page that mixes them. */
export function worstTrust(statuses: readonly (string | undefined)[]): Trust {
  return statuses.map(trustFor).reduce((a, b) => (b.rank > a.rank ? b : a), STATUS.CURRENT)
}
