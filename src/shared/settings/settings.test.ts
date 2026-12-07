import { describe, expect, it } from 'vitest'
import { DEFAULT_SETTINGS, SETTINGS_KEY, loadSettings, normalizeSettings, saveSettings, settingsToAttributes, themeColorFor } from './settings'

const memory = (initial?: string) => {
  const data = new Map<string, string>(initial === undefined ? [] : [[SETTINGS_KEY, initial]])
  return { getItem: (k: string) => data.get(k) ?? null, setItem: (k: string, v: string) => void data.set(k, v) }
}

describe('normalizeSettings', () => {
  it('keeps valid values', () => {
    const s = { textSize: 'large', theme: 'dark', contrast: 'high', reduceMotion: true }
    expect(normalizeSettings(s)).toEqual(s)
  })

  it('falls back field by field on bad data', () => {
    expect(normalizeSettings({ textSize: 'huge', theme: 7, contrast: null, reduceMotion: 'yes' })).toEqual(DEFAULT_SETTINGS)
    expect(normalizeSettings({ textSize: 'large' })).toEqual({ ...DEFAULT_SETTINGS, textSize: 'large' })
    expect(normalizeSettings(null)).toEqual(DEFAULT_SETTINGS)
    expect(normalizeSettings('text')).toEqual(DEFAULT_SETTINGS)
  })
})

describe('load and save', () => {
  it('round-trips', () => {
    const store = memory()
    const s = { ...DEFAULT_SETTINGS, textSize: 'xlarge' as const, contrast: 'high' as const }
    expect(saveSettings(s, store)).toBe(true)
    expect(loadSettings(store)).toEqual(s)
  })

  it('survives corrupt stored text, missing storage and refused writes', () => {
    expect(loadSettings(memory('{not json'))).toEqual(DEFAULT_SETTINGS)
    expect(loadSettings(null)).toEqual(DEFAULT_SETTINGS)
    expect(saveSettings(DEFAULT_SETTINGS, null)).toBe(false)
    expect(saveSettings(DEFAULT_SETTINGS, { setItem: () => { throw new Error('quota') } })).toBe(false)
  })
})

describe('settingsToAttributes', () => {
  it('resolves auto against the device and maps motion', () => {
    expect(settingsToAttributes(DEFAULT_SETTINGS, true)['data-theme']).toBe('dark')
    expect(settingsToAttributes(DEFAULT_SETTINGS, false)['data-theme']).toBe('light')
    expect(settingsToAttributes({ ...DEFAULT_SETTINGS, theme: 'light' }, true)['data-theme']).toBe('light')
    expect(settingsToAttributes({ ...DEFAULT_SETTINGS, reduceMotion: true }, false)['data-motion']).toBe('reduced')
    expect(settingsToAttributes(DEFAULT_SETTINGS, false)['data-motion']).toBe('full')
  })

  it('picks the browser chrome colour', () => {
    expect(themeColorFor('dark')).toBe('#020215')
    expect(themeColorFor('light')).toBe('#003595')
  })
})
