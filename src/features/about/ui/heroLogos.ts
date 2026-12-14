import overviewLogo from '../../../assets/logos/campus-insights-overview-logo.webp'
import storyLogo from '../../../assets/logos/story-logo.webp'
import architectureLogo from '../../../assets/logos/architecture-logo.webp'
import intelligenceLogo from '../../../assets/logos/intelligence-logo.webp'
import entrataLogo from '../../../assets/logos/entrata-logo.webp'
import products from '../../../assets/logos/products-logo.webp'
import tools from '../../../assets/logos/tools-logo.webp'
import insightCharts from '../../../assets/logos/insight-charts-logo.webp'
import mycroft from '../../../assets/logos/mycroft-logo.webp'
import winston from '../../../assets/logos/winston-logo.webp'
import teamwork from '../../../assets/logos/teamwork-logo.webp'
import roles from '../../../assets/logos/roles-logo.webp'
import value from '../../../assets/logos/value-logo.webp'
import tryIt from '../../../assets/logos/try-it-logo.webp'
import trust from '../../../assets/logos/trust-logo.webp'
import security from '../../../assets/logos/security-logo.webp'
import insightsStatus from '../../../assets/logos/campus-insights-status-logo.webp'
import welcomeHome from '../../../assets/logos/welcome-home-logo.webp'
import livingStatus from '../../../assets/logos/campus-living-status-logo.webp'
import livingPrivacy from '../../../assets/logos/campus-living-privacy-logo.webp'
import livingTry from '../../../assets/logos/campus-living-try-it-logo.webp'
import community from '../../../assets/logos/community-logo.webp'
import moveOut from '../../../assets/logos/move-out-logo.webp'
import guarantors from '../../../assets/logos/parents-guarantors-logo.webp'
import moveIn from '../../../assets/logos/move-in-logo.webp'
import maintenance from '../../../assets/logos/maintenance-logo.webp'
import mailPackages from '../../../assets/logos/mail-packages-logo.webp'

/** The badge each About page shows in its banner, chosen by page. Campus Living pages with no matching badge keep Hudson in a pose. */
export const HERO_LOGOS = {
  overview: overviewLogo, story: storyLogo, architecture: architectureLogo, intelligence: intelligenceLogo, entrata: entrataLogo, product: products, tools, mycroft, charts: insightCharts, assistant: winston, together: teamwork, roles, value, demo: tryIt, trust, security, status: insightsStatus,
  livingOverview: welcomeHome, livingJourney: moveIn, livingFix: maintenance, livingLoop: mailPackages,
  livingCommunity: community, livingRenew: moveOut, livingGuarantors: guarantors, livingTry, livingPrivacy, livingStatus,
} as const
