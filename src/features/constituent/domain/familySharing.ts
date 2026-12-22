import type { FamilyScopeData } from '../../../shared/api/types'
import { formatDay } from './day'
import { FAMILY_PERSONA_TABS } from './familyPersonas'

/** The supporter's and delegate's Access pages (FAM6): which catalogue pages draw real data, and their words. Framework-free. */

export type SharingView = 'invitation' | 'scope' | 'end' | 'scope-and-end'

const VIEWS: Readonly<Record<string, SharingView>> = { 'FA01-01': 'invitation', 'FA01-09': 'scope', 'FA01-12': 'end', 'FA04-01': 'invitation', 'FA04-11': 'scope-and-end' }

const PAGES = FAMILY_PERSONA_TABS.flatMap((t) => t.pages.flatMap((p) => (VIEWS[p.source] ? [{ key: p.key, path: `family/${t.key}/${p.key}`, view: VIEWS[p.source]! }] : [])))

export const SHARING_LIVE_PAGES: readonly string[] = PAGES.map((p) => p.path)

export const sharingViewOf = (page: string): SharingView | undefined => PAGES.find((p) => p.key === page)?.view

export function accessEndsText(d: Pick<FamilyScopeData, 'lastDay' | 'endsAtMoveIn'>): string {
  if (d.endsAtMoveIn) return 'It ends after the resident’s move-in day.'
  return d.lastDay ? `Your last day of access is ${formatDay(d.lastDay)}.` : 'It lasts until the resident stops it.'
}
