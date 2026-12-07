// Latency statistics for the load test. Pure, so the gate test can check them without a server.

/** Nearest-rank percentile of a list of numbers (0 < p <= 100). Returns null for an empty list. */
export function percentile(values, p) {
  if (!Array.isArray(values) || values.length === 0) return null
  const sorted = [...values].sort((a, b) => a - b)
  const rank = Math.max(1, Math.ceil((p / 100) * sorted.length))
  return sorted[Math.min(rank, sorted.length) - 1]
}

/** Summary of one route's samples: count, errors and the p50, p95, p99 and max latency in milliseconds. */
export function summarise(samples) {
  const ok = samples.filter((s) => s.ok).map((s) => s.ms)
  const all = samples.map((s) => s.ms)
  return {
    requests: samples.length,
    errors: samples.filter((s) => !s.ok).length,
    p50: percentile(all, 50),
    p95: percentile(all, 95),
    p99: percentile(all, 99),
    max: all.length ? Math.max(...all) : null,
    okCount: ok.length,
  }
}

/** Compares a summary with its budget. A route fails with any error or when p95 is over the budget; a route with no samples fails too. */
export function judge(summary, p95BudgetMs, maxErrorRate = 0) {
  if (summary.requests === 0) return { pass: false, reason: 'no requests were made' }
  const errorRate = summary.errors / summary.requests
  if (errorRate > maxErrorRate) return { pass: false, reason: `${summary.errors} of ${summary.requests} requests failed` }
  if (summary.p95 !== null && summary.p95 > p95BudgetMs) return { pass: false, reason: `p95 ${Math.round(summary.p95)} ms is over the ${p95BudgetMs} ms budget` }
  return { pass: true, reason: '' }
}

/** A base URL is local when its host is localhost, 127.0.0.1 or ::1. The load test refuses anything else unless told otherwise. */
export function isLocalUrl(text) {
  try {
    const host = new URL(text).hostname.replace(/^\[|\]$/g, '')
    return host === 'localhost' || host === '127.0.0.1' || host === '::1'
  } catch {
    return false
  }
}
