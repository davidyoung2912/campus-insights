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

interface ShortcutEvent {
  code: string
  altKey: boolean
  ctrlKey: boolean
  metaKey: boolean
  shiftKey: boolean
  repeat: boolean
}

/** Alt+T, by key position so a Mac's Option key (which types a symbol) still works. `typing` is true while focus is in a field. */
export const isToolsShortcut = (e: ShortcutEvent, typing: boolean): boolean => !typing && !e.repeat && e.altKey && !e.ctrlKey && !e.metaKey && !e.shiftKey && e.code === 'KeyT'
