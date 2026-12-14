import { PRODUCTS, type ProductId } from '../product/product'
import { PRODUCT_LOGOS } from '../product/productLogos'

/**
 * The product mark (Campus Insights unless `product` says otherwise). The one place the images are used, so they can be swapped in one edit. `small` is the 192 px
 * version for corner slots (the app's top bar and left rail, and the About site's header); the default is the 512 px mark for the sign-in page.
 */
export function Logo({ className, size = 512, decorative, small, product = 'insights' }: { className?: string; size?: number; decorative?: boolean; small?: boolean; product?: ProductId }) {
  const logos = PRODUCT_LOGOS[product]
  return <img className={className} src={small ? logos.small : logos.logo} alt={decorative ? '' : PRODUCTS[product].name} width={size} height={size} />
}
