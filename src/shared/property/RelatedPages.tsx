import { LinkButton } from '../ui/Button'
import { LayoutGrid, type LucideIcon } from '../ui/icons'
import { PhoneMenu } from '../ui/PhoneMenu'
import { useWorkspace } from '../workspace/useWorkspace'

/** One or two links are shown as they are; more are folded behind one button, so they do not push the dashboard down. */
const MOST_SHOWN = 2

/** Buttons to the working pages next to a dashboard. A page the person cannot open is not offered; the server still decides. */
export function RelatedPages({ pages }: { pages: readonly { to: string; label: string; icon: LucideIcon; permission: string }[] }) {
  const { user } = useWorkspace()
  const shown = pages.filter((p) => user?.permissions.includes(p.permission))
  if (shown.length === 0) return null
  const links = <div className="work-actions">{shown.map((p) => <LinkButton key={p.to} icon={p.icon} variant="secondary" to={p.to}>{p.label}</LinkButton>)}</div>
  if (shown.length <= MOST_SHOWN) return links
  return (
    <div className="work-actions">
      <PhoneMenu always label="Pages" current="Related pages" icon={LayoutGrid}>{links}</PhoneMenu>
    </div>
  )
}
