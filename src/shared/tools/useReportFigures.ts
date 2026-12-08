import { useEffect } from 'react'
import type { Envelope } from '../api/types'
import { pageFigures, type PlainFigure } from './pageFigures'

/** Tells the drawer how fresh a page's data is and which headline numbers it shows. `figures` must be a stable function (declared outside the component). */
export function useReportFigures<T>(envelope: Envelope<T> | undefined, figures?: (data: T) => readonly PlainFigure[]): void {
  useEffect(() => {
    if (!envelope) return undefined
    const { meta, data } = envelope
    const done = [pageFigures.report({ status: { dataStatus: meta.dataStatus, asOfUtc: meta.asOfUtc, warnings: meta.warnings ?? [] } })]
    if (figures) done.push(pageFigures.report({ plain: figures(data) }))
    return () => done.forEach((off) => off())
  }, [envelope, figures])
}
