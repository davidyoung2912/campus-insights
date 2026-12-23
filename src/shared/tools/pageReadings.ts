/**
 * Text a screen has made about what it is showing, for the page tools that read it (DataScope's arrangement, tie-out and the rest). A tool is offered only while its reading is
 * reported. Memory only; framework-free.
 */
const reports = new Map<string, string>()
const listeners = new Set<() => void>()
let snapshot: Readonly<Record<string, string>> = {}

const publish = (): void => {
  snapshot = Object.fromEntries(reports)
  listeners.forEach((l) => l())
}

export const pageReadings = {
  get: (): Readonly<Record<string, string>> => snapshot,
  /** Returns a release that takes the reading away only if nothing has replaced it since. */
  report(key: string, text: string): () => void {
    reports.set(key, text)
    publish()
    return () => {
      if (reports.get(key) !== text) return
      reports.delete(key)
      publish()
    }
  },
  subscribe(listener: () => void): () => void {
    listeners.add(listener)
    return () => void listeners.delete(listener)
  },
}
