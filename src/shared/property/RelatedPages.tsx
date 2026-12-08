import { LinkButton } from '../ui/Button'
import type { LucideIcon } from '../ui/icons'
import { useWorkspace } from '../workspace/useWorkspace'

/** Buttons to the working pages next to a dashboard. A page the person cannot open is not offered; the server still decides. */
export function RelatedPages({ pages }: { pages: readonly { to: string; label: string; icon: LucideIcon; permission: string }[] }) {
  const { user } = useWorkspace()
  const shown = pages.filter((p) => user?.permissions.includes(p.permission))
  if (shown.length === 0) return null
  return <div className="work-actions">{shown.map((p) => <LinkButton key={p.to} icon={p.icon} variant="secondary" to={p.to}>{p.label}</LinkButton>)}</div>
}
