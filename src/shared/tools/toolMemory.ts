/**
 * What the drawer remembers while it is closed or the page changes: the open tool and what was typed into each. Held in memory only (docs/data-classification.md), one per persona,
 * so it is gone at sign-out and when the persona changes. Framework-free.
 */
export interface ToolMemory {
  readonly owner: string | null
  get<T>(key: string, initial: T): T
  set<T>(key: string, value: T): void
}

export function createToolMemory(owner: string | null): ToolMemory {
  const values = new Map<string, unknown>()
  return {
    owner,
    get: <T>(key: string, initial: T): T => (values.has(key) ? (values.get(key) as T) : initial),
    set: (key, value) => void values.set(key, value),
  }
}
