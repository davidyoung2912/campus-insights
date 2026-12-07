import type { MascotPose } from './mascotPoses'

const found = import.meta.glob('../../assets/mascot/*.webp', { eager: true, query: '?url', import: 'default' }) as Record<string, string>

/** Pose name to hashed asset URL, built from the files in `src/assets/mascot`. */
export const MASCOT_URLS = Object.fromEntries(Object.entries(found).map(([path, url]) => [path.split('/').pop()?.replace('.webp', ''), url])) as Record<MascotPose, string>
