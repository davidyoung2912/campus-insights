/** Choosing a mark and moving between marks. Pure, so keyboard order is tested without a browser. */

export interface Selection {
  chosen: string | null
  /** Up to two marks pinned side by side. No difference between them is ever worked out. */
  pinned: readonly string[]
}

export const NOTHING: Selection = { chosen: null, pinned: [] }

export const choose = (s: Selection, id: string | null): Selection => ({ ...s, chosen: id })

export function togglePin(s: Selection, id: string): Selection {
  return { ...s, pinned: s.pinned.includes(id) ? s.pinned.filter((p) => p !== id) : [...s.pinned, id].slice(-2) }
}

/** The index to focus after a key, or null when the key does not move. Arrows step and stop at the ends; Home and End jump. */
export function nextIndex(key: string, index: number, count: number): number | null {
  if (count === 0) return null
  if (key === 'ArrowRight' || key === 'ArrowDown') return Math.min(count - 1, index + 1)
  if (key === 'ArrowLeft' || key === 'ArrowUp') return Math.max(0, index - 1)
  if (key === 'Home') return 0
  if (key === 'End') return count - 1
  return null
}

/** Linked highlighting: the key two pictures on a page share for the same item. */
export const linkKey = (m: { id: string; row?: string }): string => m.row ?? m.id
