import { Layers, LayoutGrid, House, Rocket, type LucideIcon } from '../../../../shared/ui/icons'
import { SITE_ICONS } from '../../ui/siteIcons'

export const SUITE_ICONS: Readonly<Record<string, LucideIcon>> = { ...SITE_ICONS, '': House, apps: LayoutGrid, platform: Layers, next: Rocket }
