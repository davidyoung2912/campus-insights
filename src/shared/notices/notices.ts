import type { BannerKind } from '../ui/Banner'

export interface NoticeLike { severityCode: string; title: string; runbookCode?: string | null }

/** The banner kind for a notice severity: an incident is a danger, a warning a warning, everything else information. */
export const noticeKind = (severity: string): BannerKind => (severity === 'INCIDENT' ? 'danger' : severity === 'WARNING' ? 'warning' : 'info')

const RANK: Record<string, number> = { INCIDENT: 0, WARNING: 1, INFO: 2 }

/** Most serious first; equal severity keeps the order given. */
export const sortNotices = <T extends NoticeLike>(notices: readonly T[]): T[] =>
  notices.map((n, i) => ({ n, i })).sort((a, b) => (RANK[a.n.severityCode] ?? 3) - (RANK[b.n.severityCode] ?? 3) || a.i - b.i).map((x) => x.n)

/** A runbook code (its file name without the extension) in words: "data-feed-failure" becomes "Data feed failure". */
export const runbookLabel = (code: string): string => {
  const words = code.replaceAll(/[-_]+/g, ' ').trim()
  return words.charAt(0).toUpperCase() + words.slice(1)
}
