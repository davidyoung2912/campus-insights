import { useMutation, useQueryClient } from '@tanstack/react-query'
import { use, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { createScenario } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ScenarioRequest, ToolResultData, ToolRunRequest } from '../../../shared/api/types'
import type { ToolContext } from '../../../shared/tools/toolContext'
import type { Tool } from '../../../shared/tools/toolModel'
import { Button } from '../../../shared/ui/Button'
import { Field } from '../../../shared/ui/Field'
import { Compass, Copy, ListChecks, Save, StickyNote } from '../../../shared/ui/icons'
import { AskWinstonContext } from '../../../shared/winston/askContext'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { actionTitle, resultText, scenarioRequest, winstonQuestion } from '../logic/handoffs'

interface Props {
  tool: Tool
  context: ToolContext
  request: ToolRunRequest
  data: ToolResultData
  asOf: string | null
  onOpenTool: (code: string) => void
}

/** What can be done with the result on show. Each step leads to the screen or endpoint that already does it; the tool itself changes nothing. */
export function Handoffs({ tool, context, request, data, asOf, onOpenTool }: Props) {
  const { user } = useWorkspace()
  const permissions = user?.permissions ?? []
  const navigate = useNavigate()
  const ask = use(AskWinstonContext)
  const question = winstonQuestion(tool.code)
  const [said, setSaid] = useState('')
  const copy = () => {
    // Over plain http (not localhost) there is no clipboard.
    if (!navigator.clipboard) { setSaid('Copying needs an https or localhost address.'); return }
    void navigator.clipboard.writeText(resultText(tool.title, context.line, data, asOf)).then(() => setSaid('Copied, with how it was worked out.'), () => setSaid('The result could not be copied.'))
  }
  return (
    <section className="stack" aria-label="Next steps">
      <ul className="winston-chips">
        <li><Button variant="secondary" className="btn--small" onClick={copy}><Copy aria-hidden="true" /> Copy result</Button></li>
        {permissions.includes('ACTIONS.WRITE') && (
          <li><Button variant="secondary" className="btn--small" onClick={() => void navigate('/work', { state: { draftAction: actionTitle(tool.title, context.line) } })}><ListChecks aria-hidden="true" /> Create an action</Button></li>
        )}
        {context.propertyId && permissions.includes('PORTFOLIO.READ') && (
          <li><Button variant="secondary" className="btn--small" onClick={() => onOpenTool('notes')}><StickyNote aria-hidden="true" /> Add a note</Button></li>
        )}
        {ask && question && (
          <li><Button variant="secondary" className="btn--small" onClick={() => ask({ question })}><Compass aria-hidden="true" /> Ask Winston</Button></li>
        )}
      </ul>
      <p role="status" className="muted">{said}</p>
      {tool.code === 'whatif' && <SaveScenario build={(name) => scenarioRequest(name, request, data)} />}
    </section>
  )
}

function SaveScenario({ build }: { build: (name: string) => ScenarioRequest | null }) {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const [name, setName] = useState('')
  const [problem, setProblem] = useState<string>()
  const save = useMutation({
    mutationFn: createScenario,
    onSuccess: () => { setName(''); return client.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'forecast-scenarios') }) },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    const body = build(name)
    setProblem(body ? undefined : name.trim() ? 'All three numbers are needed.' : 'Give the scenario a name.')
    if (body) save.mutate(body)
  }
  // The server writes these two for the reader.
  const failed = save.isError && (isApiError(save.error) && (save.error.code === 'invalid' || save.error.code === 'conflict') ? save.error.message : 'The scenario was not saved. Try again.')
  return (
    <form className="stack tool-card" onSubmit={submit} noValidate>
      <Field label="Scenario name" error={problem} autoComplete="off" maxLength={100} value={name} onChange={(e) => { setName(e.target.value); save.reset() }} />
      <div><Button type="submit" variant="secondary" className="btn--small" disabled={save.isPending}><Save aria-hidden="true" /> Save as scenario</Button></div>
      <p role="status" className="muted">{save.isSuccess ? 'Saved. It is listed under Scenarios on Analysis.' : failed || ''}</p>
    </form>
  )
}
