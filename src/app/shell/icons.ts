import { ChartColumn, Circle, CircleUser, Compass, HardHat, Handshake, House, Landmark, ListChecks, Megaphone, Wrench, type LucideIcon } from '../../shared/ui/icons'
import type { TabIcon } from '../routes/tabs'

/** The icon for each tab. */
export const TAB_ICONS: Readonly<Record<TabIcon, LucideIcon>> = { home: House, chart: ChartColumn, tasks: ListChecks, explore: Compass, user: CircleUser, finance: Landmark, facilities: Wrench, marketing: Megaphone, development: HardHat, partnerships: Handshake, circle: Circle }
