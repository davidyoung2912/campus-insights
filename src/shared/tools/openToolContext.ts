import { createContext } from 'react'

/** Opens the tool drawer on one tool. Null outside the app frame. */
export const OpenToolContext = createContext<((code: string) => void) | null>(null)

export interface RightSlot {
  /** Tools or Winston holds the right-hand side, so a page's own side panel steps aside. */
  taken: boolean
  /** The page wants the right-hand side for its own panel. */
  release: () => void
  /** Opens the drawer on its list, where the tools for the selected row come first. */
  openTools: () => void
}

/** The app frame's one right-hand slot, as a page with a side panel of its own sees it. Null outside the frame. */
export const RightSlotContext = createContext<RightSlot | null>(null)
