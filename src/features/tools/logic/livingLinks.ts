import type { LivingTabData } from '../../../shared/api/types'

/** The page each resident tool's result leads to, by the key in the server's navigation. A tool with nothing to do next has no entry. Framework-free. */
export const LIVING_TOOL_PAGES: Readonly<Record<string, string>> = {
  'living-do-first': 'balance',
  'living-ready-per-day': 'readiness',
  'living-leave-by': 'move-in-slot',
  'living-unclaimed-packing': 'packing',
  'living-coverage-check': 'inspection',
  'living-due-by': 'balance',
  'living-suggest-category': 'report',
  'living-visit-window': 'track',
  'living-guest-allowance': 'guests',
  'living-free-amenity': 'amenities',
  'living-agreement-gaps': 'agreement',
  'living-split-preview': 'bills',
  'living-post-check': 'board',
  'living-stay-or-go': 'your-offer',
  'living-compare-options': 'your-offer',
  'living-find-slot': 'self-audit',
  'living-deduction-check': 'tracker',
}

/** Pages outside the lease phases, which every resident has. */
const FIXED: Readonly<Record<string, { route: string; label: string }>> = {
  'living-who-can-see': { route: '/living/me/family', label: 'Family access' },
  'living-quiet-check': { route: '/living/me/notifications', label: 'Notifications' },
}

/** Where a result can go. Null when the page is not in the resident's phase, so no link leads nowhere. */
export function livingToolLink(code: string, tabs: readonly LivingTabData[]): { route: string; label: string } | null {
  if (FIXED[code]) return FIXED[code]
  const key = LIVING_TOOL_PAGES[code]
  if (!key) return null
  for (const tab of tabs) {
    const page = tab.pages.find((p) => p.key === key)
    if (page) return { route: page.route, label: page.route === tab.route ? tab.label : page.label }
  }
  return null
}
