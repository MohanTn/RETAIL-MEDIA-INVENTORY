# Contributing to Retail Media Availability Engine

## CI Pipeline Overview

Every pull request targeting `main` runs the following required status checks before merge is permitted:

| Status Check Name | Trigger | Blocks Merge |
|---|---|---|
| `Build & Test (sqlite)` | Every PR + push to `main` | Yes |
| `Code Format Check` | Every PR + push to `main` | Yes |

Additional jobs run **only on push to `main`** (informational, do not block PRs):

| Job | Purpose |
|---|---|
| `Security Scan (Trivy + CodeQL + SBOM)` | Container vuln scan, C# SAST, SBOM generation |
| `Performance Tests (NBomber)` | Load test harness validation + artifact capture |
| `Publish NuGet Packages` | Publishes Core, EntityFramework, Client to NuGet.org |

---

## Setting Up Branch Protection (Repository Admins)

> **Critical:** The required status check names must match **exactly** — including the matrix value in parentheses.

### Option A — GitHub UI

1. Go to **Settings → Branches → Add branch protection rule**.
2. Branch name pattern: `main`
3. Enable: **Require a pull request before merging**
4. Enable: **Require status checks to pass before merging**
5. Search and add these exact required status check names:
   - `Build & Test (sqlite)` ← note the matrix value in parentheses
   - `Code Format Check`
6. Enable: **Require branches to be up to date before merging** (prevents TOCTOU race conditions)
7. Enable: **Do not allow bypassing the above settings**
8. Enable: **Restrict who can push to matching branches** (admins only)
9. Click **Create** / **Save changes**.

### Option B — GitHub CLI (`gh`)

```bash
gh api \
  --method PUT \
  repos/{owner}/{repo}/branches/main/protection \
  --field required_status_checks='{"strict":true,"contexts":["Build & Test (sqlite)","Code Format Check"]}' \
  --field enforce_admins=true \
  --field required_pull_request_reviews='{"dismiss_stale_reviews":true,"required_approving_review_count":1}' \
  --field restrictions=null
```

Replace `{owner}/{repo}` with `MohanTn/git-github.com-MohanTn-RETAIL-MEDIA-INVENTORY`.

---

## Required GitHub Secrets

| Secret | Used By | Description |
|---|---|---|
| `NUGET_API_KEY` | `publish-nuget` job | NuGet.org API key with push permissions |

### Rotating `NUGET_API_KEY`

1. Go to [nuget.org/account/apikeys](https://www.nuget.org/account/apikeys) and generate a new key scoped to the `RetailMedia.AvailabilityEngine.*` package glob.
2. Go to **Settings → Secrets and variables → Actions** and update `NUGET_API_KEY`.
3. The old key should be immediately revoked on NuGet.org after the secret is updated.

---

## Code Quality Gates

### Formatting

All code must pass `dotnet format` before merging. To check locally:

```bash
dotnet format RetailMedia.AvailabilityEngine.sln --verify-no-changes
```

To fix formatting automatically:

```bash
dotnet format RetailMedia.AvailabilityEngine.sln
```

### Code Coverage

Line and branch coverage must both be **≥ 80%**. Coverage is calculated across
`Tests.Unit` and `Tests.Integration` combined against the production assemblies.

To check coverage locally:

```bash
dotnet test --collect:"XPlat Code Coverage" --results-directory ./coverage
dotnet tool install --global dotnet-reportgenerator-globaltool
reportgenerator -reports:"./coverage/**/*.xml" -targetdir:./coverage-report -reporttypes:Html
open ./coverage-report/index.html
```

---

## SHA-Pinned Actions

All third-party GitHub Actions in `.github/workflows/ci.yml` are pinned to their full
40-character commit SHA to guard against supply-chain attacks (e.g. the tj-actions/changed-files
incident, March 2025).

To refresh stale SHA pins after upstream action releases:

```bash
npx pinact run .github/workflows/ci.yml
```

---

## Performance Tests

The `Tests.Performance` project (NBomber) contains load tests marked `[Fact(Skip = ...)]`
by default because they require a running API endpoint.

To run full load tests against a staging environment:

1. Remove the `Skip` attribute from `AvailabilityLoadTests.cs`.
2. Set environment variables:
   ```bash
   export PERF_BASE_URL=https://staging.your-domain.com
   export PERF_API_KEY=<staging api key>
   export PERF_PLACEMENT_ID=<uuid of a real placement>
   ```
3. Run: `dotnet test tests/RetailMedia.AvailabilityEngine.Tests.Performance -c Release`
