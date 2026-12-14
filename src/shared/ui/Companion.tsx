import { PRODUCTS, type ProductId } from '../product/product'
import { useProduct } from '../product/useProduct'
import { OWL_FOR, HUDSON_FOR, type CompanionPose } from './companionPoses'
import { HUDSON_URLS } from './hudsonUrls'
import { MASCOT_URLS } from './mascotUrls'

/**
 * The product's companion in a semantic pose: the owl in Campus Insights, Hudson in Campus Living. The one place the picture is chosen. Decorative by default
 * (empty alt); pass `label` only when the picture says something the text next to it does not. `Mascot` keeps working unchanged for the owl alone.
 */
export function Companion({ pose, size = 160, className, label, product }: { pose: CompanionPose; size?: number; className?: string; label?: string; product?: ProductId }) {
  const fromPath = useProduct().id
  const src = PRODUCTS[product ?? fromPath].companion === 'hudson' ? HUDSON_URLS[HUDSON_FOR[pose]] : MASCOT_URLS[OWL_FOR[pose]]
  return <img className={className} src={src} alt={label ?? ''} width={size} height={size} loading="lazy" decoding="async" />
}
