import type { ForecastVersionData } from '../../../shared/api/types'

/** Wording and rules for the forecast screen. Every number comes from the server; this only formats it and decides which buttons to offer (the server decides again). */

export const percent = (v: number | undefined | null, digits = 1): string => (v == null ? 'n/a' : `${(v * 100).toFixed(digits)}%`)
export const beds = (v: number | undefined | null): string => (v == null ? 'n/a' : Math.round(v).toLocaleString('en-US'))

export function rangeText(low: number | undefined | null, high: number | undefined | null, fmt: (v: number) => string): string {
  if (low == null || high == null) return 'no range'
  return low === high ? fmt(low) : `${fmt(low)} to ${fmt(high)}`
}

export const modelWord = (code: string): string => (code === 'LEASING_PACE' ? 'Leasing pace' : code === 'OCCUPANCY' ? 'Occupancy' : code)

export const statusWord = (code: string): string =>
  ({ DRAFT: 'Draft', REVIEWED: 'Reviewed', PUBLISHED: 'Published', SUPERSEDED: 'Superseded', DISCARDED: 'Discarded' })[code] ?? code

export type VersionAction = 'review' | 'publish' | 'discard'

/** The buttons to offer for a version. An author never reviews or publishes their own version; a published version has none. */
export function versionActions(v: ForecastVersionData, permissions: readonly string[]): VersionAction[] {
  const out: VersionAction[] = []
  const canPublish = permissions.includes('FORECAST.PUBLISH')
  const canManage = permissions.includes('FORECAST.MANAGE')
  if (v.statusCode === 'DRAFT' && !v.isAuthor && canPublish) out.push('review')
  if (v.statusCode === 'REVIEWED' && !v.isAuthor && canPublish) out.push('publish')
  if (v.isAuthor && canManage && (v.statusCode === 'DRAFT' || v.statusCode === 'REVIEWED')) out.push('discard')
  return out
}

/** What is stopping a version moving on, in words, or null when nothing is. */
export function waitingFor(v: ForecastVersionData, permissions: readonly string[]): string | null {
  if (v.statusCode === 'DRAFT') return v.isAuthor ? 'Waiting for someone else to review it.' : permissions.includes('FORECAST.PUBLISH') ? null : 'Waiting for a reviewer.'
  if (v.statusCode === 'REVIEWED') return v.isAuthor ? 'Waiting for someone else to publish it.' : permissions.includes('FORECAST.PUBLISH') ? null : 'Waiting for a publisher.'
  return null
}

export const canCreate = (permissions: readonly string[]): boolean => permissions.includes('FORECAST.MANAGE') && permissions.includes('LEASING.READ')
