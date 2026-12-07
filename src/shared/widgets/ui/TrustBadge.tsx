import { CircleAlert, CircleCheck, Info, TriangleAlert } from '../../ui/icons'
import { trustFor, trustForCertification, type Trust, type TrustIcon } from '../logic/trust'

const ICONS = { check: CircleCheck, info: Info, warning: TriangleAlert, alert: CircleAlert } as const satisfies Record<TrustIcon, unknown>

function Badge({ trust }: { trust: Trust }) {
  const Icon = ICONS[trust.icon]
  return <span className={`badge badge--${trust.tone}`} title={trust.explain}><Icon aria-hidden="true" /> {trust.label}</span>
}

/** A data status or certification as a labelled badge. The label and icon carry the meaning; colour only reinforces it. */
export function TrustBadge({ status, certification }: { status?: string; certification?: string }) {
  return <Badge trust={certification ? trustForCertification(certification) : trustFor(status)} />
}
