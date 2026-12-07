/** Words for the collections forecast. The numbers are the server's; these only format them. */

export const monthText = (isoDate: string): string => {
  const [y, m] = isoDate.split('-').map(Number)
  return new Date(Date.UTC(y ?? 1970, (m ?? 1) - 1, 1)).toLocaleDateString('en', { month: 'short', year: 'numeric', timeZone: 'UTC' })
}

export const percentText = (ratio: number | null | undefined): string => (ratio == null ? 'no value' : `${Math.round(ratio * 1000) / 10}%`)

/** How the backtest reads: the share of cash it was off by, in plain words, or why there is none. */
export function accuracyText(wape: number | null | undefined, backtestCount: number): string {
  if (backtestCount === 0) return 'Not enough history to test the method.'
  if (wape == null) return 'The test months had no cash, so accuracy has no value.'
  return `Tested on ${backtestCount} earlier month${backtestCount === 1 ? '' : 's'}, the method was off by ${percentText(wape)} of the cash actually received.`
}

export type Horizon = 1 | 2 | 3 | 4 | 5 | 6
export const HORIZONS: readonly Horizon[] = [1, 2, 3, 4, 5, 6]
