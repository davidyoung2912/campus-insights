import { MessageCircleQuestion } from '../ui/icons'
import type { ToolsSlot } from '../tools/toolsSlot'
import { HudsonSheet, type HudsonHelp } from './HudsonSheet'

/** The top-bar button that opens Hudson. */
export function HudsonButton({ slot }: { slot: ToolsSlot }) {
  return <button type="button" className="topbar__btn topbar__btn--text topbar__btn--compact" aria-label="Hudson: help" aria-expanded={slot.helpOpen} onClick={slot.toggleHelp}><MessageCircleQuestion aria-hidden="true" /> <span>Hudson</span></button>
}

/** Hudson's drawer while it is open. */
export function HudsonHost({ slot, appName, help }: { slot: ToolsSlot; appName: string; help: HudsonHelp }) {
  return slot.helpOpen ? <HudsonSheet appName={appName} help={help} onClose={slot.close} /> : null
}
