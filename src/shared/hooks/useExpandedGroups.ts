import { useState } from 'react'
import { loadExpandedGroups, saveExpandedGroups } from '../data/expandedGroups'

/**
 * The open groups of one sign-in page. They are read once from the device, changed freely while the page is up and written back by `remember`, which the page calls when a sign-in
 * succeeds. `alsoOpen` is opened for this visit, such as the group holding a persona chosen on the About pages.
 */
export function useExpandedGroups(page: string, alsoOpen?: string) {
  const [open, setOpen] = useState<ReadonlySet<string>>(() => new Set([...loadExpandedGroups(page), ...(alsoOpen ? [alsoOpen] : [])]))
  return {
    isOpen: (key: string) => open.has(key),
    toggle: (key: string) => setOpen((was) => { const next = new Set(was); if (!next.delete(key)) next.add(key); return next }),
    remember: () => saveExpandedGroups(page, open),
    closeAll: () => setOpen(new Set()),
  }
}

export type ExpandedGroups = ReturnType<typeof useExpandedGroups>
