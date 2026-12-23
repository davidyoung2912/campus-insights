import { Bot, ChartColumn, Circle, CircleUser, HardHat, Handshake, House, Landmark, ListChecks, Megaphone, PiggyBank, Radar, Scale, ShoppingCart, Wrench, type LucideIcon, Telescope } from '../../shared/ui/icons'
import type { TabIcon } from '../routes/tabs'

/** The icon for each tab. */
export const TAB_ICONS: Readonly<Record<TabIcon, LucideIcon>> = { home: House, chart: ChartColumn, tasks: ListChecks, explore: Telescope, user: CircleUser, finance: Landmark, facilities: Wrench, marketing: Megaphone, procurement: ShoppingCart, development: HardHat, partnerships: Handshake, investor: PiggyBank, legal: Scale, mycroft: Radar, winston: Bot, circle: Circle }
