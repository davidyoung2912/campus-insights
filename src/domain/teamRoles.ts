/** The roles work can be shared with; the same set as team queues. */
export const TEAM_ROLES: readonly { value: string; label: string }[] = [
  { value: 'REGIONAL_MANAGER', label: 'Regional managers' },
  { value: 'PROPERTY_MANAGER', label: 'Property managers' },
  { value: 'LEASING_MANAGER', label: 'Leasing managers' },
  { value: 'FACILITIES', label: 'Facilities' },
  { value: 'FINANCE', label: 'Finance' },
]

export const roleLabel = (code: string): string => TEAM_ROLES.find((r) => r.value === code)?.label ?? code.toLowerCase().replaceAll('_', ' ')
