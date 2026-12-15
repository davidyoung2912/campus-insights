/**
 * The one right-hand slot of the app frame, shared by Tools and Winston: opening one replaces the other. Winston belongs to the page it was opened on. Tools stays open across pages
 * while it is docked beside the page, and closes on navigation when it is a dialog.
 */
export interface RightPanel {
  kind: 'tools' | 'winston'
  /** The location key it was opened on. */
  at: string
}

export function visiblePanel(panel: RightPanel | null, locationKey: string, wide: boolean): RightPanel['kind'] | null {
  if (!panel) return null
  if (panel.at === locationKey) return panel.kind
  return panel.kind === 'tools' && wide ? 'tools' : null
}

export { isToolsShortcut } from '../../shared/tools/toolsShortcut'
