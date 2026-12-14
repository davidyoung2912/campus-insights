import insights from '../../assets/campus-insights-signin.webp'
import insightsSmall from '../../assets/campus-insights-small.webp'
import living from '../../assets/campus-living-512.webp'
import livingSmall from '../../assets/campus-living-small.webp'
import type { ProductId } from './product'

/** The one place the product marks are chosen: the 512 px mark for pages, the 192 px one for corner slots. */
export const PRODUCT_LOGOS: Readonly<Record<ProductId, { logo: string; small: string }>> = {
  insights: { logo: insights, small: insightsSmall },
  living: { logo: living, small: livingSmall },
}
