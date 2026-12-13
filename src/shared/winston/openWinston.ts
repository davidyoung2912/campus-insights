/** The one way a page asks the app frame to open Winston on this page (the frame listens). It carries nothing. */
export const OPEN_WINSTON_EVENT = 'winston:open'
export const openWinston = (): void => { window.dispatchEvent(new Event(OPEN_WINSTON_EVENT)) }
