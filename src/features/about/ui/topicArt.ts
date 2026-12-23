import type { MascotPose } from '../../../shared/ui/mascotPoses'
import { Search, Building2, Coins, Gauge, KeyRound, Landmark, Lightbulb, FlaskConical, Workflow, type LucideIcon } from '../../../shared/ui/icons'

export const TOPIC_ICONS: Readonly<Record<string, LucideIcon>> = {
  'work-middle': KeyRound, money: Coins, costs: Landmark, residents: Building2, records: Search, planners: Lightbulb, worth: Gauge, rehearse: FlaskConical, walkthroughs: Workflow,
}

export const TOPIC_POSES: Readonly<Record<string, MascotPose>> = {
  'work-middle': 'checklist', money: 'calculating', costs: 'analyzing', residents: 'wave', records: 'searching', planners: 'presenting', worth: 'upward-trend', rehearse: 'graphs',
}
