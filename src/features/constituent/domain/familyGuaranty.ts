import { formatDay } from './day'

/** The guarantor's record, history and help pages (FAM9): which page draws what, and plain words. Framework-free. */

export type GuarantyView = 'record' | 'changes' | 'history' | 'help'

const VIEWS: Readonly<Record<string, GuarantyView>> = {
  obligation: 'record',
  'obligation-changes': 'changes',
  'access-history': 'history',
  'guaranty-help': 'help',
}

export const GUARANTY_LIVE_PAGES: readonly string[] = Object.keys(VIEWS).map((k) => `family/documents/${k}`)

export const guarantyViewOf = (page: string): GuarantyView | undefined => VIEWS[page]

export const matchTone = (match: string) => (match === 'MATCHED' ? 'good' : match === 'REVIEW' ? 'warn' : 'neutral')

export const matchLabel = (match: string) => (match === 'MATCHED' ? 'Matched' : match === 'REVIEW' ? 'Under review' : 'Not matched')

export const stateTone = (state: string) => (state === 'ACTIVE' ? 'good' : state === 'ENDED' ? 'bad' : 'neutral')

export const limitText = (limit: number | null | undefined) => (limit == null ? 'No stated limit' : `$${limit.toLocaleString('en-US')}`)

export const periodText = (from: string, to: string) => `${formatDay(from)} to ${formatDay(to)}`
