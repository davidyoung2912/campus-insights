import { useId, useState } from 'react'
import { CircleHelp } from '../../ui/icons'
import { formatAge, formatValue } from '../logic/format'
import { trustForCertification } from '../logic/trust'
import type { MetricValue } from '../../api/types'

/** A "what is this?" button beside a figure. It opens a note under the label (as the field help tips do) naming the metric, its definition version, how it was formed and how fresh it is. */
export function MetricDefinitionPopover({ metric, now }: { metric: MetricValue; now: number }) {
  const [open, setOpen] = useState(false)
  const id = useId()
  const trust = trustForCertification(metric.certificationStatus)
  const hasParts = typeof metric.numerator === 'number' && typeof metric.denominator === 'number'
  return (
    <span className="helptip">
      <button type="button" className="helptip__btn" aria-expanded={open} aria-controls={id} aria-label={`About ${metric.label}`} onClick={() => setOpen((o) => !o)}>
        <CircleHelp aria-hidden="true" />
      </button>
      {open && (
        <span id={id} className="helptip__note" role="note">
          <strong>{metric.label}</strong> ({metric.code}), definition {metric.definitionVersion}. {trust.label}: {trust.explain}
          {hasParts && <> Worked out as {formatValue(metric.numerator, metric.unit)} divided by {formatValue(metric.denominator, metric.unit)}.</>}
          {metric.freshness?.asOfUtc && <> As of {formatAge(metric.freshness.asOfUtc, now)}.</>}
          {metric.comparisonLabel && <> Compared with {metric.comparisonLabel}.</>}
        </span>
      )}
    </span>
  )
}
