import { PAGE_TASKS, type PageTask } from '../../features/home/logic/quickTasks'

/** Ctrl+K, or Command+K on a Mac. */
export const isCommandShortcut = (e: { key: string; ctrlKey: boolean; metaKey: boolean; altKey: boolean; shiftKey: boolean }): boolean =>
  (e.ctrlKey || e.metaKey) && !e.altKey && !e.shiftKey && e.key.toLowerCase() === 'k'

/** Starting value, untuned: what fits on a phone without scrolling far. */
export const MAX_COMMANDS = 8

/** The pages this person may open whose name holds every typed word; names that start with the text come first. */
export function matchCommands(text: string, permissions: readonly string[]): PageTask[] {
  const words = text.toLowerCase().split(/\s+/).filter(Boolean)
  const typed = words.join(' ')
  return PAGE_TASKS
    .filter((t) => t.permissions.every((p) => permissions.includes(p)) && words.every((w) => t.label.toLowerCase().includes(w)))
    .toSorted((a, b) => Number(b.label.toLowerCase().startsWith(typed)) - Number(a.label.toLowerCase().startsWith(typed)))
    .slice(0, MAX_COMMANDS)
}

export interface CommandRecord { id: string; label: string; to: string }

/** Properties and actions whose name holds every typed word. Only what the app has already been allowed to read is searched. */
export function matchRecords(text: string, records: readonly CommandRecord[]): CommandRecord[] {
  const words = text.toLowerCase().split(/\s+/).filter(Boolean)
  if (words.join('').length < 2) return []
  return records.filter((r) => words.every((w) => r.label.toLowerCase().includes(w))).slice(0, MAX_COMMANDS)
}
