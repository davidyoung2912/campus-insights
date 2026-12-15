import { Suspense, useEffect, useRef, useState } from 'react'
import { useWide } from '../../../shared/hooks/useWide'
import { ToolIcon } from '../../../shared/tools/toolIcon'
import type { ToolsDrawerProps } from '../../../shared/tools/toolsSlot'
import { appTools } from '../../../shared/tools/toolModel'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { ArrowLeft, PencilRuler } from '../../../shared/ui/icons'
import { TOOL_VIEWS } from './toolViews'

const TOOLS = appTools()

/**
 * The tools drawer of the apps that have no Insights workspace (Living, Family, Crew, Leasing, Connect). It offers the Everyday tools that need nothing from an Insights page: the
 * calculator and the term clock. It calls no API and holds no data of its own.
 */
export default function EverydayToolDrawer({ memory, onClose }: ToolsDrawerProps) {
  const Frame = useWide() ? DockPanel : Dialog
  const [openCode, setOpenCode] = useState<string | null>(() => memory.get<string | null>('open', null))
  const heading = useRef<HTMLHeadingElement>(null)
  const listed = useRef<string | null>(null)
  const moved = useRef(false)
  const open = TOOLS.find((t) => t.code === openCode)
  const View = open ? TOOL_VIEWS[open.code] : undefined
  const show = (code: string | null) => { moved.current = true; listed.current = code ?? openCode; memory.set('open', code); setOpenCode(code) }
  // After a person opens or leaves a tool, focus follows: to the tool's heading, or back to the button that opened it.
  useEffect(() => {
    if (!moved.current) return
    moved.current = false
    if (openCode) heading.current?.focus()
    else document.getElementById(`tool-${listed.current}`)?.focus()
  }, [openCode])
  return (
    <Frame title="Tools" icon={PencilRuler} compact onClose={onClose}>
      <div className="stack tool-drawer">
        {open && View ? (
          <section className="stack" aria-labelledby="tool-open-h">
            <div className="tool-top">
              <h3 id="tool-open-h" ref={heading} tabIndex={-1} className="tool-name"><ToolIcon code={open.code} /> {open.title}</h3>
              <div className="tool-top__actions"><Button icon={ArrowLeft} variant="secondary" className="btn--small" onClick={() => show(null)}>All tools</Button></div>
            </div>
            <Suspense fallback={<p className="muted">Loading the tool…</p>}><View key={open.code} context={{ line: 'Everyday tools' }} memory={memory} tool={open} onOpenTool={show} /></Suspense>
          </section>
        ) : (
          <section aria-labelledby="tools-everyday">
            <div className="tool-group"><h3 id="tools-everyday">Everyday</h3></div>
            <ul className="tool-list">
              {TOOLS.map((t) => (
                <li key={t.code}>
                  <button type="button" id={`tool-${t.code}`} className="tool-list__item" onClick={() => show(t.code)}>
                    <span className="tool-list__title tool-name"><ToolIcon code={t.code} /> {t.title}</span>
                    <span className="muted">{t.summary}</span>
                  </button>
                </li>
              ))}
            </ul>
          </section>
        )}
      </div>
    </Frame>
  )
}
