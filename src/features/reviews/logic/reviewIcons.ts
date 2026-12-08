import { CalendarCheck, ClipboardCheck, Gauge, Landmark, MapPin, Megaphone, ShieldCheck, ShoppingCart, Users, type LucideIcon } from '../../../shared/ui/icons'

const ICONS: Readonly<Record<string, LucideIcon>> = {
  contracts: ShoppingCart, utilities: Gauge, market: MapPin, experience: Megaphone, capital: Landmark, close: CalendarCheck, people: Users, risk: ShieldCheck,
}

export const reviewIcon = (code: string): LucideIcon => ICONS[code] ?? ClipboardCheck
