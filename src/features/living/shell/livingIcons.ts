import { Banknote, Building2, ArrowLeftRight, CalendarCheck, CircleCheck, CircleUser, ClipboardCheck, DoorOpen, Handshake, House, KeyRound, ListChecks, Receipt, Truck, Users, Wallet, Wrench, type LucideIcon } from '../../../shared/ui/icons'

/**
 * The icon for each tab, by the server's tab key (the key is a contract with `LivingStageCatalog.cs`; `src/gates/living.test.ts` checks every key has one).
 * A tab the client does not know falls back to a tick, so a new server tab still draws.
 */
export const LIVING_TAB_ICONS: Readonly<Record<string, LucideIcon>> = {
  home: House,
  me: CircleUser,
  'pre-arrival-get-ready': ListChecks,
  'pre-arrival-roommates': Users,
  'pre-arrival-arrival': DoorOpen,
  'move-in-inspect': ClipboardCheck,
  'move-in-settle-in': House,
  'move-in-access': KeyRound,
  'daily-pay': Wallet,
  'daily-fix': Wrench,
  'daily-building': Building2,
  'community-events': CalendarCheck,
  'community-roommates': Users,
  'community-neighbours': Handshake,
  'renewal-offer': Receipt,
  'renewal-group': Users,
  'renewal-compare': ArrowLeftRight,
  'move-out-checklist': ListChecks,
  'move-out-deposit': Banknote,
  'move-out-wrap-up': Truck,
}

export const livingTabIcon = (key: string): LucideIcon => LIVING_TAB_ICONS[key] ?? CircleCheck
