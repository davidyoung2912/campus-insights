import type { ProductId } from '../../../../shared/product/product'
import { NEXT_PLANS } from '../../constituent/domain/next'
import { CONCEPTS, type Build } from '../../domain/next'

/**
 * What each app has still ahead, in summary: the unbuilt items of its own What's Next page, by name, so the Apps page and that page cannot disagree. Campus Insights groups them by
 * concept and the other apps by horizon. Kept out of `content.ts`, which the menu bar loads.
 */
export interface AheadItem { title: string; status: Build }
export interface Ahead { title: string; items: readonly AheadItem[] }

const groups = (list: readonly { title: string; items: readonly { title: string; status: Build }[] }[]): Ahead[] =>
  list
    .map((g) => ({ title: g.title, items: g.items.filter((i) => i.status !== 'Built').map((i) => ({ title: i.title, status: i.status })) }))
    .filter((g) => g.items.length > 0)

export const stillAhead = (id: ProductId): readonly Ahead[] =>
  id === 'insights' ? groups(CONCEPTS.map((c) => ({ title: c.name, items: c.capabilities }))) : groups(NEXT_PLANS[id].horizons)
