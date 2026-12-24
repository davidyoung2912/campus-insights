import { deviceStore, type DeviceStore } from '../../../shared/data/deviceStorage'

/** The cards the rail can show (docs/workspace-cards-plan.md). At a Glance is the real one; the others are static mocks. */
export const RAIL_CARDS = [
  { id: 'glance', name: 'At a Glance', question: 'Where have I been?', group: 'Catch up' },
  { id: 'changed', name: 'Recently Changed', question: 'What has happened since?', group: 'Catch up' },
  { id: 'scope', name: 'Active Scope', question: 'What am I looking at?', group: 'This view' },
  { id: 'freshness', name: 'Data Freshness', question: 'How current is it?', group: 'This view' },
  { id: 'tray', name: 'Comparison Tray', question: 'What am I weighing up?', group: 'This view' },
  { id: 'focus', name: 'My Focus', question: 'What should I do now?', group: 'My work' },
  { id: 'notes', name: 'Quick Notes', question: 'What did I want to remember?', group: 'My work' },
  { id: 'progress', name: 'Workflow Progress', question: 'How far along is it?', group: 'My work' },
  { id: 'sync', name: 'Save & Sync', question: 'Is my work safe?', group: 'My work' },
  { id: 'live', name: 'Live Activity', question: 'What is happening now?', group: 'Right now' },
  { id: 'people', name: 'People Here', question: 'Who else is here?', group: 'Right now' },
] as const

/** The headings the picker lists the cards under, in order. */
export const RAIL_GROUPS = [...new Set(RAIL_CARDS.map((c) => c.group))]

export type RailCardId = (typeof RAIL_CARDS)[number]['id']

const CARD_KEY = 'ci.rail.card'

export function readRailCard(store: DeviceStore | null = deviceStore()): RailCardId {
  try {
    const kept = store?.getItem(CARD_KEY)
    return RAIL_CARDS.find((c) => c.id === kept)?.id ?? 'glance'
  } catch {
    return 'glance'
  }
}

export function keepRailCard(card: RailCardId, store: DeviceStore | null = deviceStore()): void {
  try {
    store?.setItem(CARD_KEY, card)
  } catch { /* a blocked or full store just means At a Glance next time */ }
}
