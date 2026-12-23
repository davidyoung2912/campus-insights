import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import '@fontsource/figtree/latin-400.css'
import '@fontsource/figtree/latin-500.css'
import '@fontsource/figtree/latin-600.css'
import '@fontsource/figtree/latin-700.css'
import '@fontsource/figtree/latin-800.css'
import '../index.css'
import { scatterIconPhases } from '../shared/design/iconPhase'
import { applySettings, watchDeviceTheme } from '../shared/settings/store'
import App from './App.tsx'
import { ErrorBoundary } from './ErrorBoundary'
import { markUpdateReady } from '../shared/runtime/update'

// Settings go onto <html> before the first render, so there is no flash of the wrong theme or text size. Fonts load with font-display: swap.
applySettings()
watchDeviceTheme()
scatterIconPhases()

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ErrorBoundary>
      <App />
    </ErrorBoundary>
  </StrictMode>,
)
document.getElementById('boot')?.remove()

// Download new versions quietly and let the person choose when to switch.
if (import.meta.env.PROD) {
  void import('virtual:pwa-register').then(({ registerSW }) => {
    const update = registerSW({ onNeedRefresh: () => markUpdateReady(() => void update(true)) })
  })
}
