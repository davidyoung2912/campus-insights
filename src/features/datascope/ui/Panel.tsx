import type { ReactNode } from 'react'
import { useWide } from '../../../shared/hooks/useWide'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import type { LucideIcon } from '../../../shared/ui/icons'

/** Detail beside the answer on a wide screen, so the table stays usable; a dialog on a phone or tablet. */
export function Panel(props: { title: string; subtext?: string; icon: LucideIcon; onClose: () => void; children: ReactNode }) {
  const wide = useWide()
  return wide ? <DockPanel {...props} /> : <Dialog {...props} />
}
