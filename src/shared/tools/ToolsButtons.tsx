import { use } from 'react'
import { PencilRuler } from '../ui/icons'
import { Button } from '../ui/Button'
import { ToolsDrawerContext, useToolsSlot, type ToolsSlot } from './toolsSlot'

/** The top-bar button. */
export function ToolsButton({ slot }: { slot: ToolsSlot }) {
  return <button type="button" className="topbar__btn topbar__btn--text topbar__btn--tools" aria-label="Tools" aria-expanded={slot.open} aria-keyshortcuts="Alt+T" onClick={slot.toggle}><PencilRuler aria-hidden="true" /> <span>Tools</span></button>
}

/** Tools on a page with no app frame (a sign-in or landing page): the button, the pull tab and the drawer. */
export function StandaloneTools() {
  const slot = useToolsSlot()
  return (
    <>
      <div className="row"><Button icon={PencilRuler} variant="secondary" aria-expanded={slot.open} aria-keyshortcuts="Alt+T" onClick={slot.toggle}>Tools</Button></div>
      <ToolsHost slot={slot} />
    </>
  )
}

/** The pull tab on the right edge, from 1024px, and the drawer itself while it is open. */
export function ToolsHost({ slot }: { slot: ToolsSlot }) {
  const drawer = use(ToolsDrawerContext)
  if (!drawer) return null
  return (
    <>
      <button type="button" className="tool-tab" aria-expanded={slot.open} onClick={slot.toggle}><PencilRuler aria-hidden="true" /> <span>Tools</span></button>
      {slot.open && drawer({ memory: slot.memory, onClose: slot.close })}
    </>
  )
}
