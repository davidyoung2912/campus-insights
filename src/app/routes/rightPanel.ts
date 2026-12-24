/**
 * The one right-hand slot of the app frame, shared by Tools, Winston and the Workbench: opening one replaces the others. Winston belongs to the page it was opened on. Tools and the
 * Workbench stay open across pages while docked beside the page, and close on navigation when it is a dialog.
 */
export interface RightPanel {
  kind: 'tools' | 'winston' | 'bench'
  /** The location key it was opened on. */
  at: string
}

export function visiblePanel(panel: RightPanel | null, locationKey: string, wide: boolean): RightPanel['kind'] | null {
  if (!panel) return null
  if (panel.at === locationKey) return panel.kind
  return panel.kind !== 'winston' && wide ? panel.kind : null
}

export { isToolsShortcut } from '../../shared/tools/toolsShortcut'
