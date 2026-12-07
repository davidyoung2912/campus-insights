import { useEffect } from 'react'
import { pageSubject, type PageSubject } from '../tools/pageSubject'

/** Tells the tool drawer which record this page has selected, for as long as it is selected. */
export function usePageSubject(type: PageSubject['type'], id: string | undefined, label: string | undefined): void {
  useEffect(() => (id ? pageSubject.set({ type, id, label: label ?? '' }) : undefined), [type, id, label])
}
