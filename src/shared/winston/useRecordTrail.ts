import { useEffect } from 'react'
import type { WinstonDestinationData, WinstonPageData } from '../api/types'
import { useSectionSnapshot } from '../sections/sectionContext'
import { placeInView } from './destinations'
import { clearTrail, seeSection, visitPage } from './trail'

/**
 * Keeps the activity trail (W2): the Winston page the person is on, and the section in view on it. Runs for the whole signed-in session, whether or not Winston is open, but only in memory;
 * signing out (or leaving the shell) clears it.
 */
export function useRecordTrail(page: WinstonPageData | null, destinations: readonly WinstonDestinationData[], signedIn: boolean): void {
  const sections = useSectionSnapshot()
  const key = page?.key ?? null
  const title = page?.title ?? ''
  useEffect(() => { if (key) visitPage(key, title) }, [key, title])
  const inView = key ? placeInView(destinations, key, sections?.page, sections?.inView) : null
  const sectionId = inView?.sectionId ?? null
  const label = inView ? `${title} › ${inView.title}` : title
  useEffect(() => { if (key) seeSection(key, sectionId, label) }, [key, sectionId, label])
  useEffect(() => { if (!signedIn) clearTrail() }, [signedIn])
  useEffect(() => clearTrail, [])
}
