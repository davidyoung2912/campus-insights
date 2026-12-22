import { appTools } from '../tools/toolModel'
import { helperName } from '../product/product'
import { useProduct } from '../product/useProduct'
import { Card } from '../ui/Card'
import { helperIntro, toolsIntro } from './helperIntro'

/** The two closing cards of every introduction outside Campus Insights: the app's helper, and the Tools drawer beside the page. */
export function HelperIntroCards({ appName }: { appName: string }) {
  const name = helperName(useProduct().id)
  return (
    <>
      <Card labelledBy="pi-helper">
        <h2 id="pi-helper">{name}, your guide</h2>
        <ul>{helperIntro(appName, name).map((x) => <li key={x}>{x}</li>)}</ul>
      </Card>
      <Card labelledBy="pi-tools">
        <h2 id="pi-tools">Tools beside the page</h2>
        <ul>{toolsIntro(appTools().map((t) => t.title)).map((x) => <li key={x}>{x}</li>)}</ul>
      </Card>
    </>
  )
}
