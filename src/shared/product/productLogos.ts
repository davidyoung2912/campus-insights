import insights from '../../assets/campus-insights-signin.webp'
import insightsSmall from '../../assets/campus-insights-small.webp'
import living from '../../assets/campus-living-512.webp'
import livingSmall from '../../assets/campus-living-small.webp'
import type { ProductId } from './product'

/**
 * The one place the product marks are chosen: the 512 px mark for pages, the 192 px one for corner slots. Family, Crew, Leasing and Connect borrow Campus Living's
 * marks until their own arrive (each carries `placeholderArt` in the brand table; replace the two imports below and clear the flag).
 */
export const PRODUCT_LOGOS: Readonly<Record<ProductId, { logo: string; small: string }>> = {
  insights: { logo: insights, small: insightsSmall },
  living: { logo: living, small: livingSmall },
  family: { logo: living, small: livingSmall },
  crew: { logo: living, small: livingSmall },
  leasing: { logo: living, small: livingSmall },
  connect: { logo: living, small: livingSmall },
}
