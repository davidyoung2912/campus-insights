import { useQuery } from '@tanstack/react-query'
import { useCallback, useState } from 'react'
import { getWinstonBriefing } from '../api/endpoints'
import { queryKeys } from '../api/queryKeys'
import { deviceStore } from '../data/deviceStorage'
import { ALERT_REFRESH } from '../notifications/refresh'
import { useWorkspace } from '../workspace/useWorkspace'
import { DISMISSED_KEY, MAX_REMEMBERED, parseDismissed } from './briefing'

/** The briefing, keyed under work so any change to an action or exception refreshes it. */
export function useBriefing(enabled: boolean) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.work(owner, 'winston-briefing'), queryFn: ({ signal }) => getWinstonBriefing(signal), enabled, staleTime: 60_000, ...ALERT_REFRESH })
}

/** Dismissed item codes, kept on this device only (never on the server). */
export function useDismissed() {
  const [dismissed, setDismissed] = useState<string[]>(() => parseDismissed(deviceStore()?.getItem(DISMISSED_KEY) ?? null))
  const write = useCallback((next: string[]) => {
    setDismissed(next)
    try { deviceStore()?.setItem(DISMISSED_KEY, JSON.stringify(next.slice(0, MAX_REMEMBERED))) } catch { /* a full or blocked store only means the dismissal is not remembered */ }
  }, [])
  const dismiss = useCallback((code: string) => write([code, ...dismissed.filter((c) => c !== code)]), [dismissed, write])
  const restore = useCallback((code: string) => write(dismissed.filter((c) => c !== code)), [dismissed, write])
  return { dismissed, dismiss, restore }
}
