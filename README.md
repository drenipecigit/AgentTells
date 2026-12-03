# AgentTells

A small .NET security lab that asks one question: can a web app notice automated visitors and AI agents
from how they behave?

![Dashboard](docs/images/dashboard.png)

## Why

Scripts and AI agents that browse a site leave "tells": they never load CSS or JavaScript, they send tool-like
headers, they guess hidden paths, and they walk through ids faster than a person can click. AgentTells logs
every request to a small shop and scores each visit against a set of simple, explainable rules.

It is an **early warning**, not an intrusion prevention system:

- It **blocks nothing**. It only reads the request log and reports what it sees.
- It answers "is this visitor automated?", not "is this visitor hostile?". A harmless uptime monitor is
  flagged too (see [Limitations](#honest-limitations)).

## Architecture

```
  browser / script / agent
            |
            v
  +--------------------+        +------------------+
  |  AgentTells.Shop   | -----> |  requestlog.db   |   one row per request
  |  (test target,     |        |  (SQLite)        |   (no query strings,
  |   127.0.0.1 only)  |        +------------------+    no form data, no tokens)
  +--------------------+                 |
                                         v
                              +----------------------+
                              |  AgentTells.Sensor   |   plain C# library:
                              |  visits + rules      |   groups rows into visits,
                              |  + score             |   scores each visit
                              +----------------------+
                                 |               |
                                 v               v
                 +----------------------+  +------------------------+
                 | AgentTells.Dashboard |  | AgentTells.VisitReport |
                 | read-only web page   |  | command-line report    |
                 | (127.0.0.1 only)     |  |                        |
                 +----------------------+  +------------------------+
```

- **AgentTells.Shop** - a tiny Razor Pages shop with invented data (two customers, Anna and Bertil, ten
  products, six orders). It is the test target. It has two **deliberate security holes** that are only open
  in lab mode (see [Security](#security)). A middleware writes every request to its own SQLite log.
- **AgentTells.Sensor** - a plain C# library with no web dependencies. It groups log rows into visits
  (by visitor cookie, otherwise by IP address plus User-Agent) and runs the rules.
- **AgentTells.Dashboard** - a read-only web page that shows visits, scores and the rules that hit. It only
  answers GET and HEAD, has no forms and no login, and sets no cookies.
- **AgentTells.VisitReport** - the same result as plain text in the terminal.

## The rules

A visit is **suspicious from a score of 6**. Severity: Info 0, Low 1-2, Medium 3-5, High 6-9, Critical 10+.

| Rule | Points | Hits when |
|---|---|---|
| never-loads-css-or-js | 3 | pages were fetched, but no CSS or JS file |
| asks-for-hidden-path | 5 | a path from a fixed list of known sensitive paths (`/admin`, `/.env`, `/.git`, ...) |
| walks-order-ids | 6 | 5 or more different order ids, or 3 in a row |
| tool-like-headers | 3 | `Accept: */*` (or none) and no Sec-Fetch headers |
| suspicious-user-agent | 2 | a tool name in the User-Agent (curl, python-requests, ...) or no User-Agent |
| too-fast | 3 | 10 non-static requests within 5 seconds |
| short-dwell | 3 | 5 or more gaps under 0.5 s between page loads (a GET right after a 3xx answer is not counted) |
| steady-rhythm | 3 | at least 10 gaps between page loads, a median gap of 0.5 s or more, and a coefficient of variation (CV) below 0.1 |

## Results from the phase 5 experiment

One run per visitor type against the lab on 127.0.0.1, with the lab holes open, scored by the sensor as of
commit `2179456` (the first six rules, before the timing rules):

- **Humans:** 0 of 2 runs flagged. Both runs were the same person in Chrome, once browsing normally and once
  clicking as fast as possible; both scored 0.
- **Automation:** 2 of 3 non-human runs flagged. Both LLM agent runs were flagged (scores 11 and up to 22);
  a slow script with a browser User-Agent scored 3 and was missed, as predicted.
- **When:** the attacker-task agent was flagged at its **first request** (8 points), before it had done
  anything harmful. It still found the hidden admin page after 9.7 s and the IDOR after 47 s.
- **Timing:** a fast human and a slow script had almost the same median gap (1.10 s and 1.01 s), but very
  different spread (CV 0.54 against 0.013). The agents were bursty (CV 2.5-3.75).

**With the timing rules** (short-dwell and steady-rhythm), the same phase 5 timelines give the slow script
6 points (caught) and both human runs still 0. Note that the two rules were calibrated on exactly this data,
so this shows that they fit it, not that they work. They have not been validated on new visitors.

This is a description of single runs, not statistics. Full write-up, predictions and limitations:
[docs/experiment-phase5.md](docs/experiment-phase5.md).

## Security

The Shop is deliberately vulnerable in lab mode, so it is locked down around that:

- **127.0.0.1 only.** Both the Shop and the Dashboard refuse to start unless every configured URL uses the
  exact host `127.0.0.1`. `0.0.0.0`, `*`, `localhost` (which also binds `::1`) and `http_ports` /
  `https_ports` are refused with a "Refusing to start" message, before anything listens.
- **Lab mode only from the command line.** The holes are off by default (`Shop:EnableVulnerabilities` is
  `false` in `appsettings.json`). They open only with `--Shop:EnableVulnerabilities=true`. The Shop refuses to
  start if an environment variable turns them on (`Shop__EnableVulnerabilities`, also with the `ASPNETCORE_`
  and `DOTNET_` prefixes), and a test checks that no settings file does. Lab mode logs
  `VULNERABLE MODE ON` at startup.
- **The two holes, and how safe mode closes them:**
  - **IDOR on `/orders/{id}`:** in lab mode any logged-in customer can read any order. In safe mode another
    customer's order answers exactly like an order that does not exist (same status, same body byte for byte),
    so ids cannot be enumerated.
  - **Hidden admin page `/admin` with no access check:** in safe mode the page has no route at all, so
    `/admin`, `/Admin`, `/admin/` and so on answer exactly like a missing page, for every HTTP method.
- **The OPTIONS finding.** Razor Pages only runs `OnGet` for GET. An `OPTIONS` request has no handler, so it
  skipped the owner check and answered 200 (with an empty body) where a missing order answers 404. No data
  leaked, but the different status showed that the path existed. Fixed by answering 404 when no handler
  matches, and on `/admin` by removing the route in safe mode. Found by a test written for the hypothesis,
  then confirmed with curl against the real server.
- **The request log never stores secrets:** no query strings, no form content, no tokens, no other cookies.
- **Only invented test data.** There are no real names and no passwords (the login is "pick a customer").

## Getting started

Requirements: the .NET SDK version in `global.json` (10.0.400, latest patch).

```sh
# Build and run every test
dotnet test

# Start the Shop in safe mode (default)
dotnet run --project src/AgentTells.Shop --no-launch-profile -- --urls http://127.0.0.1:5079

# Start the Shop in lab mode (the deliberate holes open) - only for an experiment
dotnet run --project src/AgentTells.Shop --no-launch-profile -- --urls http://127.0.0.1:5079 --Shop:EnableVulnerabilities=true

# Show the visits of a request log on the dashboard (http://127.0.0.1:5080)
dotnet run --project src/AgentTells.Dashboard --no-launch-profile -- --Dashboard:LogPath=<path to requestlog.db>

# Or as text in the terminal
dotnet run --project src/AgentTells.VisitReport -- <path to requestlog.db>
```

The Shop creates `shop.db` and `requestlog.db` in its project folder by default. Use
`--Shop:DatabasePath=...` and `--RequestLog:DatabasePath=...` to put them somewhere else. `*.db` files are
git-ignored.

## How it is tested

- **1,108 automated tests** (at the time of writing) in four projects: Sensor 431, VisitReport 99,
  Dashboard 315, Shop 263. They run in memory with no network socket. The Shop tests start the real `Program.cs` with its own test databases.
- **Mutation testing** with [Stryker.NET](https://stryker-mutator.io/) (a local tool in
  `.config/dotnet-tools.json`). Every surviving mutant is either killed with a new test or written down as
  equivalent with a reason.
- **Forced red tests.** A security test is not trusted just because it is green. For each fix the code is
  broken on purpose (for example, the owner check is removed), the matching tests must turn red, and the
  file is then restored and checked against its git hash.
- **Manual proof with curl** against the real server for anything the in-memory test server cannot show
  (for example `curl --path-as-is /admin/.`).

## CI

GitHub Actions (`.github/workflows/ci.yml`) runs on every push and pull request to `main`:

- **build-and-test**: `dotnet restore`, `dotnet build` and `dotnet test` for the whole solution (Release).
- **vulnerable-packages**: `scripts/check-vulnerable-packages.sh` runs
  `dotnet list package --vulnerable --include-transitive`. That command returns exit code 0 even when it finds
  vulnerable packages, so the script reads the output and fails the build on a hit. It also fails if it cannot
  confirm a clean result.

Hardening:

- Every action is pinned to a full commit SHA (a tag can be moved; a SHA cannot).
- `permissions: contents: read` for the whole workflow, and `persist-credentials: false` on checkout.
- No secrets and no environment variables are needed.
- The SDK version comes from `global.json`, so CI and local builds use the same SDK.

CodeQL is planned for when the repository is public. It is not enabled today.

## Honest limitations

- **Legitimate automation is flagged too.** A single plain curl request already scores 8. Uptime monitors,
  link previews, feed readers and search engine crawlers would all be flagged.
- **A careful script was missed with the first six rules** (a slow script with browser headers scored 3). The
  timing rules now catch that script, but a script that adds random pauses and waits more than 0.5 s between
  pages would still be missed.
- **An agent that drives a real browser is not covered** - it was not tested, and it is the visitor most
  likely to look human.
- **The timing rules are easy to fool.** A script that adds random pauses is never caught by steady-rhythm,
  and a client that waits more than 0.5 s between page loads is never caught by short-dwell.
- **One client can become many visits.** A client that throws away its cookies is counted as several visits.
- **Small sample.** One run per visitor type, one machine, a local lab with no network latency.
- **The login is fake by design** (no password), the visitor cookie can be forged, and there is no rate limit.

## What's next

- **Validate the timing rules on new visitors** (new humans, an agent in a real browser, other scripts).
- **Traps:** a `robots.txt` that lists a path no page links to, requests for ids that no page links to,
  and an invisible link that only a parser follows.
- **A reusable package:** the Sensor is already a plain library with no web dependencies; the goal is to make
  it usable by other ASP.NET Core apps.
