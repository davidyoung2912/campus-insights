import { useEffect } from 'react'
import { pageSubject, type PageSubject, type SubjectRow, type SubjectType } from '../tools/pageSubject'

/** Tells the tool drawer which record this page has selected, for as long as it is selected. */
export function usePageSubject(type: SubjectType, id: string | undefined, label: string | undefined, choices?: PageSubject['choices'], row?: SubjectRow): void {
  // Compared by content, so a screen may build the objects as it renders.
  const extra = JSON.stringify({ choices, row })
  useEffect(() => (id ? pageSubject.set({ type, id, label: label ?? '', ...(JSON.parse(extra) as Pick<PageSubject, 'choices' | 'row'>) }) : undefined), [type, id, label, extra])
}
