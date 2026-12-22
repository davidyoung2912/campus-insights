import { Building2, Compass, DoorOpen, FileText, CircleHelp, CircleUser, ClipboardCheck, House, ListChecks, MapPin, Receipt, Truck, Wallet, Wrench, CircleCheck, Banknote, BookOpen, ChartColumn, Handshake, HardHat, Megaphone, PencilRuler, Rocket, Scale, ShoppingCart, TriangleAlert, Users, type LucideIcon } from '../../../shared/ui/icons'

/** The icon of each tab, by tab key (the same keys are used by more than one app, so the app can override). Anything unknown draws a tick. */
const TAB_ICONS: Readonly<Record<string, LucideIcon>> = {
  home: House, me: CircleUser, money: Wallet, documents: FileText, 'move-in': DoorOpen, jobs: Wrench, turns: Truck, invoices: Receipt,
  tour: MapPin, ask: CircleHelp, apply: ClipboardCheck, obligations: ListChecks, projects: Building2, reports: FileText,
  reporting: ChartColumn, activity: Banknote, oversight: Scale, plan: PencilRuler, delivery: HardHat, handover: ClipboardCheck, start: Rocket, learning: BookOpen,
  application: ClipboardCheck, shared: Users, costs: Wallet, leads: Users, followup: ListChecks, desk: MapPin, quality: ChartColumn, today: MapPin, access: DoorOpen, outcomes: ClipboardCheck, closeout: CircleCheck,
  funnel: ChartColumn, team: Users, offers: Scale, recovery: PencilRuler, content: FileText, campaigns: Megaphone, spend: Banknote, audience: Users,
  household: Users, together: Handshake, arrival: DoorOpen, privacy: Scale, shift: ListChecks, events: Megaphone, field: MapPin, handoff: ClipboardCheck,
  service: Wrench, community: Users, performance: ChartColumn, packages: Truck, requests: TriangleAlert, log: FileText,
  journey: DoorOpen, resources: FileText, contact: CircleHelp, sharing: Scale, contacts: Users, changes: TriangleAlert, pass: ClipboardCheck,
  workforce: Users, browse: ShoppingCart, orders: Receipt, partners: Handshake, prepare: ListChecks, report: Megaphone, respond: TriangleAlert,
}

const OVERRIDES: Readonly<Record<string, LucideIcon>> = { 'leasing:home': Compass }

export const constituentTabIcon = (appId: string, key: string): LucideIcon => OVERRIDES[`${appId}:${key}`] ?? TAB_ICONS[key] ?? CircleCheck
