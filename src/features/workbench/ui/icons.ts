import { BookOpen, ClipboardCheck, Eye, History, Inbox, MessageSquare, Radar, Telescope, type LucideIcon } from '../../../shared/ui/icons'
import type { BenchDrawer } from '../domain/sample'

export const ICONS: Record<BenchDrawer, LucideIcon> = { work: Inbox, case: History, watch: Eye, signals: Radar, context: BookOpen, explore: Telescope, brief: ClipboardCheck, collaborate: MessageSquare }
