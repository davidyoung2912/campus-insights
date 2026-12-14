import { ClipboardCheck, History, ListChecks, Megaphone, MessageCircleQuestion, type LucideIcon } from '../../../shared/ui/icons'

/** The picture for each kind of touchpoint. A kind the client does not know falls back to the megaphone. */
export const KIND_ICONS: Readonly<Record<string, LucideIcon>> = {
  NOTICE: Megaphone,
  STATUS_UPDATE: History,
  REQUEST: ListChecks,
  ACKNOWLEDGEMENT: ClipboardCheck,
  PULSE: MessageCircleQuestion,
}

export const FALLBACK_KIND_ICON: LucideIcon = Megaphone
