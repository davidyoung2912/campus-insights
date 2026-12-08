/** Starting value, untuned: how often alerts are re-read while the app is on screen. A hidden app does not poll, and returning to it reads again. Nothing is cached offline. */
export const ALERT_REFRESH = { refetchInterval: 5 * 60_000, refetchOnWindowFocus: 'always' } as const
