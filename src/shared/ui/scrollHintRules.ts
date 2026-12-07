/**
 * The rule behind the scroll hints, framework-free so it can be tested: given how far a surface has scrolled, which of the up arrow, the down arrow and
 * the Top button should show. A surface that fits on screen shows nothing.
 */
export interface ScrollState { scrollTop: number; clientHeight: number; scrollHeight: number }
export interface Hints { up: boolean; down: boolean; top: boolean }

/** Slack so a rounding error or a few pixels of overflow never raises an arrow. */
export const SLACK = 12
/** How far down a page has to be before the Top button is worth showing: roughly half a screen. */
export const TOP_AFTER = 320

export const NO_HINTS: Hints = { up: false, down: false, top: false }

export function hintsFor(s: ScrollState): Hints {
  const room = s.scrollHeight - s.clientHeight
  if (room <= SLACK) return NO_HINTS
  return { up: s.scrollTop > SLACK, down: s.scrollTop + s.clientHeight < s.scrollHeight - SLACK, top: s.scrollTop > TOP_AFTER }
}
