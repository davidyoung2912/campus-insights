import { useSyncExternalStore } from 'react'
import { applyUpdate, subscribeUpdate, updateReady } from '../runtime/update'
import { Banner } from './Banner'
import { Button } from './Button'
import { RefreshCw } from './icons'

/** "A new version is ready": the person chooses when to switch, so nothing they are doing is lost. */
export function UpdateBanner() {
  const ready = useSyncExternalStore(subscribeUpdate, updateReady, () => false)
  if (!ready) return null
  return (
    <Banner kind="info" title="A new version is ready" action={<Button icon={RefreshCw} variant="secondary" onClick={applyUpdate}>Update now</Button>}>
      It downloaded in the background. Updating reloads the app.
    </Banner>
  )
}
