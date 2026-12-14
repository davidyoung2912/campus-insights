import { MYCROFT_URLS } from './mycroftUrls'
import type { MycroftPose } from './mycroftPoses'

/**
 * Mycroft in one of his pictures. Decorative by default (empty alt); pass `label` only when the picture says something the text next to it does not. Size is the width;
 * the pictures keep their own proportions (the "-together" ones are wide), so the height follows.
 */
export function MycroftArt({ pose, size = 160, className, label }: { pose: MycroftPose; size?: number; className?: string; label?: string }) {
  return <img className={className} src={MYCROFT_URLS[pose]} alt={label ?? ''} width={size} loading="lazy" decoding="async" style={{ height: 'auto' }} />
}
