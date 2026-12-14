/**
 * How strongly a status word is drawn in a table (table experience close-out). Pure. The words stay on screen, so colour is never the only signal; a status this list does not know
 * (and anything with "not" in it) is drawn plainly. The words are starting values, untuned.
 */
export type StatusTone = 'bad' | 'warn' | 'good' | 'neutral'

const BAD = /\b(late|overdue|past due|critical|failed|failing|breach(?:ed)?|blocked|rejected|delinquent|expired|stale|unavailable)\b/
const WARN = /\b(high|at risk|warning|watch|pending|expiring|due soon|degraded|partial|provisional)\b/
const GOOD = /\b(complete(?:d)?|done|resolved|approved|on track|ok|healthy|passed|current|certified|delivered|met|fresh|closed)\b/

export function statusTone(text: string): StatusTone {
  const t = text.toLowerCase()
  if (/\bnot\b|\bno\b/.test(t)) return 'neutral'
  if (BAD.test(t)) return 'bad'
  if (WARN.test(t)) return 'warn'
  if (GOOD.test(t)) return 'good'
  return 'neutral'
}
