import { deviceStore } from '../../../shared/data/deviceStorage'
import { readBuilder } from '../logic/studioModel'

/** Kept reports are only the choices (an address), never figures, so they sit with the other per-device settings. */
const key = (userId: string) => `reports-built:${userId}`
const MAX_KEPT = 10

export function readSaved(userId: string): string[] {
  try {
    const value: unknown = JSON.parse(deviceStore()?.getItem(key(userId)) ?? '[]')
    return Array.isArray(value) ? value.filter((x): x is string => typeof x === 'string').slice(0, MAX_KEPT) : []
  } catch {
    return []
  }
}

export function keepReport(userId: string, query: Record<string, string>): string {
  const search = new URLSearchParams(query).toString()
  const next = [search, ...readSaved(userId).filter((x) => x !== search)].slice(0, MAX_KEPT)
  const store = deviceStore()
  if (!store) return 'This device cannot keep reports.'
  store.setItem(key(userId), JSON.stringify(next))
  return 'Kept on this device. It is rebuilt with current figures each time you open it.'
}

export function describeSaved(search: string): string {
  const c = readBuilder(new URLSearchParams(search))
  return `${c.measures.map((m) => m.toLowerCase().replaceAll('_', ' ')).join(', ')} by ${c.groupBy.toLowerCase()}${c.compare === 'PRIOR_YEAR' ? ', against a year earlier' : ''}`
}
