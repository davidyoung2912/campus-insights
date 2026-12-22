import type { HudsonPose } from './hudsonPoses'
import type { MascotPose } from './mascotPoses'

/**
 * The semantic poses a screen asks the companion for. Each product maps them to its own picture (the owl for Campus Insights, Hudson for Campus Living),
 * so a screen says what it means and never which picture. The closest existing pose is used until a better one exists; a new picture is one entry here.
 */
export const COMPANION_POSES = ['wave', 'thumbs-up', 'thinking', 'idea', 'checklist', 'celebrate', 'notify', 'delivery', 'maintenance', 'hello', 'keys', 'box', 'relaxed', 'sorry', 'calendar'] as const
export type CompanionPose = (typeof COMPANION_POSES)[number]

export const HUDSON_FOR: Readonly<Record<CompanionPose, HudsonPose>> = {
  wave: 'waving', 'thumbs-up': 'thumbs-up', thinking: 'thinking', idea: 'idea', checklist: 'checklist', celebrate: 'celebrating', notify: 'notification', delivery: 'delivery',
  maintenance: 'maintenance', hello: 'hudson', keys: 'keys', box: 'moving-box', relaxed: 'relaxed', sorry: 'sorry', calendar: 'calendar',
}

export const OWL_FOR: Readonly<Record<CompanionPose, MascotPose>> = {
  wave: 'wave', 'thumbs-up': 'thumbs-up', thinking: 'thinking', idea: 'idea', checklist: 'checklist', celebrate: 'celebration', notify: 'surprised', delivery: 'checklist',
  maintenance: 'computer', hello: 'winston', keys: 'permissions', box: 'checklist', relaxed: 'upward-trend', sorry: 'surprised', calendar: 'checklist',
}

/** The companion pose that stands in for an owl pose, for a page written with owl poses but shown in an app with another companion. Unlisted poses say hello. */
export const COMPANION_FOR_MASCOT: Readonly<Partial<Record<MascotPose, CompanionPose>>> = {
  wave: 'wave', 'thumbs-up': 'thumbs-up', thinking: 'thinking', idea: 'idea', checklist: 'checklist', celebration: 'celebrate', surprised: 'notify',
}
