/** The marketing manager's pages (LSG16): slugs and tabs. Every figure, warning and check is the server's (LeasingMarketingService.cs and LeasingMarketingRules.cs). */
export const MARKETING_SLUGS = {
  content: 'property-content-publishing-workflow',
  registry: 'campaign-and-lead-source-registry',
  landing: 'campaign-landing-page-builder',
  spend: 'demand-spend-and-pacing-view',
  quality: 'qualified-lead-quality-scorecard',
  experiments: 'creative-and-message-experiment-manager',
  listings: 'property-listing-quality-monitor',
  referral: 'referral-and-university-channel-toolkit',
  reputation: 'reputation-and-feedback-theme-monitor',
  preferences: 'audience-and-message-preference-rules',
  calendar: 'campaign-calendar-and-cross-property-coordination',
  pack: 'marketing-attribution-and-executive-pack',
} as const

export type MarketingPage = keyof typeof MARKETING_SLUGS

export const MARKETING_TABS: Readonly<Record<MarketingPage, 'content' | 'campaigns' | 'spend' | 'audience'>> = {
  content: 'content', landing: 'content', listings: 'content', registry: 'campaigns', experiments: 'campaigns', calendar: 'campaigns', referral: 'campaigns',
  spend: 'spend', pack: 'spend', quality: 'audience', reputation: 'audience', preferences: 'audience',
}

export const PACING_WORDS: Readonly<Record<string, string>> = { ON: 'On plan', OVER: 'Above plan', UNDER: 'Below plan', NO_DATA: 'No spend loaded' }

export const money = (v: number) => `$${Math.round(v).toLocaleString('en-US')}`

/** The address a lead form sends back, so the server knows which campaign and title a visitor came from. */
export function landingPropertyRoute(propertyId: string, code: string, variant: string | null | undefined): string {
  const q = new URLSearchParams({ property: propertyId, c: code })
  if (variant) q.set('v', variant)
  return `/leasing/property?${q.toString()}`
}
