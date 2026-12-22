/** The list of reviews, grouped so it stays usable as it grows. A code with no area here is listed under Other. */
const AREAS: readonly { title: string; codes: readonly string[] }[] = [
  { title: 'Leasing and market', codes: ['leads', 'renewals', 'shortstays', 'screening', 'changes', 'market', 'experience', 'reputation', 'campus'] },
  { title: 'Money and capital', codes: ['opportunities', 'benchmarks', 'assurance', 'payments', 'addons', 'contracts', 'capital', 'close', 'tax', 'cash', 'deals', 'agreements', 'openings', 'fees', 'supplychain'] },
  { title: 'Residents and buildings', codes: ['movedays', 'assignments', 'deposits', 'utilities', 'energy', 'condition', 'requests', 'programmes', 'network', 'access'] },
  { title: 'People and risk', codes: ['people', 'risk', 'emergencies', 'licences', 'conduct', 'accommodations', 'sharedservices', 'controls'] },
]

export interface ReviewItem { reviewCode: string; title: string; subtitle: string }

/** The reviews matching the words typed, by area, keeping the order given within an area. An area with nothing in it is left out. */
export function reviewGroups<T extends ReviewItem>(reviews: readonly T[], find: string): { title: string; reviews: T[] }[] {
  const words = find.trim().toLowerCase().split(/\s+/).filter(Boolean)
  const shown = reviews.filter((r) => words.every((w) => `${r.title} ${r.subtitle}`.toLowerCase().includes(w)))
  const placed = new Set(AREAS.flatMap((a) => a.codes))
  return [
    ...AREAS.map((a) => ({ title: a.title, reviews: shown.filter((r) => a.codes.includes(r.reviewCode)) })),
    { title: 'Other', reviews: shown.filter((r) => !placed.has(r.reviewCode)) },
  ].filter((g) => g.reviews.length > 0)
}
