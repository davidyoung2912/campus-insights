/**
 * The record in view: one a screen has selected (reported with `usePageSubject`) or one its address names (`toolContext`). The tool drawer reads it. A type that is also a tool's picker
 * key (project, vendor, loan, meter and the rest) starts that picker. Memory only. Framework-free.
 */
import type { ColumnInput, Row } from '../widgets/logic/table'

export type SubjectType =
  | 'project' | 'agreement' | 'vehicle' | 'vendor' | 'contract' | 'loan' | 'meter' | 'equipment' | 'account' | 'position' | 'campus' | 'plan'
  | 'action' | 'exception' | 'case' | 'decision' | 'incident' | 'cycle' | 'rollOut' | 'announcement' | 'place' | 'thread' | 'finding' | 'metric' | 'record' | 'reviewRow' | 'deal'

export interface PageSubject {
  type: SubjectType
  /** A public id or a business code, never an internal key. */
  id: string
  label: string
  /** Other pickers the record settles, by key (a loan row may also name its property). */
  choices?: Readonly<Record<string, string>>
  /** The selected row as its list draws it, for the tools that follow the selection. */
  row?: SubjectRow
}

export interface SubjectRow {
  /** The list it is in. */
  title: string
  columns: readonly ColumnInput[]
  cells: Row
  /** What can be done with it, in the screen's own words. */
  actions: readonly string[]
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
