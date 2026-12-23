import { useEffect, useRef, useState } from 'react'
import type { ToolMemory } from '../../../shared/tools/toolMemory'

const RECENT_KEPT = 4

/** Which tool is open, kept with the drawer's memory, and the recently opened ones. */
export function useOpenTool(memory: ToolMemory) {
  const [openCode, setOpenCode] = useState<string | null>(() => memory.get<string | null>('open', null))
  const heading = useRef<HTMLHeadingElement>(null)
  const listed = useRef<string | null>(null)
  const moved = useRef(false)
  const recent = memory.get<readonly string[]>('recent', [])
  const show = (code: string | null) => {
    if (code) memory.set('recent', [code, ...recent.filter((c) => c !== code)].slice(0, RECENT_KEPT))
    moved.current = true
    listed.current = code ?? openCode
    memory.set('open', code)
    setOpenCode(code)
  }
  // After a person opens or leaves a tool, focus follows: to the tool's heading, or back to the button that opened it.
  useEffect(() => {
    if (!moved.current) return
    moved.current = false
    if (openCode) heading.current?.focus()
    else document.getElementById(`tool-${listed.current}`)?.focus()
  }, [openCode])
  return { openCode, show, heading, recent }
}
