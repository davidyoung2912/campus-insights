import { useEffect } from 'react'
import { pageReadings } from './pageReadings'

/** Tells the drawer what a page tool of this code would say. No text takes it away. */
export function useReportReading(code: string, text: string | null | undefined): void {
  useEffect(() => (text ? pageReadings.report(code, text) : undefined), [code, text])
}
