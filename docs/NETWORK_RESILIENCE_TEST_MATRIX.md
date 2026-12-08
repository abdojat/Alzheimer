# Network Resilience Test Matrix

## Executed

| Scenario | Result |
|---|---|
| Server integration reconnect | Passed |
| Invalid reconnect credential | Passed |
| Concurrent resume | Passed |
| Private/public snapshot recovery | Passed |
| Match paused against gameplay commands | Passed |
| Web unit/production/type checks | Passed |
| Browser ordinary-turn reconnection lifecycle test | 2 targeted scenarios passed |

## Not executed

The following require external/network tooling or a physical test environment:

- 100/300/500/1,000 ms latency.
- Variable jitter and restricted bandwidth.
- 1%, 5% and 10% packet loss.
- Short/repeated interruptions and Wi-Fi/mobile-data transitions.
- Server-forced and WebSocket-close reconnection.
- Lost acknowledgments and duplicate application messages.
- Reconnect immediately before grace expiry.
- Browser tab suspension refresh recovery under a real server.
- Android lifecycle and process termination recovery.

## Required fault checks

Each check must verify no duplicate draw, penalty, swap, ability, turn, score or
match start, and no hidden-card disclosure. Recovery time and retry count must
remain bounded.
