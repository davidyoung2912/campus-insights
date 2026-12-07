import { MASCOT_URLS } from './mascotUrls'
import type { MascotPose } from './mascotPoses'

/** The owl in one of its poses. Decorative by default (empty alt); pass `label` only when the picture says something the text next to it does not. */
export function Mascot({ pose, size = 160, className, label }: { pose: MascotPose; size?: number; className?: string; label?: string }) {
  return <img className={className} src={MASCOT_URLS[pose]} alt={label ?? ''} width={size} height={size} loading="lazy" decoding="async" />
}
