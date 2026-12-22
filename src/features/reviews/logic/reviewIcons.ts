import { Package, ListChecks, Network, KeyRound, Wifi, Accessibility, Gavel, ThumbsUp, CalendarPlus, MessageSquare, Tags, Building2, Sofa, FileCheck, Leaf, Siren, FileText, Handshake, Wallet, Receipt, CalendarRange, Truck, CreditCard, PiggyBank, DoorOpen, ArrowLeftRight, BadgeCheck, Coins, CalendarClock, Inbox, CalendarCheck, ClipboardCheck, Gauge, Landmark, MapPin, Megaphone, ShieldCheck, ShoppingCart, Users, type LucideIcon } from '../../../shared/ui/icons'

const ICONS: Readonly<Record<string, LucideIcon>> = {
  supplychain: Package, controls: ListChecks, sharedservices: Network, access: KeyRound, network: Wifi, accommodations: Accessibility, conduct: Gavel, reputation: ThumbsUp, programmes: CalendarPlus, requests: MessageSquare, fees: Tags, openings: Building2, condition: Sofa, licences: FileCheck, energy: Leaf, emergencies: Siren, agreements: FileText, deals: Handshake, cash: Wallet, tax: Receipt, movedays: CalendarClock, shortstays: CalendarRange, addons: Truck, payments: CreditCard, deposits: PiggyBank, assignments: DoorOpen, changes: ArrowLeftRight, screening: BadgeCheck, assurance: Coins, renewals: CalendarClock, leads: Inbox, contracts: ShoppingCart, utilities: Gauge, market: MapPin, experience: Megaphone, capital: Landmark, close: CalendarCheck, people: Users, risk: ShieldCheck,
}

export const reviewIcon = (code: string): LucideIcon => ICONS[code] ?? ClipboardCheck
