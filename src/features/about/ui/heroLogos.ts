import insightsEngine from '../../../assets/logos/insights-engine-logo.webp'
import executiveSummary from '../../../assets/logos/executive-summary-logo.webp'
import products from '../../../assets/logos/products-logo.webp'
import tools from '../../../assets/logos/tools-logo.webp'
import insightCharts from '../../../assets/logos/insight-charts-logo.webp'
import winston from '../../../assets/logos/winston-logo.webp'
import teamwork from '../../../assets/logos/teamwork-logo.webp'
import roles from '../../../assets/logos/roles-logo.webp'
import value from '../../../assets/logos/value-logo.webp'
import tryIt from '../../../assets/logos/try-it-logo.webp'
import trust from '../../../assets/logos/trust-logo.webp'
import security from '../../../assets/logos/security-logo.webp'
import technology from '../../../assets/logos/technology-logo.webp'
import hudson from '../../../assets/logos/hudson-logo.webp'
import moveIn from '../../../assets/logos/move-in-logo.webp'
import maintenance from '../../../assets/logos/maintenance-logo.webp'
import mailPackages from '../../../assets/logos/mail-packages-logo.webp'

/** The badge each About page shows in its banner, chosen by page. Campus Living pages with no matching badge keep Hudson in a pose. */
export const HERO_LOGOS = {
  overview: insightsEngine, story: executiveSummary, product: products, tools, charts: insightCharts, assistant: winston, together: teamwork, roles, value, demo: tryIt, trust, security, status: technology,
  livingOverview: hudson, livingJourney: moveIn, livingFix: maintenance, livingLoop: mailPackages,
} as const
