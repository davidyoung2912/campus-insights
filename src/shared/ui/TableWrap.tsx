import { useLayoutEffect, useRef, type ReactNode } from 'react'

/**
 * The frame for a plain `<table className="table">`. On a narrow screen each row stacks into labelled values (styles/widgets.css), so no column is lost off the right edge.
 * The labels are the table's own column headings, copied onto the cells here. Roles are set too, because a browser may stop treating a restyled table as one.
 */
export function TableWrap({ children }: { children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null)
  useLayoutEffect(() => {
    const wrap = ref.current
    if (!wrap) return
    const label = () => {
      for (const table of wrap.querySelectorAll('table.table')) {
        table.setAttribute('role', 'table')
        const heads = [...table.querySelectorAll('thead th')].map((th) => th.textContent?.trim() ?? '')
        for (const group of table.querySelectorAll('thead, tbody, tfoot')) group.setAttribute('role', 'rowgroup')
        for (const row of table.querySelectorAll('tr')) {
          row.setAttribute('role', 'row')
          for (const [i, cell] of [...row.children].entries()) {
            const inHead = row.parentElement?.tagName === 'THEAD'
            cell.setAttribute('role', inHead ? 'columnheader' : cell.tagName === 'TH' ? 'rowheader' : 'cell')
            if (!inHead) cell.setAttribute('data-label', heads[i] ?? '')
          }
        }
      }
    }
    label()
    // Rows can change without this component rendering again.
    const watch = new MutationObserver(label)
    watch.observe(wrap, { childList: true, subtree: true, characterData: true })
    return () => watch.disconnect()
  }, [])
  return <div ref={ref} className="table-wrap table-wrap--stack">{children}</div>
}
