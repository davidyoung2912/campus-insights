/** How long the full-screen startup splash stays up at least, so a fast start never shows a flash of it. */
export const MIN_LOADING_MS = 500

/** How long a loading card inside a page stays up at least. Shorter than the splash: the page header is already showing above it. */
export const MIN_PAGE_LOADING_MS = 250

/** How much longer to hold a loading screen that started at `startedAt` (all in milliseconds), never negative. */
export function holdRemaining(startedAt: number, now: number, min: number = MIN_LOADING_MS): number {
  return Math.max(0, min - (now - startedAt))
}
