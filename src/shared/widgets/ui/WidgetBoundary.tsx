import { Component, type ReactNode } from 'react'
import { Banner } from '../../ui/Banner'

interface Props { children: ReactNode }
interface State { failed: boolean }

/** One widget that throws while drawing shows its own error and leaves the rest of the page working. */
export class WidgetBoundary extends Component<Props, State> {
  state: State = { failed: false }

  static getDerivedStateFromError(): State {
    return { failed: true }
  }

  render() {
    if (!this.state.failed) return this.props.children
    return (
      <div className="widget">
        <Banner kind="danger" title="This section could not be shown">The rest of the page still works. Reload to try again.</Banner>
      </div>
    )
  }
}
