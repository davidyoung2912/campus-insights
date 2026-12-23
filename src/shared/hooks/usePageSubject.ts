import { useEffect } from 'react'
import { pageSubject, type PageSubject, type SubjectType } from '../tools/pageSubject'

/** Tells the tool drawer which record this page has selected, for as long as it is selected. */
export function usePageSubject(type: SubjectType, id: string | undefined, label: string | undefined, choices?: PageSubject['choices']): void {
  // Compared by content, so a screen may build the object as it renders.
  const picks = choices ? JSON.stringify(choices) : ''
  useEffect(() => (id ? pageSubject.set({ type, id, label: label ?? '', ...(picks ? { choices: JSON.parse(picks) as Record<string, string> } : {}) }) : undefined), [type, id, label, picks])
}
