import { appTools } from '../tools/toolModel'
import { Card } from '../ui/Card'
import { hudsonIntro, toolsIntro } from './hudsonIntro'

/** The two closing cards of every introduction outside Campus Insights: Hudson, and the Tools drawer beside the page. */
export function HudsonIntroCards({ appName }: { appName: string }) {
  return (
    <>
      <Card labelledBy="pi-hudson">
        <h2 id="pi-hudson">Hudson, your guide</h2>
        <ul>{hudsonIntro(appName).map((x) => <li key={x}>{x}</li>)}</ul>
      </Card>
      <Card labelledBy="pi-tools">
        <h2 id="pi-tools">Tools beside the page</h2>
        <ul>{toolsIntro(appTools().map((t) => t.title)).map((x) => <li key={x}>{x}</li>)}</ul>
      </Card>
    </>
  )
}
