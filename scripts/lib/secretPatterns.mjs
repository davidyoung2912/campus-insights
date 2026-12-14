// Patterns for the offline secret scan (npm run secrets:check). Pure, so the gate test can check them with built samples.
// This is a second line of defence beside gitleaks in CI: it runs on a laptop with no network, over tracked files only.

const PREFIX = (a, b) => a + b // keeps a literal key prefix from appearing whole in this file

export const PATTERNS = [
  { id: 'anthropic-key', re: new RegExp(`${PREFIX('sk-', 'ant-')}[A-Za-z0-9_-]{20,}`) },
  { id: 'generic-sk-key', re: new RegExp(`\\b${PREFIX('sk-', '')}[A-Za-z0-9]{32,}\\b`) },
  { id: 'aws-access-key', re: new RegExp(`\\b${PREFIX('AK', 'IA')}[0-9A-Z]{16}\\b`) },
  { id: 'github-token', re: /\bgh[pousr]_[A-Za-z0-9]{36,}\b/ },
  { id: 'slack-token', re: /\bxox[baprs]-[A-Za-z0-9-]{10,}\b/ },
  { id: 'private-key-block', re: new RegExp(`-----BEGIN (?:[A-Z]+ )?PRIVATE ${PREFIX('KE', 'Y')}-----`) },
  { id: 'jwt', re: /\beyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\b/ },
  // A connection string with a literal password (key=value with no spaces, as in a connection string; code that assigns a variable is not one). Placeholders in angle brackets, braces or env references are fine.
  { id: 'connection-password', re: /\b(?:Password|Pwd)=(?![<{$%]|\s|;|"|'|unused|\*)[^;'"\s]{6,}/i },
  // The API's manual-deploy constants (Program.cs) are filled in only on the publishing machine; committed, they must be empty.
  { id: 'remote-override', re: /Remote(?:JwtSigningKey|ConnectionString|AnthropicApiKey)Override\s*=\s*"[^"]+"/ },
]

/** Text that marks a line as a known harmless sample. */
export const ALLOW_MARKER = 'secrets:allow'

/** Findings in one file's text: line number and pattern id. A line carrying the allow marker is skipped. The matched text itself is never returned. */
export function scanText(text) {
  const found = []
  text.split('\n').forEach((line, i) => {
    if (line.includes(ALLOW_MARKER)) return
    for (const { id, re } of PATTERNS) if (re.test(line)) found.push({ line: i + 1, id })
  })
  return found
}
