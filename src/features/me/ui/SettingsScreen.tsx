import { Button } from '../../../shared/ui/Button'
import { DisplayControls } from '../../../shared/ui/DisplayControls'
import { Card } from '../../../shared/ui/Card'
import { Settings, RotateCcw } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useResetViews } from '../../../shared/widgets/ui/useViewPrefs'
import { useResetSections } from '../../../shared/sections/useSectionPrefs'

/** Display settings: text size, theme, contrast and motion. They are kept on this device only and apply at once. */
export default function SettingsScreen() {
  const resetSections = useResetSections()
  const resetViews = useResetViews()
  return (
    <>
      <PageHeader title="Display settings" subtext="Text size, colours and motion on this device" icon={Settings} back />
      <div className="page">
        <Card>
          <DisplayControls />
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
