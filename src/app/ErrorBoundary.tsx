import { Component, type ReactNode } from 'react'
import { RefreshCw, RotateCcw } from '../shared/ui/icons'

interface Props {
  children: ReactNode
}

interface State {
  error: Error | null
}

/** Keeps a failure in one screen from blanking the whole app and says what to do next. Real copy and reporting arrive with the shell (Phase 4a). */
export class ErrorBoundary extends Component<Props, State> {
  state: State = { error: null }

  static getDerivedStateFromError(error: Error): State {
    return { error }
  }

  render() {
    if (!this.state.error) return this.props.children
    return (
      <main className="page" role="alert">
        <h1>Something went wrong</h1>
        <p>Reload the page. If it keeps happening, tell the person who runs this demo.</p>
        <p>
          <button type="button" className="btn btn--primary" onClick={() => location.reload()}><RefreshCw aria-hidden="true" focusable="false" className="btn__icon" />Reload</button>{' '}
          <button type="button" className="btn btn--secondary" onClick={() => this.setState({ error: null })}><RotateCcw aria-hidden="true" focusable="false" className="btn__icon" />Try again</button>
        </p>
      </main>
    )
  }
}
