import { Compass, MessageCircleQuestion } from '../ui/icons'
import { helperName } from '../product/product'
import { useProduct } from '../product/useProduct'
import type { ToolsSlot } from '../tools/toolsSlot'
import { HelperSheet, type AppHelp } from './HelperSheet'

/** The top-bar button that opens the app's helper (Winston or Hudson). */
export function HelperButton({ slot }: { slot: ToolsSlot }) {
  const name = helperName(useProduct().id)
  const Icon = name === 'Winston' ? Compass : MessageCircleQuestion
  return <button type="button" className="topbar__btn topbar__btn--text topbar__btn--compact" aria-label={`${name}: help`} aria-expanded={slot.helpOpen} onClick={slot.toggleHelp}><Icon aria-hidden="true" /> <span>{name}</span></button>
}

/** The helper's drawer while it is open. */
export function HelperHost({ slot, appName, help }: { slot: ToolsSlot; appName: string; help: AppHelp }) {
  return slot.helpOpen ? <HelperSheet key={slot.helpTopic ?? ''} appName={appName} help={help} topicId={slot.helpTopic} onClose={slot.close} /> : null
}
