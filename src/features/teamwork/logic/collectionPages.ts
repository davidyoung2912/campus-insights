/** The pages that can go in a collection: plain paths the server accepts (`CollaborationRules.IsShareRoute`). */
export const COLLECTION_PAGES: readonly { route: string; title: string }[] = [
  { route: '/performance', title: 'Performance' },
  { route: '/finance', title: 'Finance' },
  { route: '/facilities', title: 'Facilities' },
  { route: '/marketing', title: 'Marketing' },
  { route: '/procurement', title: 'Procurement' },
  { route: '/asset', title: 'Assets' },
  { route: '/development', title: 'Capital projects' },
  { route: '/partnerships', title: 'Partnerships' },
  { route: '/analysis', title: 'Analysis' },
  { route: '/pricing', title: 'Pricing' },
  { route: '/collections', title: 'Resident collections' },
  { route: '/turns', title: 'Unit turns' },
  { route: '/maintenance', title: 'Maintenance' },
  { route: '/reviews/leads', title: 'Lead desk review' },
  { route: '/reviews/renewals', title: 'Renewal desk review' },
  { route: '/reviews/assurance', title: 'Revenue assurance review' },
  { route: '/reviews/screening', title: 'Screening and guarantors review' },
  { route: '/reviews/changes', title: 'Lease changes review' },
  { route: '/reviews/assignments', title: 'Room assignment review' },
  { route: '/reviews/deposits', title: 'Security deposits review' },
  { route: '/reviews/payments', title: 'Payments and cash timing review' },
  { route: '/reviews/addons', title: 'Add-on revenue review' },
  { route: '/reviews/shortstays', title: 'Summer and short stays review' },
  { route: '/reviews/movedays', title: 'Move-in days review' },
  { route: '/reviews/cash', title: 'Cash and reserves review' },
  { route: '/reviews/tax', title: 'Property tax review' },
  { route: '/reviews/contracts', title: 'Contracts review' },
  { route: '/reviews/utilities', title: 'Utilities review' },
  { route: '/reviews/market', title: 'Market review' },
  { route: '/reviews/experience', title: 'Campaigns and residents review' },
  { route: '/reviews/capital', title: 'Capital and debt review' },
  { route: '/reviews/close', title: 'Budget and close review' },
  { route: '/reviews/people', title: 'Staffing review' },
  { route: '/reviews/risk', title: 'Risk review' },
  { route: '/work', title: 'Work' },
]

/** The roles work can be shared with; the same set as team queues. */
export const TEAM_ROLES: readonly { value: string; label: string }[] = [
  { value: 'REGIONAL_MANAGER', label: 'Regional managers' },
  { value: 'PROPERTY_MANAGER', label: 'Property managers' },
  { value: 'LEASING_MANAGER', label: 'Leasing managers' },
  { value: 'FACILITIES', label: 'Facilities' },
  { value: 'FINANCE', label: 'Finance' },
]

export const roleLabel = (code: string): string => TEAM_ROLES.find((r) => r.value === code)?.label ?? code.toLowerCase().replaceAll('_', ' ')
