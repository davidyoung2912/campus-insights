/** Framework-free input rules for the community manager's forms (LVP6). The server checks everything again; these only keep a button off until it can succeed. */

/** Minutes of the day from a time field's "HH:MM", or null when it is not a time. */
export function minuteOf(time: string): number | null {
  const m = /^([01]\d|2[0-3]):([0-5]\d)$/.exec(time)
  return m ? Number(m[1]) * 60 + Number(m[2]) : null
}

export const long = (text: string, min: number): boolean => text.trim().length >= min

/** A capacity box: empty means no limit; otherwise a whole number of at least one. */
export function capacityOf(text: string): number | null | undefined {
  if (text.trim() === '') return null
  const n = Number(text)
  return Number.isInteger(n) && n >= 1 ? n : undefined
}

/** A share the server could not compute stays a word, never zero. */
export const percentText = (value: number | null | undefined): string => (value == null ? 'Unavailable' : `${value}%`)
