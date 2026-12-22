/**
 * The live layer for every signed-in app (collaboration C1d), framework-free. `/hubs/live` pushes one hint, `changed`, with a kind and a public id. A missed hint costs
 * nothing: the change cursor (`GET /me/changes`) is the guarantee. Waits and token rules are the ones Mycroft's connection uses.
 */
export const LIVE_HINT = 'changed'

/** How long to gather hints before reading, so a burst makes one read. A starting value, untuned. */
export const SETTLE_MS = 400

/** The API address with `/api/v1` removed: the hub lives beside the REST routes, not under them. */
export function liveHubUrl(apiBase: string): string {
  const root = apiBase.trim().replace(/\/+$/, '').replace(/\/api\/v1$/i, '')
  return `${root}/hubs/live`
}
