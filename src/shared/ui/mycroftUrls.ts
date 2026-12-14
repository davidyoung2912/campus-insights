import type { MycroftPose } from './mycroftPoses'

const found = import.meta.glob('../../assets/mycroft/*.webp', { eager: true, query: '?url', import: 'default' }) as Record<string, string>

/** Picture name to hashed asset URL, built from the files in `src/assets/mycroft`. */
export const MYCROFT_URLS = Object.fromEntries(Object.entries(found).map(([path, url]) => [path.split('/').pop()?.replace('.webp', ''), url])) as Record<MycroftPose, string>
