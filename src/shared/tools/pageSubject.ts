/**
 * The record in view: one a screen has selected (reported with `usePageSubject`) or one its address names (`toolContext`). The tool drawer reads it. A type that is also a tool's picker
 * key (project, vendor, loan, meter and the rest) starts that picker. Memory only. Framework-free.
 */
export type SubjectType =
  | 'project' | 'agreement' | 'vehicle' | 'vendor' | 'contract' | 'loan' | 'meter' | 'equipment' | 'account' | 'position' | 'campus' | 'plan'
  | 'action' | 'exception' | 'case' | 'decision' | 'incident' | 'cycle' | 'rollOut' | 'announcement' | 'finding' | 'metric' | 'record' | 'reviewRow'

export interface PageSubject {
  type: SubjectType
  /** A public id or a business code, never an internal key. */
  id: string
  label: string
  /** Other pickers the record settles, by key (a loan row may also name its property). */
  choices?: Readonly<Record<string, string>>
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
