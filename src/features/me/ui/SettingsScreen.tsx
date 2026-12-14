import { useState } from 'react'
import { useSettings } from '../../../shared/hooks/useSettings'
import { TEXT_SIZES, type TextSize } from '../../../shared/design/textSize'
import type { ContrastChoice, ThemeChoice } from '../../../shared/settings/settings'
import { resetTips } from '../../../shared/tips/tips'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Settings, RotateCcw } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useResetViews } from '../../../shared/widgets/ui/useViewPrefs'
import { useResetSections } from '../../../shared/sections/useSectionPrefs'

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

/** Display settings: text size, theme, contrast and motion. They are kept on this device only and apply at once. */
export default function SettingsScreen() {
  const [settings, update] = useSettings()
  const [tipsReset, setTipsReset] = useState(false)
  const resetSections = useResetSections()
  const resetViews = useResetViews()
  return (
    <>
      <PageHeader title="Display settings" subtext="Text size, colours and motion on this device" icon={Settings} back />
      <div className="page">
        <Card>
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
          <h2>Page sections</h2>
          <p className="muted">Long pages are grouped under headings you can collapse and reorder. Your choices follow you to other devices. Reset puts every page back to its usual order, all open.</p>
          <Button icon={RotateCcw} variant="secondary" disabled={resetSections.isPending} onClick={() => resetSections.mutate()}>Reset page sections</Button>
          {resetSections.isSuccess && <p role="status">Every page is back to its usual sections.</p>}
          {resetSections.isError && <p role="alert">That was not saved. Try again.</p>}
          <h2>Chart and table views</h2>
          <p className="muted">Charts keep a filter for this visit only, unless you choose Remember for this chart. Tables remember their columns, and any view you saved or chose to remember. Reset forgets all of them, including saved table views and the one that opens first.</p>
          <Button icon={RotateCcw} variant="secondary" disabled={resetViews.isPending} onClick={() => resetViews.mutate()}>Reset all chart and table views</Button>
          {resetViews.isSuccess && <p role="status">Every chart and table is back to its usual view.</p>}
          {resetViews.isError && <p role="alert">That was not saved. Try again.</p>}
        </Card>
      </div>
    </>
  )
}
