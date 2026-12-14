import type { HudsonPose } from './hudsonPoses'

const found = import.meta.glob('../../assets/hudson/*.webp', { eager: true, query: '?url', import: 'default' }) as Record<string, string>

/** Pose name to hashed asset URL, built from the files in `src/assets/hudson` (the round logo is not a pose). */
export const HUDSON_URLS = Object.fromEntries(
  Object.entries(found).map(([path, url]) => [path.split('/').pop()?.replace('.webp', ''), url]).filter(([name]) => name !== 'campus-living'),
) as Record<HudsonPose, string>
