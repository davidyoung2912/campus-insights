import type { FamilySupportTaskData } from '../../../shared/api/types'
import { formatDay } from './day'
import { FAMILY_PERSONA_TABS } from './familyPersonas'

/** The family supporter's pages (FAM7): which catalogue pages draw real data, the public guides and the words. Framework-free. */

export type SupporterView = 'progress' | 'arrival' | 'reminders' | 'notices' | 'guides' | 'preferences' | 'help' | 'checklist' | 'answers'

const VIEWS: Readonly<Record<string, SupporterView>> = {
  'FA01-02': 'progress', 'FA01-03': 'arrival', 'FA01-04': 'reminders', 'FA01-05': 'notices', 'FA01-06': 'guides',
  'FA01-07': 'preferences', 'FA01-08': 'help', 'FA01-10': 'checklist', 'FA01-11': 'answers',
}

const PAGES = FAMILY_PERSONA_TABS.flatMap((t) => t.pages.flatMap((p) => (VIEWS[p.source] ? [{ key: p.key, path: `family/${t.key}/${p.key}`, view: VIEWS[p.source]! }] : [])))

export const SUPPORTER_LIVE_PAGES: readonly string[] = PAGES.map((p) => p.path)

export const supporterViewOf = (page: string): SupporterView | undefined => PAGES.find((p) => p.key === page)?.view

/** Public guidance for anyone helping with a move. It names no resident and no real company. */
export const PUBLIC_GUIDES: readonly { title: string; points: readonly string[] }[] = [
  { title: 'Packing for a move-in', points: ['Label boxes with the room they go to, not with personal details.', 'Ask the resident what the room already has before buying furniture.', 'Leave candles, extra heaters and anything with an open flame at home.'] },
  { title: 'Move-in day', points: ['Check the arrival, parking and unloading notices the day before.', 'Bring photo identification in case the front desk asks for it.', 'Unload first, then move the car to longer-stay parking.'] },
  { title: 'Common questions', points: ['Keys and lease paperwork are handled by the resident, not by family.', 'Questions about charges or repairs go to the resident or their guarantor.', 'If something is urgent and a person is in danger, call the emergency services.'] },
]

export function taskStateText(t: Pick<FamilySupportTaskData, 'state' | 'dueDate'>): string {
  if (t.state === 'DONE') return 'Done'
  if (t.state === 'OVERDUE') return `Overdue, was due ${formatDay(t.dueDate)}`
  return t.state === 'DUE_SOON' ? `Due soon, ${formatDay(t.dueDate)}` : `Due ${formatDay(t.dueDate)}`
}

export const taskTone = (state: string) => (state === 'DONE' ? 'good' : state === 'OVERDUE' ? 'bad' : state === 'DUE_SOON' ? 'watch' : 'neutral')

/** The reminders page lists what still needs doing. */
export const openTasks = <T extends { state: string }>(tasks: readonly T[]) => tasks.filter((t) => t.state !== 'DONE')

export const appointmentText = (date: string, startMinute: number) =>
  `${formatDay(date)} at ${String(Math.floor(startMinute / 60)).padStart(2, '0')}:${String(startMinute % 60).padStart(2, '0')}`

export const MESSAGE_MIN = 10
export const MESSAGE_MAX = 300
