import { useEffect, useId, useState } from 'react'
import { pageMetrics } from '../../tools/pageMetrics'
import { CircleHelp } from '../../ui/icons'
import { formatAge } from '../logic/format'
import { trustForCertification } from '../logic/trust'
import type { MetricValue } from '../../api/types'

/** A "what is this?" button beside a figure. It opens a note under the label (as the field help tips do) naming the metric, its definition version, how it was formed and how fresh it is. */
export function MetricDefinitionPopover({ metric, now }: { metric: MetricValue; now: number }) {
  const [open, setOpen] = useState(false)
  const id = useId()
  // The rail card lists the definitions of the figures on screen.
  useEffect(() => pageMetrics.report(id, { code: metric.code, label: metric.label }), [id, metric.code, metric.label])
  const trust = trustForCertification(metric.certificationStatus)
  const hasParts = typeof metric.numerator === 'number' && typeof metric.denominator === 'number'
  // The two sums are counts or amounts, not values in the ratio's own unit (920 beds is not 92,000%).
  const plain = (n: number | undefined) => new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 }).format(n ?? 0)
  return (
    <span className="helptip">
      <button type="button" className="helptip__btn" aria-expanded={open} aria-controls={id} aria-label={`About ${metric.label}`} onClick={() => setOpen((o) => !o)}>
        <CircleHelp aria-hidden="true" />
      </button>
      {open && (
        <span id={id} className="helptip__note" role="note">
          <strong>{metric.label}</strong> ({metric.code}), definition {metric.definitionVersion}. {trust.label}: {trust.explain}
          {hasParts && <> Worked out as {plain(metric.numerator)} divided by {plain(metric.denominator)}.</>}
          {metric.freshness?.asOfUtc && <> As of {formatAge(metric.freshness.asOfUtc, now)}.</>}
          {metric.comparisonLabel && <> Compared with {metric.comparisonLabel}.</>}
        </span>
      )}
    </span>
  )
}
