/** Page-level highlighting shared by the charts on one page: point at a category in one chart and the same category lights up in the others. Pure state; no drawing. */
import { tickName } from './chart'

export interface ChartLink { label: string | null; pinned: boolean }
export const NO_LINK: ChartLink = { label: null, pinned: false }

export type LinkAction =
  | { type: 'hover'; label: string | null }
  | { type: 'pin'; label: string }
  | { type: 'clear' }

/** The text categories are matched on: case-insensitive, and a long label such as "Lease Offered: 290 completed" matches on the name before the colon. */
export const linkKey = (label: string): string => tickName(label).trim().toLowerCase()

export const sameLabel = (a: string | null | undefined, b: string | null | undefined): boolean => !!a && !!b && linkKey(a) === linkKey(b)

/** Hover previews and never overrides a pinned label; pinning the pinned label again unpins; clear always resets. */
export function reduceLink(state: ChartLink, action: LinkAction): ChartLink {
  switch (action.type) {
    case 'hover': return state.pinned ? state : action.label === null ? NO_LINK : state.label === action.label ? state : { label: action.label, pinned: false }
    case 'pin': return state.pinned && sameLabel(state.label, action.label) ? NO_LINK : { label: action.label, pinned: true }
    case 'clear': return NO_LINK
  }
}

/** Index of the label that matches the link, or null when nothing is linked or no label matches. */
export function linkedIndex(link: ChartLink, labels: readonly string[]): number | null {
  if (!link.label) return null
  const i = labels.findIndex((l) => sameLabel(l, link.label))
  return i < 0 ? null : i
}
