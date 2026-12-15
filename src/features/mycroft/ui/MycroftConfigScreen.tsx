import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { Settings } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useMycroftConfiguration } from '../hooks/useMycroft'
import { byGroup, sourceLabel } from '../logic/consoleModel'
import { SettingControl } from './SettingControl'

/** Mycroft's settings: the kill switches an administrator can flip now, and everything else with where its value comes from. */
export default function MycroftConfigScreen() {
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const config = useMycroftConfiguration()
  if (!allowed) {
    return (
      <>
        <PageHeader title="Mycroft configuration" subtext="Settings and switches" icon={Settings} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>Mycroft is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const d = config.data?.data
  const appsOff = d ? byGroup(d.items, 'APPS').filter((i) => i.value === 'false') : []
  const paused = d ? byGroup(d.items, 'MYCROFT_SWITCHES').filter((i) => i.value === 'true') : []
  return (
    <>
      <PageHeader title="Mycroft configuration" subtext="Settings, and where each value comes from" icon={Settings} back />
      <div className="page">
        {config.isPending && <p role="status">Loading the settings&hellip;</p>}
        {config.isError && <Banner kind="danger" title="The settings could not be loaded">Try again shortly.</Banner>}
        {d && (
          <>
            {appsOff.length > 0 && <Banner kind="warning" title={appsOff.length === 1 ? 'A Campus app is switched off' : appsOff.length + ' Campus apps are switched off'}>Its people see a plain message and cannot use it. Switch it back on below when you are ready.</Banner>}
            {paused.length > 0 && <Banner kind="warning" title={paused.length === 1 ? 'A Mycroft stage is paused' : paused.length + ' Mycroft stages are paused'}>Nothing that stage does is happening. Resume it below when you are ready.</Banner>}
            <section aria-labelledby="cfg-switches" className="page__section">
              <h3 id="cfg-switches">Stage switches</h3>
              <p className="muted">Pause a stage to stop its work without stopping Mycroft. A paused stage still reports in, so the overview shows it alive. Each change is audited and takes effect within a few seconds.</p>
              {byGroup(d.items, 'MYCROFT_SWITCHES').map((i) => <SettingControl key={i.code} item={i} canEdit={d.canEdit} kinds={d.proposalKinds} />)}
            </section>
            <section aria-labelledby="cfg-apps" className="page__section">
              <h3 id="cfg-apps">Campus apps</h3>
              <p className="muted">Switch an app off to turn its people away with a plain message: Family, Crew, Connect and signed-in Leasing calls, and Leasing's public pages. Staff in Campus Insights are not affected and nothing is deleted. Each change is audited and takes effect within a few seconds.</p>
              {byGroup(d.items, 'APPS').map((i) => <SettingControl key={i.code} item={i} canEdit={d.canEdit} kinds={d.proposalKinds} />)}
            </section>
            <section aria-labelledby="cfg-file" className="page__section">
              <h3 id="cfg-file">Set in the server configuration</h3>
              <p className="muted">These need a configuration change and a restart. They are shown here so you can see what is running; the values are untuned starting points for the demonstration.</p>
              <Card>
                <div style={{ overflowX: 'auto' }}>
                  <table>
                    <thead><tr><th scope="col">Setting</th><th scope="col">Value</th><th scope="col">Comes from</th></tr></thead>
                    <tbody>
                      {byGroup(d.items, 'MYCROFT_FILE').map((i) => (
                        <tr key={i.code}><th scope="row">{i.title}<br /><span className="muted">{i.description}</span></th><td>{i.value}</td><td>{sourceLabel(i.source)}</td></tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </Card>
            </section>
            <p className="muted"><MycroftArt pose="mycroft-checklist" size={48} /> Winston&apos;s switches are on the Winston tab.</p>
          </>
        )}
      </div>
    </>
  )
}
