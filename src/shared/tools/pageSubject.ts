/**
 * The record a page has selected (a project, agreement, vehicle, vendor or exception) when its address does not say. A screen reports it with `usePageSubject`; the tool drawer reads it.
 * Memory only. Framework-free.
 */
export interface PageSubject {
  type: 'project' | 'agreement' | 'vehicle' | 'vendor' | 'exception'
  /** A public id. */
  id: string
  label: string
}

let current: PageSubject | null = null
const listeners = new Set<() => void>()
const emit = (): void => listeners.forEach((l) => l())

export const pageSubject = {
  get: (): PageSubject | null => current,
  /** Returns a release that clears the subject only if nothing has replaced it since. */
  set(subject: PageSubject): () => void {
    current = subject
    emit()
    return () => {
      if (current !== subject) return
      current = null
      emit()
    }
  },
  subscribe(listener: () => void): () => void {
    listeners.add(listener)
    return () => void listeners.delete(listener)
  },
}
