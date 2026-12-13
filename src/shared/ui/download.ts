/** Hands a file the server built to the browser as a download. */
export function saveBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = fileName
  a.style.display = 'none'
  document.body.appendChild(a) // some browsers ignore a click on a link that is not in the page
  a.click()
  a.remove()
  // Revoking at once can cut the download short (an empty or broken file) in some browsers, so give it time to start.
  window.setTimeout(() => URL.revokeObjectURL(url), 10_000)
}
