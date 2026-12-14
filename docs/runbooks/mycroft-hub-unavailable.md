# Live updates are not arriving (Mycroft)

**You know:** a finding appears only after a refresh or a few seconds late, or Delivery shows no live connections while people are signed in.

**Check**
1. Mycroft, Delivery: the live connection count. Zero with people signed in means browsers cannot hold the connection.
2. A proxy or load balancer in front of the API must allow WebSockets (or long polling) on `/hubs/mycroft` and must not buffer them.
3. Is the access token expiring? A connection closes at token expiry and reconnects through the cookie refresh; a person whose refresh fails is signed out.
4. Mycroft, Configuration: is the Delivery stage paused? A paused Delivery sends no hint.

**Do:** fix the proxy path or resume Delivery. Nothing is lost while hints are down: every person's change cursor (`GET /mycroft/changes`) returns what they missed, and the bell and Alerts read it on a timer. Do not tell people a finding is missing; tell them it may be a few seconds late.

**Confirm:** Delivery shows live connections again and a Simulator scenario appears on another signed-in browser without a refresh.

**Practice:** turn the proxy's WebSocket support off in a test environment and confirm the timer fallback still shows the finding.
