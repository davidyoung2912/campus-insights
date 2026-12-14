import { useState } from 'react'
import { useSettings } from '../hooks/useSettings'
import { TEXT_SIZES, type TextSize } from '../design/textSize'
import type { ContrastChoice, ThemeChoice } from '../settings/settings'
import { resetTips } from '../tips/tips'
import { Button } from './Button'
import { RotateCcw } from './icons'

const SIZE_LABELS: Record<TextSize, string> = { standard: 'Standard', large: 'Large', xlarge: 'Extra large' }
const THEMES: readonly { value: ThemeChoice; label: string }[] = [
  { value: 'auto', label: 'Match my device' },
  { value: 'light', label: 'Light' },
  { value: 'dark', label: 'Dark' },
]
const CONTRASTS: readonly { value: ContrastChoice; label: string }[] = [
  { value: 'standard', label: 'Standard' },
  { value: 'high', label: 'High contrast' },
]

/** The device display choices both products share: text size, theme, contrast, motion and tips. Kept on this device only and applied at once. */
export function DisplayControls() {
  const [settings, update] = useSettings()
  const [tipsReset, setTipsReset] = useState(false)
  return (
    <>
      <fieldset>
        <legend>Text size</legend>
        {TEXT_SIZES.map((s) => (
          <label key={s} className="choice"><input type="radio" name="text-size" checked={settings.textSize === s} onChange={() => update({ textSize: s })} /><span>{SIZE_LABELS[s]}</span></label>
        ))}
      </fieldset>
      <fieldset>
        <legend>Theme</legend>
        {THEMES.map((o) => (
          <label key={o.value} className="choice"><input type="radio" name="theme" checked={settings.theme === o.value} onChange={() => update({ theme: o.value })} /><span>{o.label}</span></label>
        ))}
      </fieldset>
      <fieldset>
        <legend>Contrast</legend>
        {CONTRASTS.map((o) => (
          <label key={o.value} className="choice"><input type="radio" name="contrast" checked={settings.contrast === o.value} onChange={() => update({ contrast: o.value })} /><span>{o.label}</span></label>
        ))}
      </fieldset>
      <label className="choice">
        <input type="checkbox" checked={settings.reduceMotion} onChange={(e) => update({ reduceMotion: e.target.checked })} />
        <span>Reduce motion</span>
      </label>
      <p className="muted">Your device's own motion setting always applies as well.</p>
      <h2>Tips</h2>
      <p className="muted">Each page shows a few short tips until you press Got It!. Reset brings them all back.</p>
      <Button icon={RotateCcw} variant="secondary" onClick={() => { resetTips(); setTipsReset(true) }}>Reset tips</Button>
      {tipsReset && <p role="status">Tips are back on every page.</p>}
    </>
  )
}
