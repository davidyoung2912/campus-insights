import { useSyncExternalStore } from 'react'

/**
 * What the sectioned page on screen tells the rest of the app: its anchor page name, its sections and which one is in view. Winston reads it to know where the person is (ids only, never
 * figures). One page at a time; it is in memory only. Framework-free apart from the hook at the bottom.
 */
export interface SectionSnapshot { page: string; sections: readonly { id: string; title: string; collapsed: boolean }[]; inView: string | null }

let current: SectionSnapshot | null = null
const listeners = new Set<() => void>()
const emit = () => listeners.forEach((l) => l())

export function publishSections(next: Omit<SectionSnapshot, 'inView'> | null): void {
  if (next === null) { if (current !== null) { current = null; emit() } return }
  const same = current && current.page === next.page && JSON.stringify(current.sections) === JSON.stringify(next.sections)
  if (same) return
  current = { ...next, inView: current && current.page === next.page ? current.inView : null }
  emit()
}

export function setSectionInView(page: string, id: string | null): void {
  if (!current || current.page !== page || current.inView === id) return
  current = { ...current, inView: id }
  emit()
}

export const getSectionSnapshot = (): SectionSnapshot | null => current
const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l) } }
export const useSectionSnapshot = (): SectionSnapshot | null => useSyncExternalStore(subscribe, getSectionSnapshot, () => null)
