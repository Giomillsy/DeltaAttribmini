# DeltaAttribMini — Weekend Crash Project (5 hours, C# first contact)
## Portfolio-vs-Benchmark PnL Attribution (not trade markouts)

Goal
- In ~5 hours, build a tiny but realistic “portfolio vs benchmark PnL attribution” system in C# that forces:
  - LINQ-heavy transformations (GroupBy/Join/Select/Aggregate)
  - async/await + CancellationToken (“long call → resume once data arrives”)
  - gRPC (service-to-service calls + client)
  - Docker (containerise services)
- This is practice only. The goal is Monday readiness: you can read/modify LINQ + async + gRPC C# code.

Key Real-World Behaviour To Simulate (what the senior quant described)
- Attribution systems constantly call slow dependencies (DB / warehouse / remote pricing service).
- In C#, you `await` slow I/O and the method continues (“callback/continuation”) when the data returns.
- This project must contain at least one intentionally slow dependency and show the server resuming after await.

What you will build (2 gRPC services + 1 client)
1) DataProvider (gRPC server; intentionally slow)
- Returns time series data required for attribution:
  - portfolio holdings (weights or quantities) over time
  - benchmark holdings (weights) over time
  - asset returns over time (or prices)
- Intentionally slow: delays to simulate DB queries / warehouse scans.

2) AttributionEngine (gRPC server)
- On request, calls DataProvider asynchronously (awaits).
- Computes daily portfolio return, benchmark return, active return.
- Decomposes active return into intuitive components (allocation + selection), per sector (or per asset if time permits).
- Aggregates results and returns an AttributionReport.

3) ClientReplay (console client)
- Calls AttributionEngine.GetAttribution.
- Optional: makes many concurrent calls to see that server remains responsive under slow dependencies.

Attribution Model (simple, standard, but correct enough)
We will do a Brinson-style attribution with a minimal setup.

Universe
- Assets belong to exactly one Sector (e.g. Tech, Financials, Energy).
- For each day t:
  - Portfolio weights per asset: wP(a,t)
  - Benchmark weights per asset: wB(a,t)
  - Asset return: r(a,t)

Compute sector-level returns (weight-normalised inside each sector)
- Sector portfolio weight:     WP(s,t) = sum_{a in s} wP(a,t)
- Sector benchmark weight:     WB(s,t) = sum_{a in s} wB(a,t)

- Sector portfolio return:     RP(s,t) = (sum_{a in s} wP(a,t) * r(a,t)) / max(WP(s,t), eps)
- Sector benchmark return:     RB(s,t) = (sum_{a in s} wB(a,t) * r(a,t)) / max(WB(s,t), eps)

Total daily returns
- Portfolio return:  RP(t) = sum_s WP(s,t) * RP(s,t)
- Benchmark return:  RB(t) = sum_s WB(s,t) * RB(s,t)
- Active return:     RA(t) = RP(t) - RB(t)

Brinson decomposition per sector (daily)
- Allocation(s,t) = (WP(s,t) - WB(s,t)) * (RB(s,t) - RB(t))
- Selection(s,t)  = WB(s,t) * (RP(s,t) - RB(s,t))
- Interaction(s,t)= (WP(s,t) - WB(s,t)) * (RP(s,t) - RB(s,t))   (optional; include if time)
- Active(s,t) ≈ Allocation + Selection (+ Interaction)

Report
- For a date range, sum across days:
  - totalPortfolioReturn (sum of RP(t) or compound if you want; summing is fine for practice)
  - totalBenchmarkReturn
  - totalActiveReturn
  - bySector: totalAllocation, totalSelection (and interaction if included)
  - topContributors: sectors sorted by abs(activeContribution)

Notes
- This is classic “portfolio vs benchmark” performance attribution (high-level).
- It’s mathematically light but structurally realistic: join datasets, group by sector/date, aggregate.

Non-goals (explicitly cut)
- No corporate actions, FX, transaction costs, multi-currency
- No “true” compounding; linear daily summation is acceptable (document it)
- No database (in-memory deterministic generation)

Tech Stack
- .NET 8
- gRPC (Grpc.AspNetCore + Grpc.Tools)
- LINQ (System.Linq)
- async/await + CancellationToken (critical)
- Docker (Dockerfile per service; docker compose recommended)

Repo Layout
/delta-attrib-mini
  /proto
    dataprovider.proto
    attribution.proto
  /src
    /DataProvider      (gRPC server)
    /AttributionEngine (gRPC server)
    /ClientReplay      (console client)
  /deploy
    Dockerfile.DataProvider
    Dockerfile.AttributionEngine
    docker-compose.yml
  README.md

gRPC Contracts (must implement)
1) DataProvider service

Service: DataProviderService
rpc GetAttributionInputs(InputsQuery) returns (InputsReply);

InputsQuery fields
- startDate (YYYY-MM-DD string or google.protobuf.Timestamp at midnight UTC)
- endDate
- portfolioId (string)
- benchmarkId (string)

InputsReply contains repeated rows for:
- AssetMeta: assetId, sector
- Holding: date, assetId, weight, ownerType (PORTFOLIO or BENCHMARK)
- AssetReturn: date, assetId, return

Important: Intentionally slow behaviour
- In GetAttributionInputs:
  - await Task.Delay(800ms, ct)
  - then return deterministic data

2) AttributionEngine service

Service: AttributionService
rpc GetAttribution(AttributionQuery) returns (AttributionReport);

AttributionQuery fields
- startDate
- endDate
- portfolioId
- benchmarkId
- topN (int32)

AttributionReport fields (suggestion)
- totalPortfolioReturn
- totalBenchmarkReturn
- totalActiveReturn
- repeated DailySummary (optional)
- repeated SectorAttributionRow rows

SectorAttributionRow fields
- sector
- allocation
- selection
- interaction (optional)
- activeContribution (= allocation + selection (+ interaction))

Implementation Requirements (learning targets)
LINQ targets (must hit)
- Join holdings with returns (by date + assetId)
- GroupBy (date, sector) and GroupBy (date) to compute RB(t)
- Select projections into intermediate rows
- Sum / Count / OrderByDescending / Take
- ToDictionary / ToLookup to keep code readable

async targets (must hit)
- In AttributionEngine.GetAttribution:
  - await a gRPC call to DataProvider (this is the core async scenario)
  - propagate CancellationToken to the gRPC call
- In DataProvider.GetAttributionInputs:
  - await Task.Delay to simulate slowness (and respect CT)

gRPC targets (must hit)
- service-to-service gRPC call:
  - AttributionEngine calls DataProvider
- client-to-service gRPC call:
  - ClientReplay calls AttributionEngine

Docker targets (must hit)
- Run DataProvider and AttributionEngine in containers via docker compose.

5-Hour Build Plan (do in this order)
Phase 0 — 20 minutes: bootstrap
- dotnet new sln
- dotnet new grpc -n DataProvider
- dotnet new grpc -n AttributionEngine
- dotnet new console -n ClientReplay
- Add proto files and codegen stubs
- Confirm services run

Phase 1 — 60 minutes: DataProvider (slow dependency)
- Implement GetAttributionInputs:
  - deterministic universe: ~12 assets across 4 sectors
  - generate daily returns for N days (e.g. 20 trading days)
  - generate portfolio weights and benchmark weights per day
    - ensure weights sum to 1 for each ownerType per day
    - portfolio differs slightly from benchmark (active bets)
  - await Task.Delay(800ms, ct) to mimic slow warehouse query
- Validate DataProvider returns plausible data

Phase 2 — 110 minutes: AttributionEngine (async + LINQ core)
- Implement GetAttribution(query):
  1) await DataProvider.GetAttributionInputsAsync(..., ct)
  2) Build lookups:
     - sectorByAssetId
     - holdingsBy (ownerType, date)
     - returnsBy (date, assetId)
  3) Build per-asset daily rows by joining holdings and returns:
     - (date, ownerType, assetId, sector, weight, assetReturn)
  4) Compute per-sector stats per day (for portfolio and benchmark separately):
     - WP(s,t), WB(s,t)
     - numerators for RP(s,t), RB(s,t)
     - sector returns with division-by-eps guard
  5) Compute RB(t) (total benchmark return) per day:
     - RB(t) = sum_s WB(s,t) * RB(s,t)
  6) Compute per-sector allocation/selection/(interaction) per day using formulas above
  7) Sum across days to produce final SectorAttributionRow list
  8) Total returns:
     - RP(t) and RB(t) daily; sum to totals
  9) Sort sectors by abs(activeContribution) and take topN

Phase 3 — 30 minutes: ClientReplay
- Call AttributionEngine.GetAttribution
- Print:
  - total portfolio vs benchmark vs active
  - per-sector allocation/selection/(interaction)
  - top N sectors

Optional (high-value demo, 15–20 mins if possible)
- Fire 10–30 concurrent GetAttribution calls:
  - await Task.WhenAll(...)
- This demonstrates the server is not thread-blocking while waiting for the slow DataProvider call.

Phase 4 — 40 minutes: Docker
- Write Dockerfiles for both services
- docker-compose up:
  - DataProvider
  - AttributionEngine (configured to call DataProvider by compose service name)
- Run ClientReplay locally against the containerised AttributionEngine

Phase 5 — 20 minutes: README polish
- How to run locally
- How to run via docker compose
- Example output
- Callout: “This project simulates slow upstream dependency; AttributionEngine awaits and resumes.”

Success Criteria (what “done” means)
- You can explain (concretely):
  - how AttributionEngine awaits a slow gRPC call and then continues execution
  - where CancellationToken propagates
  - how holdings and returns are joined and grouped with LINQ
  - how sector-level allocation/selection are computed
  - how to run both services in Docker

Stretch Goals (only if ahead)
- Add server streaming from AttributionEngine (StreamAttribution):
  - stream daily summaries or periodic recompute updates until client cancels
- Add Interaction term (if you skipped it)
- Replace “sum daily returns” with simple compounding (optional)

Practical notes for C# first timer
- Keep everything in memory; you’re learning patterns, not infra.
- Prefer small helper functions for:
  - building per-day sector stats
  - computing allocation/selection
- Don’t micro-optimise; aim for clarity and LINQ familiarity.

End Result
- By Monday, you’ll have touched the exact core patterns in that stack:
  - slow upstream call + await + continuation
  - LINQ-heavy join/group/aggregate pipelines
  - gRPC service-to-service communication
  - Dockerised services

