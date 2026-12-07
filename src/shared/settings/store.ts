import { DEFAULT_SETTINGS, loadSettings, saveSettings, settingsToAttributes, themeColorFor, type Settings } from './settings'

let current: Settings = loadSettings()
const listeners = new Set<() => void>()

export const getSettings = (): Settings => current

export function subscribeSettings(listener: () => void): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

/** Writes the settings to `<html>` before first render so there is no flash of the wrong size or theme. */
export function applySettings(root: HTMLElement = document.documentElement): void {
  const dark = typeof matchMedia === 'function' && matchMedia('(prefers-color-scheme: dark)').matches
  for (const [name, value] of Object.entries(settingsToAttributes(current, dark))) root.setAttribute(name, value)
  document.querySelector('meta[name="theme-color"]')?.setAttribute('content', themeColorFor(root.getAttribute('data-theme') ?? ''))
}

/** Changes some settings, saves them, applies them and tells subscribers. */
export function updateSettings(patch: Partial<Settings>): void {
  current = { ...current, ...patch }
  saveSettings(current)
  applySettings()
  listeners.forEach((l) => l())
}

/** Back to the defaults in memory and on the page (the caller has already emptied the stored copy). */
export function resetSettings(): void {
  current = { ...DEFAULT_SETTINGS }
  applySettings()
  listeners.forEach((l) => l())
}

/** Follows the device's light/dark switch while the person has chosen "auto". */
export function watchDeviceTheme(): () => void {
  if (typeof matchMedia !== 'function') return () => {}
  const query = matchMedia('(prefers-color-scheme: dark)')
  const onChange = () => { if (current.theme === 'auto') applySettings() }
  query.addEventListener('change', onChange)
  return () => query.removeEventListener('change', onChange)
}
