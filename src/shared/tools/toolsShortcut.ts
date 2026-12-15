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
