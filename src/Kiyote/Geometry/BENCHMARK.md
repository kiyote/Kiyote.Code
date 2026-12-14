# Benchmarks

## D3 refactor completion (2026-10-28)

The D3 performance/memory refactor is complete through `c2e7752`. No further
experiments are scheduled. The [completed refactor record](Kiyote.Geometry/DelaunayVoronoi/D3/REFACTOR.md)
summarizes the retained architecture, accepted/rejected outcomes and alternatives
closed without implementation.

The dated sections below are the historical evidence, not an active work queue.
O2's flat representation delivered the largest accepted runtime/retained-memory
gains; the scoped pooling, linear simplifier and later navigation variants were
removed after failing the performance gate. Explicit scalar squares remain
without a general speedup claim. Do not combine independent comparisons into a
cumulative improvement or compare runtime versions as though they were matched.
Final code validation: warning/error-free Release solution build, 486 unit tests
and 185 integration tests passed; existing fingerprint expectations unchanged.

## O1 legalization navigation: measured and rejected (2026-10-28)

Reference `ad343a0`, with identical expanded benchmark harnesses in the primary
and isolated reference worktrees. This experiment targets repeated triangle
navigation arithmetic, not the floating-point predicates or topology algorithm.
The host/runtime is now .NET 10.0.14 (SDK 11.0.100-rc.2.26504.105,
BenchmarkDotNet 0.15.8, i7-9700K); compare the matched runs below rather than
attributing differences from earlier .NET 10.0.13 results to this experiment.

### Untimed branch diagnostics

Temporary counters in the isolated reference counted each deterministic mesh
creation, including the profiler's validation/warmup creations. The repeated
rows were identical. Counter instrumentation was removed and the production
source verified identical to the reference before benchmarking; instrumented
elapsed times are not performance evidence.

| Fixture | Legalize calls | Loop iterations | No flip | Flip | Boundary | Hull repairs / visited hull entries | Maximum pending edges |
|---|---:|---:|---:|---:|---:|---:|---:|
| Irregular, 4,096 | 8,167 | 34,889 | 21,528 | 13,361 | 0 | 0 / 0 | 6 |
| Thin, 512 | 1,002 | 2,266 | 1,628 | 632 | 6 | 2 / 3 | 3 |
| Mostly hull, 128 | 125 | 645 | 264 | 260 | 121 | 60 / 1,234 | 5 |
| Sanitized accepted sites, 400 | 721 | 1,611 | 1,166 | 445 | 0 | 0 / 0 | 3 |

No stack growth occurred on these four fixtures; this does not remove the need
for the existing growable stack or its tests. No-flip iterations dominate the
irregular/thin/sanitized cases, while the all-hull case has substantial boundary
and repair activity. These are execution counts, not measured per-phase times.

### Candidates and correctness

The original navigation uses separate remainders for a halfedge's triangle
base, previous vertex and next vertex. Candidate 1 computes one remainder per
halfedge and uses the conditional previous/next idiom already used by the
Voronoi walk and adjacency builder. Candidate 2 selects a constant three-entry
wrap adjustment instead of selecting the resulting index. Both leave
coordinate loads, `InCircle`, link updates, pending-edge order and failures
unchanged. Neither introduces a helper, mutable shared state or managed storage.

Fresh non-tiered FullOpts disassembly on the same runtime shows 1,493 bytes for
the reference, 1,419 for candidate 1 and 1,473 for candidate 2. Strength-reduced
remainder multiply sequences fall from six to two, but both candidates introduce
conditional branches rather than eliminating all wrap-selection branches.
The stack-frame reservation stays at 248 bytes. This is diagnostic codegen
evidence, not a claim about normal tiered end-to-end speed.

Before any kernel edit, five SHA256 fingerprints were captured from the
reference: ordered triangles, reciprocal halfedges and hulls for the four
profile fixtures, plus a corpus of 128 seeded full-domain meshes of 3-1,016
sites (61,972 sites total). Those expectations are retained unchanged in
[DelaunatorOrderingRegressionTests](../../../test/Kiyote/Geometry/Kiyote.Geometry.IntegrationTests/DelaunayVoronoi/D3/DelaunatorOrderingRegressionTests.cs).
Both candidates passed these, the existing
eight full Voronoi fingerprints and exact mesh/diagram gates. The first
candidate also passed eight focused storage/stack tests.

The benchmark fixture now measures core creation and public Delaunay creation
alongside the existing Voronoi creation. Core input is the accepted-site
coordinate array with duplicate rejection enabled; public factories receive
the original input and sanitization flag. In particular, sanitized core
creation processes 400 sites, whereas public creation processes 40,000 inputs.
These are different scopes and must not be subtracted as a phase measurement.

### Equivalent-work measurements

Four serial suites ran in reference / candidate 1 / candidate 2 / reference
order. Each covered 22 cases, with two launches, four warmups, twelve measured
iterations and requested 300 ms iteration time. No agent-started builds, tests,
traces or other benchmarks overlapped the timed suites. Values are mean +/-
99.9% CI half-width, in microseconds:

| Workload | Reference 1 | Candidate 1 | Candidate 2 | Reference 2 |
|---|---:|---:|---:|---:|
| Delaunay grid, 400 | 70.60 +/- 1.081 | 69.16 +/- 1.971 | 77.83 +/- 2.598 | 67.38 +/- 2.019 |
| Voronoi grid, 400 | 257.73 +/- 1.316 | 256.20 +/- 6.436 | 249.80 +/- 7.137 | 249.68 +/- 6.500 |
| Delaunay grid, 40,000 | 17,165.44 +/- 214.145 | 16,046.70 +/- 241.608 | 16,427.18 +/- 344.957 | 16,341.93 +/- 366.409 |
| Voronoi grid, 40,000 | 37,364.26 +/- 596.133 | 39,927.01 +/- 1,763.476 | 34,704.02 +/- 950.104 | 36,889.16 +/- 1,086.428 |
| Voronoi create/consume, 400 | 416.96 +/- 5.780 | 424.88 +/- 11.066 | 406.53 +/- 9.262 | 392.34 +/- 7.772 |
| Voronoi create/consume, 4,096 | 4,694.39 +/- 110.619 | 4,731.07 +/- 116.452 | 4,484.80 +/- 114.899 | 4,438.30 +/- 138.183 |
| Irregular Voronoi, 4,096 | 4,239.01 +/- 84.795 | 4,788.59 +/- 120.500 | 4,775.34 +/- 116.512 | 4,508.55 +/- 200.980 |
| Irregular core, 4,096 | 1,609.27 +/- 41.476 | 1,673.61 +/- 42.228 | 1,740.40 +/- 25.567 | 1,477.46 +/- 14.393 |
| Irregular Delaunay, 4,096 | 1,677.96 +/- 48.038 | 1,724.96 +/- 31.065 | 1,807.16 +/- 28.594 | 1,580.19 +/- 42.979 |
| Mostly-hull Voronoi, 128 | 99.59 +/- 2.063 | 98.48 +/- 2.397 | 101.21 +/- 2.431 | 93.05 +/- 1.675 |
| Mostly-hull core, 128 | 22.70 +/- 0.452 | 21.82 +/- 0.374 | 20.70 +/- 0.522 | 22.12 +/- 0.935 |
| Mostly-hull Delaunay, 128 | 23.76 +/- 0.638 | 23.47 +/- 0.347 | 22.96 +/- 1.085 | 24.43 +/- 0.682 |
| Sanitized Voronoi | 495.16 +/- 10.897 | 505.02 +/- 20.015 | 486.83 +/- 19.766 | 504.41 +/- 14.418 |
| Sanitized core | 69.87 +/- 2.675 | 70.78 +/- 1.693 | 69.66 +/- 2.550 | 67.69 +/- 2.372 |
| Sanitized Delaunay | 565.26 +/- 59.171 | 566.71 +/- 13.139 | 548.04 +/- 59.647 | 498.72 +/- 44.537 |
| Thin Voronoi, 512 | 481.87 +/- 14.884 | 498.08 +/- 14.666 | 488.93 +/- 18.670 | 478.68 +/- 11.322 |
| Thin core, 512 | 119.28 +/- 2.454 | 124.30 +/- 2.234 | 130.59 +/- 3.546 | 118.68 +/- 5.851 |
| Thin Delaunay, 512 | 129.58 +/- 1.409 | 133.21 +/- 3.685 | 137.65 +/- 3.534 | 130.40 +/- 5.179 |
| Unchecked grid core, 400 | 59.21 +/- 1.165 | 57.47 +/- 1.158 | 59.45 +/- 2.719 | 59.00 +/- 2.085 |
| Unchecked grid core, 40,000 | 13,625.22 +/- 361.868 | 13,578.37 +/- 314.840 | 13,919.09 +/- 287.420 | 13,310.95 +/- 221.779 |
| Checked grid core, 400 | 67.39 +/- 4.947 | 63.08 +/- 2.248 | 62.85 +/- 1.686 | 63.32 +/- 1.728 |
| Checked grid core, 40,000 | 13,669.07 +/- 321.693 | 13,594.94 +/- 369.448 | 14,333.92 +/- 269.311 | 13,415.28 +/- 259.687 |

**Decision: reject both variants.** Reference runs themselves drift, so do not
assign a universal percentage to either variant. Candidate 2's irregular core
and Delaunay intervals are slower than both references with disjoint intervals;
its small-grid Delaunay also regresses. Some grid/all-hull cases improve, but
there is no reliable broad full-consumer win to offset those losses. Candidate
1 likewise does not establish a broad benefit. No logical managed allocation
is saved: e.g. irregular core stays 192.15 KB, thin core 24.09 KB and the
400-site full consumer 186.74 KB. Small large-workload B/op variation reflects
runtime/pool behavior, not changed output ownership or storage.

All candidate production changes were removed, with the original kernel
verified identical to `ad343a0`. No diagnostic counters or new navigation APIs
remain. The five ordering regressions and broader benchmark methods are
retained for subsequent experiments. Final restored-code validation passed a
warning/error-free Release solution build, 486 unit tests and 185 integration
tests; no old fingerprint expectation changed.

This closes the repeated-remainder navigation hypothesis without proving that
all core opportunities are exhausted. No further core experiment is scheduled.
Hull-repair traversal is concentrated on the all-hull fixture, so a reverse map
is not justified for general workloads by these counts. Smaller assembly alone
did not justify retaining the arithmetic rewrites.

Raw suites: `d3-o1-navigation-control`, `d3-o1-navigation-candidate`,
`d3-o1-navigation-refined`, `d3-o1-navigation-control-repeat`; branch records:
`d3-o1-branches-*`; clean FullOpts listings: `d3-o1-reference-clean-optimized.asm`,
`d3-o1-navigation-optimized.asm`, `d3-o1-navigation-refined-optimized.asm`.

## Post-O2/O3 profiling and next experiment (2026-10-27)

Retained production baseline `47e9766`: flat Voronoi storage plus explicit
squared-distance multiplication, with the rejected linked simplifier removed.
The Release solution build is warning/error-free; final restored-code checks
passed all 486 unit and 180 integration tests. Frozen fingerprint expectations
were not changed.

Four fresh, serial profiler processes used the existing deterministic fixtures
and `dotnet-trace --profile dotnet-sampled-thread-time,gc-verbose`. Iterations
were 3,000 irregular, 30,000 thin, 120,000 mostly-hull and 30,000 sanitized.
Exclusive top-18 and inclusive top-25 reports were collected. No agent-started
builds, tests or other traces overlapped these captures.

These are **sampled managed-thread-time reports, not CPU-cycle profiles**.
Whole-process denominators include finalizer/pool waits and runtime work;
inlining also attributes work to callers. For example, `GC.RunFinalizers`
accounts for 49.46% inclusive in irregular, `DynamicResolver.Finalize` for
43.47% exclusive in mostly-hull, and `Utilities.GetMemoryPressure` for 46.41%
exclusive in sanitized. These percentages do not establish that the named
methods consume that fraction of execution CPU. Traced elapsed times are not
used as benchmark timings.

Selected inclusive percentages of the whole sampled process:

| Fixture | Voronoi creation subtree | `CreateCore` subtree | Directed-edge set `Initialize` | Snapshot/conversion |
|---|---:|---:|---:|---:|
| Irregular, 4,096 sites | 50.30% | 16.45% | 5.79% | 1.97% |
| Thin, 512 sites | 99.52% | 38.31% | 32.42% | Not in top 25 |
| Mostly hull, 128 sites | 56.22% | 6.87% | 17.58% | 3.67% |
| Sanitized, 40,000 inputs / 400 sites | 50.33% | 6.96% | 2.90% | 28.43% |

The columns are selected call-tree entries, not disjoint phases or percentages
to sum. Within reported creation stacks, the core is prominent for irregular
and thin inputs; the edge-set initialization remains prominent, especially on
thin/mostly-hull inputs. Mostly-hull also exposes vertex-builder growth
(`List<Point>.AddWithResize`, 5.27% inclusive of the whole process). Snapshotting is
the largest named creation subtree for heavily sanitized input. These findings
identify targets, not the speedup available from changing them.

Separate untraced loops, following fixture validation and 20 warmup creations,
recorded `GC.GetAllocatedBytesForCurrentThread`:

| Fixture | Measured iterations | Allocated B/op |
|---|---:|---:|
| Irregular | 300 | 2,008,473 |
| Thin | 3,000 | 249,952 |
| Mostly hull | 12,000 | 59,072 |
| Sanitized | 3,000 | 500,333 |

These are current-loop totals, not new comparisons or retained/peak sizes.
Pool/runtime activity makes the irregular and sanitized totals slightly
variable. Allocation-tick parsing excluded each trace's first second and
grouped sampled interval weights by reported type. Large recurring types
include directed-edge hash entries, points, edges, cell metadata, integers and
doubles; sanitized sampling is dominated by point arrays. Do not interpret the
weights as exact allocation-by-type fractions: deterministic sampling in the
thin fixture reports only hash entries and integers despite other known
allocations. The owned snapshot is still sized from input count on sanitized
input, whereas coordinates are already sized from accepted sites.

**Historical decision:** a bounded deeper O1 core experiment was selected before
indexed O10 output. Branch frequencies and generated code were examined outside
timed runs, followed by core, public-factory and full-consumer comparisons. The
completed navigation experiment and rejection are recorded above. The aggregate
profile does not prove that `Legalize` alone is the dominant core phase.

The initial disassembly investigation has started. A separate non-tiered
FullOpts capture of `Legalize` contains 1,493 code bytes, no `idiv`, and no
out-of-line `InCircle` call. Constant division/remainder is already
strength-reduced; do not propose removal of expensive divisions based on source
syntax. The normal-tiered capture produced only instrumented Tier0 listings
(1,940 bytes), not a standalone Tier1 listing, so its `idiv`/call instructions
are not evidence about the steady-state optimized caller. No additional core
rewrite is accepted at this checkpoint.

Indexed O10, additional edge-table/publication changes and sanitized
preprocessing refinements were not pursued further in this effort. A Voronoi
trace cannot demonstrate that indexed Delaunay consumer indirection pays off.
Rejected O9 pooling and linear simplification remain removed; lower allocation
or asymptotic complexity did not establish an acceptable runtime tradeoff.

Raw captures/reports are `d3-post-flat-*` in session files; initial assembly is
`d3-o1-legalize-tiered.asm` and `d3-o1-legalize-optimized.asm`.

## O3 linear cyclic simplification: rejected (2026-10-27)

Reference `043eb56`, rebuilt in an isolated worktree. The prototype initialized
a bounded next-index ring in 140 reusable stack integers, unlinked redundant
horizontal/vertical middle vertices in O(1), then compacted surviving coordinate
pairs once. This is linear in input vertices and preserves the exact original
forward cyclic deletion order, including immediate scan exit when the first
vertex is removed. It does not substitute a convex hull or a different
collinearity predicate. A refined variant avoided final copying for unchanged
cells. Neither candidate changed clipping, quantization or distance arithmetic.

Both variants passed 87,381 exhaustive sequences of zero through eight
binary-grid vertices, 10,000 seeded sequences of three through 140 vertices
(including duplicate/fractional/nonfinite scratch values), zero-allocation dirty
scratch reuse and all eight frozen diagram fingerprints. Nonfinite values are
test-only stress inputs, not an expansion of accepted factory coordinates.
The focused unit suites passed 23 tests and diagram integration suites 94.
Candidate-only tests and all production prototype changes were removed after
the decision; no buffer mutation API or extra scratch is retained.

Serial candidate / isolated-reference / refined-candidate suites used two
launches, four warmups, twelve iterations and requested 300 ms iteration time,
without overlapping agent-started builds/tests/traces. Error is the 99.9% CI
half-width:

| Workload | Reference mean +/- error (us) | Candidate 1 mean +/- error (us) | Refined candidate mean +/- error (us) |
|---|---:|---:|---:|
| Create and consume, 400 | 366.55 +/- 5.687 | 389.59 +/- 8.869 | 395.82 +/- 10.787 |
| Create and consume, 4,096 | 4,150.76 +/- 126.326 | 4,213.07 +/- 151.104 | 4,283.74 +/- 169.049 |
| Workload grid, 400 | 239.82 +/- 4.440 | 231.54 +/- 5.521 | 247.77 +/- 7.626 |
| Jittered grid, 400 | 385.35 +/- 15.738 | 362.00 +/- 9.278 | 373.05 +/- 10.855 |
| High degree, 41 | 21.91 +/- 0.661 | 21.57 +/- 0.594 | 22.73 +/- 0.650 |
| Irregular, 4,096 | 4,305.78 +/- 152.260 | 3,989.23 +/- 45.700 | 4,384.99 +/- 108.755 |
| Mostly hull, 128 | 91.98 +/- 3.622 | 89.43 +/- 2.253 | 94.89 +/- 1.635 |
| Sanitized | 447.14 +/- 14.141 | 455.54 +/- 11.894 | 485.03 +/- 7.405 |
| Thin, 512 | 437.97 +/- 6.534 | 455.76 +/- 15.475 | 465.64 +/- 12.744 |
| Factory, 400 | 232.28 +/- 7.078 | 228.57 +/- 9.407 | 224.80 +/- 5.692 |
| Factory, 10,000 | 7,102.90 +/- 101.517 | 7,363.25 +/- 305.682 | 7,486.13 +/- 292.045 |
| Factory, 40,000 | 32,912.57 +/- 1,868.312 | 31,907.30 +/- 1,847.168 | 32,526.35 +/- 917.562 |

The 400-site complete consumer is 6.3%/8.0% slower, with disjoint intervals
in both comparisons. The refined sanitized/thin cases also regress; the
irregular improvement of candidate 1 does not reproduce. Logical managed
allocation is unchanged (400-site factory 164,320 B, jittered complete consumer
191,224 B), while stack scratch grows by 560 bytes. Some large-suite B/op noise
comes from runtime/pool behavior, not a smaller result. Fewer worst-case shifts
do not establish an equivalent-work win for these short bounded cells.

Reject both variants under the performance-first policy. This is not a proof
that every linear simplifier is slower, but further complexity needs a new
profile-backed hypothesis. The original cyclic implementation is restored
exactly; the accepted explicit-square change remains. Raw logs are
`d3-o3-linear`, `d3-o3-linear-control` and `d3-o3-linear-repeat` in session files.

## O3 explicit squared-distance arithmetic (2026-10-27)

Reference `84fc3fa` (production code unchanged from `f880ab7`). Disassembly
captured with `DOTNET_JitDisasm` in both fully optimized non-tiered and normal
tiered profiler processes showed six calls to `System.Math.Pow` in `Step`.
The normal Tier 1 method was 998 code bytes. Replacing just the three
squared-distance expressions with local double deltas and multiplication
produces six scalar multiplies, no power calls or fused multiply-add, and
704 Tier 1 code bytes. No other clipping/simplification code changed.

All current callers use owned bounded integer sites and integer clipping
corners/center queries. Differences are at most 65,535 and squared-distance
sums fit below 2^33, exactly representable in double. The `<` tie policy and
addition order are unchanged. Frozen output hashes and all diagram geometry
regressions passed.

Serial twelve-case suites covered ten create-only workloads plus both
create-and-consume sizes, in baseline/candidate/isolated-reference/candidate
order. Settings matched the O2 comparisons: two launches, four warmups,
twelve iterations, requested 300 ms. Short high-degree means were
23.51 +/- 0.841 us for the isolated reference versus 21.29 +/- 0.436 and
22.02 +/- 0.557 us for the candidates; mostly-hull was 96.60 +/- 2.130 versus
89.94 +/- 2.657 and 89.90 +/- 2.272 us. Other timing comparisons were mixed,
including an apparent large-grid regression in one pair. This prompted longer
matched eight-case runs (eight warmups, twenty 400 ms iterations, two launches):

| Workload | Reference mean +/- error (us) | Candidate mean +/- error (us) |
|---|---:|---:|
| Grid, 400 | 257.78 +/- 5.012 | 253.24 +/- 4.758 |
| Jittered grid, 400 | 386.46 +/- 7.689 | 383.98 +/- 6.272 |
| High degree, 41 | 22.68 +/- 0.352 | 22.05 +/- 0.402 |
| Irregular, 4,096 | 4,194.78 +/- 64.576 | 4,156.09 +/- 86.605 |
| Mostly hull, 128 | 93.23 +/- 1.876 | 92.87 +/- 2.072 |
| Sanitized | 471.11 +/- 8.661 | 472.56 +/- 12.110 |
| Thin, 512 | 453.85 +/- 5.541 | 450.16 +/- 9.253 |
| Grid, 40,000 | 33,414.41 +/- 580.085 | 33,652.05 +/- 615.605 |

Error is the 99.9% CI half-width; these longer intervals overlap for every
workload. No runtime, allocation, or retained-memory improvement is claimed
generally. Retain the simple replacement as a narrowly justified exception to
the suggested >=3% speed acceptance threshold: it removes six demonstrated
general-power calls, shrinks optimized code, preserves exact supported
arithmetic, and has no established end-to-end regression in longer checks.
Do not treat instruction removal as a measured application speedup.

Raw logs: `d3-o3-before`, `d3-o3-squares`, `d3-o3-control`,
`d3-o3-squares-repeat`, and `d3-o3-scalar-long-*` in session files; original and
candidate optimized/tiered assembly is retained alongside them. No
agent-started builds/tests/traces overlapped any timed suite.

## O2 contiguous Voronoi cells and ID-based consumers: accepted (2026-10-27)

Reference: `e08d491`, rebuilt in an isolated worktree. The accepted change owns
one metadata array and one exact-length final vertex array, removes per-cell
object graphs, and exposes ID/span reads, inclusive containment and explicit
polygon export. Search results/visitors return IDs. All repository consumers,
including the visualizers, use the new representation without object adapters.
Global directed edges and ordered CSR adjacency remain eager.

All suites ran serially on the .NET 10/runtime/hardware below, without
agent-started builds, tests or traces overlapping timed execution. The broad
comparison used two launches, four warmups, twelve iterations and requested
300 ms iteration time. After initial baselines, execution order was candidate,
isolated reference, candidate, shared-kernel checks/corrections, final candidate.
Tables below compare the isolated reference (`d3-flat-control`) with the final
accepted-code run (`d3-flat-accepted`); earlier runs are corroborating evidence,
not independent randomized trials. Error is the 99.9% CI half-width.

### Creation and complete consumers

| Workload | Reference mean +/- error (us) | Accepted mean +/- error (us) | Allocated bytes, reference / accepted |
|---|---:|---:|---:|
| Factory, 400 sites | 268.609 +/- 5.582 | 251.724 +/- 7.739 | 234,352 / 164,320 |
| Factory, 10,000 sites | 8,333.821 +/- 177.651 | 8,015.176 +/- 315.258 | 5,787,977 / 4,062,334 |
| Factory, 40,000 sites | 50,727.196 +/- 1,913.609 | 36,447.091 +/- 2,042.742 | 23,423,322 / 16,529,556 |
| Workload grid, 400 | 268.690 +/- 6.561 | 266.230 +/- 7.377 | 234,352 / 164,320 |
| Workload jittered grid, 400 | 393.300 +/- 6.313 | 391.682 +/- 8.299 | 271,352 / 191,224 |
| Workload high degree, 41 | 25.004 +/- 0.701 | 23.445 +/- 0.639 | 26,208 / 20,448 |
| Irregular, 4,096 | 4,912.120 +/- 119.546 | 4,348.065 +/- 113.581 | 2,836,453 / 2,008,642 |
| Mostly hull, 128 | 104.974 +/- 2.914 | 93.725 +/- 1.838 | 76,072 / 59,072 |
| Sanitized, 40,000 inputs / 400 sites | 542.281 +/- 15.507 | 464.778 +/- 12.662 | 570,459 / 500,428 |
| Thin, 512 | 504.626 +/- 11.664 | 458.566 +/- 6.523 | 350,960 / 249,952 |
| Create and consume, 400 | 404.783 +/- 7.123 | 390.856 +/- 10.759 | 271,352 / 191,224 |
| Create and consume, 4,096 | 4,722.196 +/- 84.219 | 4,262.626 +/- 135.392 | 2,824,350 / 2,001,701 |
| Retained metadata/vertices/neighbours, 400 | 9.837 +/- 0.456 | 5.023 +/- 0.116 | 0 / 0 |
| Retained metadata/vertices/neighbours, 4,096 | 128.577 +/- 3.433 | 67.067 +/- 1.783 | 0 / 0 |
| Contains every site, 400 | 8.442 +/- 0.261 | 5.347 +/- 0.116 | 0 / 0 |
| Contains every site, 4,096 | 124.458 +/- 3.115 | 65.080 +/- 1.590 | 0 / 0 |

The 40,000-site factory observed mean is 28.2% lower, with 29.4% fewer allocated
bytes. Earlier flat runs were 35.04/34.70 ms against the isolated 50.73 ms
reference, so the large-grid improvement is reproducible. Irregular creation,
full 4,096-site consumption, retained traversal and containment also improve
across repeated comparisons. This is not a general speedup claim for every
small fixture: grid, jittered and 10,000-site timing intervals can overlap.
The 400-site create-and-consume samples varied; a longer matched pair (eight
warmups, twenty 400 ms iterations, two launches) was 420.754 +/- 9.809 versus
390.836 +/- 6.796 us. Prefer the consistent allocation reduction to a blanket
small-diagram CPU claim. Small B/op variations on large runs include runtime
allocation effects; they are not changes to logical output sizes.

### Search and shared dependencies

| Consumer | Reference mean +/- error | Accepted mean +/- error | Allocated bytes, reference / accepted |
|---|---:|---:|---:|
| Build index, 400 | 34.689 +/- 0.729 us | 34.914 +/- 1.499 us | 83,176 / 100,176 |
| Build index, 4,096 | 506.442 +/- 16.788 us | 476.053 +/- 12.337 us | 593,184 / 801,544 |
| Materialized search, query 20 | 274.0 +/- 5.31 ns | 208.9 +/- 5.80 ns | 88 / 72 |
| Visitor search, query 20 | 202.4 +/- 3.81 ns | 160.3 +/- 4.22 ns | 0 / 0 |
| Materialized search, query 200 | 7,205.7 +/- 217.58 ns | 3,712.5 +/- 135.56 ns | 8,384 / 4,304 |
| Visitor search, query 200 | 2,577.5 +/- 42.16 ns | 2,480.4 +/- 49.08 ns | 0 / 0 |

An index entry grows from an 8-byte cell reference to a 20-byte ID/bounds value.
Index-only allocation increases by 20.4%/35.1% for the two construction fixtures;
do not hide this cost behind lower diagram B/op. Combined retained diagram and
index memory nevertheless falls substantially (below). No general index-build
speedup is claimed.

The first flat prototype copied entries in quadtree enumeration and regressed
the small-query visitor to 221.0 +/- 3.51 ns. By-reference entry visits removed
that regression (repeat means 172.8/178.6/160.3 ns); visitor exception state,
query order and multiplicity tests remain intact. Generic rectangle-tree checks
also improved: materialized query 1,840.24 +/- 137.351 to 1,306.75 +/- 44.162 ns,
visitor 1,419.02 +/- 22.037 to 859.31 +/- 10.221 ns, unchanged B/op.

Extracting shared hull writers initially regressed standalone polygon publication.
Shrinking its destination alone did not resolve this. The accepted code shares
tiny/general hull kernels but preserves small constant scratch and direct owned
publication in the standalone path; inline hints apply only to shared validation
and tiny-hull helpers. Longer matched standalone checks:

| Generated polygon operation | Reference mean +/- error (ns) | Accepted mean +/- error (ns) | Bytes, unchanged |
|---|---:|---:|---:|
| Strict triangle | 62.85 +/- 2.135 | 58.50 +/- 1.553 | 192 |
| Strict quadrilateral | 70.83 +/- 1.850 | 72.50 +/- 1.772 | 216 |
| Concave quadrilateral fallback | 113.62 +/- 2.353 | 106.15 +/- 3.236 | 192 |
| Rounded intersection | 420.23 +/- 7.620 | 402.24 +/- 9.204 | 264 |

The quadrilateral intervals overlap; no improvement is claimed there.
Shared polygon containment was 23.57 +/- 0.355 versus 22.55 +/- 0.378 ns,
allocating nothing. No new production dependency or per-query polygon cache exists.

### Retained memory, first calls, and growth

Separate fresh-process diagnostics warmed creation twenty times, then measured
the full-GC managed-heap delta while retaining 32 results. Inputs/factories and
the result-reference array already existed before the baseline collection.
Three processes per fixture/revision were used; values below are approximate
median retained bytes per result, not B/op, peak live memory, native memory or
process working set. A hash-verified final-assembly pass reproduced these sizes.
An intermediate probe copied a stale reference DLL; its candidate samples were
discarded and rerun after explicit assembly hash verification.

| Retained result | Reference bytes | Accepted bytes |
|---|---:|---:|
| Jittered, 400 | 183,072 | 83,960 |
| Jittered, 4,096 | 1,893,576 | 870,720 |
| Grid, 40,000 | 15,513,896 | 6,713,868 |
| Thin, 512 | 230,328 | 105,040 |
| Mostly hull, 128 | 51,488 | 22,264 |
| Sanitized, 400 accepted | 154,856 | 66,832 |
| Jittered, 400, including index | 263,488 | 176,696 |
| Jittered, 4,096, including index | 2,443,736 | 1,550,240 |

Standalone retained bytes decrease about 54-57%; combined indexed results
decrease about 33-37%. Source-level retained-object accounting removes five
objects per site (cell, polygon, point array, edge array, cached interface box)
and one net diagram-level object, or `5n + 1`; this is not a heap-dump object census.
Metadata is 28 bytes per cell; vertices are eight bytes each, with no retained
per-cell edges. The index's extra bounds storage explains the smaller combined
reduction.

First-call managed allocation also fell: jittered 400 from 287,056-287,232 to
206,880-207,056 B; jittered 4,096 from 2,991,264 to 2,164,544 B; grid 40,000
from 24,995,768 to 18,102,968 B. These include first-use initialization and
pool misses, not cold CPU measurements.

The vertex builder reserves the mesh adjacency count, grows normally if clipped
output needs more, and makes one exact-length ownership copy. The 128-site
all-hull fixture emits 577 vertices against an initial capacity of 506; it
explicitly tests growth without truncation. Its builder grows to 1,012, so the
temporary vertex-array payload is 4,048 + 8,096 + 4,616 B including the final
copy; only the last array is retained. There is no second clipping pass.
Peak live memory was not directly profiled; neither B/op nor retained-heap
measurements should be presented as a measured peak reduction.

Validation: warning-free Release solution build, 486 unit tests and 180
integration tests. All eight frozen full-output fingerprints remain unchanged.
Both standalone and span hull paths match the independent exact oracle;
destination/normalized limits, contiguous ranges, growth, input mutation,
concurrent reuse/failure stability, explicit export, inclusive containment,
equal-bound IDs, and zero-allocation span/stack-backed visitor reads are covered.
The warm 400-site allocation budget is now 180 KiB (was 230 KiB).

Raw suites remain in session files `d3-flat-control`, `d3-flat-accepted`,
`d3-flat-shared-control`, `d3-flat-shared-candidate`, `d3-flat-polygon-shared`,
and the corrected/final memory logs. Rejected intermediate measurements are
retained for diagnosis, not used as accepted-code results.

## O2 consumer baseline (2026-10-27)

Before changing the cell representation, added `VoronoiConsumptionBenchmarks`
with seeded jittered grids (400 and 4,096 sites), full metadata/vertex/ordered
neighbour checksums, inclusive site containment, and searchable-index construction.
Setup checks containment, equal create/retained checksums and whole-area search
completeness. Vertex reads use indexed access, not an allocating interface
enumerator. These benchmarks supplement, rather than replace, create-only and
materialized/visitor search measurements.

Serial Release BenchmarkDotNet runs on the same .NET 10/runtime/hardware used
below: two launches, four warmups, twelve iterations, requested 300 ms iteration
time. No tracing, tests or other agent-started builds overlapped execution.

| Consumer | 400 sites mean +/- error | 4,096 sites mean +/- error | Allocated bytes (400 / 4,096) |
|---|---:|---:|---:|
| Create and consume all output | 419.862 +/- 8.858 us | 5,340.024 +/- 169.706 us | 271,352 / 2,824,378 |
| Retained metadata, vertices and neighbours | 10.135 +/- 0.374 us | 140.776 +/- 7.534 us | 0 / 0 |
| Contains every site | 8.816 +/- 0.248 us | 128.126 +/- 11.916 us | 0 / 0 |
| Build searchable index | 37.993 +/- 1.223 us | 503.394 +/- 29.938 us | 83,176 / 593,184 |

Error is the 99.9% confidence-interval half-width. Some retained-consumer samples
were multimodal; repeat comparisons before making performance claims.
The first exploratory consumer run used interface enumeration and is superseded
by these indexed results. Raw logs are retained in session files
`d3-flat-baseline` and `d3-flat-before` (the latter also contains the independent
factory/profile/search baseline). No production representation has changed here.

## O9 scoped traversal/circumcentre pooling: rejected (2026-10-26)

Reference: `5f95ad4`, in an isolated worktree rooted at that commit for every
reference invocation. Candidate was a call-scoped ref-struct owner renting
one `int[]` for two logical site-count spans and one `double[]` for
circumcentre coordinates. `try/finally` returned both buffers, including when
the second rent or subsequent cell creation failed. The remaining creation
body was extracted into a helper that consumed the workspace spans. No output
was pooled. This whole candidate was removed; it is not in production.

An initial comparison against earlier timings looked slower. To check this,
all ten unchanged Voronoi workloads were run serially in
candidate 1 / isolated reference / candidate 2 order. Every suite used the
same two launches, four warmups, twelve iterations and requested 300 ms
iteration time on the existing runtime/hardware. No agent-started builds,
tests, traces or benchmarks overlapped these suites.

| Workload | Isolated reference mean +/- error | Candidate 1 mean +/- error | Candidate 2 mean +/- error |
|---|---:|---:|---:|
| Factory, 400 sites | 244.19 +/- 3.150 us | 260.11 +/- 10.021 us | 259.41 +/- 11.115 us |
| Factory, 10,000 sites | 8,116.97 +/- 288.948 us | 9,319.59 +/- 249.495 us | 8,713.51 +/- 255.809 us |
| Factory, 40,000 sites | 48,090.16 +/- 2,435.901 us | 54,756.24 +/- 2,425.204 us | 53,747.32 +/- 1,998.437 us |
| Workload grid | 256.50 +/- 4.026 us | 281.90 +/- 6.708 us | 284.57 +/- 4.607 us |
| Workload jittered grid | 401.26 +/- 16.894 us | 418.86 +/- 16.905 us | 391.18 +/- 13.512 us |
| Workload high degree | 24.69 +/- 0.793 us | 24.24 +/- 0.717 us | 23.28 +/- 0.554 us |
| Irregular | 4,947.91 +/- 128.793 us | 4,741.15 +/- 121.375 us | 4,673.78 +/- 111.794 us |
| Mostly hull | 96.43 +/- 1.908 us | 98.91 +/- 2.951 us | 94.91 +/- 1.736 us |
| Sanitized | 489.26 +/- 8.995 us | 549.54 +/- 23.065 us | 483.15 +/- 17.007 us |
| Thin | 464.20 +/- 6.259 us | 483.65 +/- 18.241 us | 471.40 +/- 20.851 us |

Error is the 99.9% confidence-interval half-width. Both candidate runs have
disjoint intervals in the unfavourable direction for each factory grid size
and the separate grid workload. The 10,000-site observed mean increase is
14.8%/7.3%; the 40,000-site increase is 13.9%/11.8%. Irregular input is
promising in one comparison, but not a general improvement. This is not a
randomized experiment, and it does not prove that all pooling variants are
slower. It is sufficient reason not to accept this implementation under the
performance-first policy. No specific low-level regression cause is asserted.

Warm allocation did decrease: 400-site factory 228.86 to 214.38 KiB,
10,000-site factory about 5,652 to 5,269 KiB, and 40,000-site factory about
22,874 to 21,321 KiB. The deterministic logical saving is
`8n + 16t + 72` bytes per call on x64. This saving did not outweigh the
observed runtime regressions.

Cold/concurrent pool capacity is a further tradeoff, not a free memory win.
For the 40,000-site grid (`t = 79,202`), logical numeric payload was 1,587,232
bytes. The usual shared-pool power-of-two buckets for those requests hold
131,072 ints and 262,144 doubles, or 2,621,440 payload bytes per concurrently
active workspace. This is a capacity calculation, not a measured peak. Pools
may retain returned capacity; no peak-RSS reduction was measured or claimed.

Before rejection, candidate tests covered dirty oversized slices, independent
index ranges, exactly-once returns, failure of the second rental, exceptions
after initialization, allocation-free warm rentals, existing concurrent
ownership and all output fingerprints. A proposed 216 KiB diagram budget
failed on the reference (234,352 bytes) and passed with pooling. That budget
and the candidate-only tests were removed with the rejected implementation;
the accepted 230 KiB allocation budget is unchanged.

Production source and storage tests were verified identical to `5f95ad4`
after removing the experiment. Final validation: Release solution build with
zero warnings/errors, all 477 unit tests and 180 integration tests passing.
Reports are retained as `d3-scoped-workspace`, `d3-workspace-control`, and
`d3-workspace-repeat`. The temporary reference worktree is removed after use.

**Subsequent outcome:** O2 flat cell/vertex storage was independently measured
with create-and-consume/search baselines and accepted; its results are recorded
above. Wider pooling was not adopted merely because this workspace experiment
failed.

## Post-O5/O10 workload profiling (2026-10-26)

Production baseline: `bd70222`. The profiler now accepts a noninteractive
`--d3 <Irregular|Thin|MostlyHull|Sanitized> <iterations>` mode. One shared
test-only fixture is compiled into the profiler, benchmarks and integration
tests to prevent generator/validation drift; no production dependency is added.
Existing interactive profiling without arguments is preserved.

| Workload | Input / accepted sites | Measured warm B/op | Benchmark mean +/- error |
|---|---:|---:|---:|
| Seeded irregular grid | 4,096 / 4,096 | 2,836,084 | 4,919.3 +/- 198.52 us |
| Translated thin rectangle | 512 / 512 | 350,960 | 515.8 +/- 10.00 us |
| All-hull circle | 128 / 128 | 76,072 | 101.1 +/- 4.06 us |
| Outside/duplicate-heavy sanitization | 40,000 / 400 | 570,360 | 515.8 +/- 14.23 us |

Warm B/op is `GC.GetAllocatedBytesForCurrentThread` over 2,000 / 20,000 /
60,000 / 15,000 creations respectively, after 20 warmups, during trace
collection. Benchmark runtime comes from separate untraced BenchmarkDotNet
runs with the usual two launches, four warmups, twelve iterations and requested
300 ms iteration time. Runtime error is the 99.9% interval half-width.
No traced elapsed time is used as a benchmark result.

Four serial `dotnet-trace` captures used the installed 10.0.745401 tool with
`--profile dotnet-sampled-thread-time,gc-verbose`. The managed stack reports
show core triangulation, generated polygon construction, circumcentres and
edge-set initialization among active paths. These are sampled managed-thread
time, not native CPU cycles: finalizer/GC waits, inlining and background-thread
activity affect attribution, so their percentages are not interpreted as
precise phase CPU costs.

Allocation ticks show substantial `Edge[]`, edge-set entry arrays, per-cell
objects/point arrays/interface boxes, and temporary numeric arrays. The
irregular trace assigns approximately 37% of sampled allocation weight to
`Edge[]`, 14% to edge-set entries, 14% to `int[]`, and 9% to `double[]`.
Sanitized input assigns about 61% to `Point[]`, consistent with its 320,000-byte
input-sized snapshot before compaction. Tick attribution is sampled and can be
phase-locked to deterministic allocation sequences; these are not exact type
totals or retained/peak-memory measurements.

**Choice made before the experiment above:** perform a limited O9 experiment pooling only the two temporary
traversal-index ranges and the circumcentre range. Their lifetimes end with
creation, and O5 already provides a caller-owned-span boundary. Exact potential
warm-pool savings are `8n + 16t + 72` bytes per call on x64, where `t` is logical
triangle count. This avoids a public-result rewrite and does not pretend to
solve the dominant retained polygon/edge storage or the sanitizer snapshot.
The broader O2 flattening was subsequently implemented and measured separately.
Broader coordinate/mesh pooling was not pursued. Pool bucket capacity, cold
rents and concurrent cache retention remain important limitations of pooling
proposals, not savings established by this rejected experiment.

Reproduction:

```powershell
dotnet build .\test\Kiyote\Geometry\Kiyote.Geometry.Profiler\Kiyote.Geometry.Profiler.csproj -c Release --no-restore
dotnet-trace collect --profile dotnet-sampled-thread-time,gc-verbose `
  --output "<absolute trace path>" --show-child-io -- `
  dotnet .\test\Kiyote\Geometry\Kiyote.Geometry.Profiler\bin\Release\net10.0\Kiyote.Geometry.Profiler.dll --d3 Irregular 2000
dotnet-trace report "<absolute trace path>" topN -n 12
```

Use the iteration counts above for the other named workloads. Benchmark with
`*D3ProfileWorkloadBenchmarks*`. Fixture setup checks complete site-preserving
geometry; four integration cases additionally check reciprocal adjacency,
bounded vertices, accepted counts and all-hull membership.
Raw captures are retained as `d3-profile-{irregular,thin,hull,sanitized}.nettrace`
and benchmark reports as `d3-profile-benchmarks` in session storage.

## O10 direct Delaunay materialization (2026-10-26)

Reference public Delaunay construction is unchanged between `a4c6539` and
`08865fb`; the reference results come from `d3-shared-before` at `a4c6539`.
Candidate is the direct-array implementation committed with this record.
Existing grid fixtures, two-launch/four-warmup/twelve-iteration/300 ms settings,
runtime and hardware match O5 below. Runs were serial, not interleaved.

| Sites | Reference mean +/- error | Direct arrays mean +/- error |
|---|---:|---:|
| 400 | 69.93 +/- 1.821 us | 64.62 +/- 1.746 us |
| 10,000 | 3,339.53 +/- 89.999 us | 3,166.50 +/- 28.715 us |
| 40,000 | 15,384.91 +/- 148.490 us | 15,379.29 +/- 373.113 us |

Error is the 99.9% confidence-interval half-width. The 400/10,000-site
intervals are disjoint in the favourable direction (7.6%/5.2% lower observed
means); 40,000-site intervals overlap and no improvement is claimed there.
No general speedup or equivalence is inferred from one before/after comparison.
Raw candidate results are retained as `d3-direct-arrays`.

Two 32-byte list objects are eliminated; the already-exact payload arrays and
three read-only collection wrappers remain. Small-case B/op changes from
46.21 to 46.15 KiB, reproducing the 64-byte saving. Large-case measurement
overhead varies by more than this small saving and is not a retention claim.
All work remains eager, ordered and materialized into complete `Triangle`
values. No site-index API, extra mesh retention, or output reduction is used.

All 90 affected diagram integration tests pass. New all-hull fixtures at
3/32/128 sites check every published hull ID is valid, output order exactly
matches the mesh, only logical triangle entries are materialized, and old
results remain read-only/stable after mutation, failure and later creation.

## O5 shared one-ring traversal (2026-10-26)

Reference: `a4c6539`. Candidate: the O5 implementation committed with this
record. Existing complete-output benchmark fixtures are unchanged. Settings
remain two launches, four warmups, twelve iterations, 300 ms requested iteration
time, BenchmarkDotNet 0.15.8 / .NET 10.0.13 on the same i7-9700K.
Suites ran serially without overlapping agent-started builds/tests.

| Voronoi workload | Reference mean +/- error | Shared walk mean +/- error |
|---|---:|---:|
| Factory, 400 sites | 264.64 +/- 3.646 us | 254.66 +/- 2.827 us |
| Factory, 10,000 sites | 8,474.16 +/- 267.052 us | 8,243.67 +/- 133.097 us |
| Factory, 40,000 sites | 52,088.88 +/- 1,409.584 us | 51,170.64 +/- 2,547.015 us |
| Workload grid | 274.23 +/- 2.495 us | 272.57 +/- 5.651 us |
| Workload jittered grid | 418.14 +/- 15.079 us | 407.46 +/- 8.885 us |
| Workload high degree | 24.45 +/- 0.667 us | 25.16 +/- 0.550 us |

Error is the 99.9% confidence-interval half-width. Only the 400-site factory
intervals are disjoint in the favourable direction (3.8% lower observed mean).
Other intervals overlap; no general speedup or statistical equivalence is
established by this single before/after comparison.

An initial candidate passed the new two-span topology view by value. Its
40,000-site mean was 58,002.72 +/- 2,746.365 us, worse than the reference.
It was not accepted. The final readonly-reference variant above avoids those
view copies, although these runs alone cannot isolate copying from load drift.
Raw reports are retained as `d3-shared-before`, `d3-shared-after` (rejected
by-value variant), and `d3-shared-byref`.

The accepted variant removes the duplicate cell/adjacency topology walk and one
32-byte heap wrapper per call. Small-input B/op reproduces this saving
(234,384 to 234,352 bytes); large-input estimates include measurement overhead.
The final CSR arrays, output geometry, eager work and retention are unchanged.
The two traversal-index arrays remain allocated; broader pooling is O9.

Validation: Release solution build, 61 affected unit tests and 87 diagram
integration tests pass, including eight frozen ordered-output fingerprints and
open/closed degrees 25/26/40/63/64. New tests cover dirty sliced index buffers,
exterior-halfedge preference and zero-allocation repeated index building.
The old index profiler now reuses caller-owned buffers and measures index
construction rather than allocation of an owning wrapper.

## O4 tiny generated-hull fast path (2026-10-26)

Reference normalization is `19d1da7`, with the three new direct benchmarks
added before measurement. Candidate is the strict triangle/quadrilateral fast
path committed with this record; benchmark code/inputs are identical between
measurements. Both suites ran serially with two launches, four warmups, twelve
measured iterations and 300 ms requested iteration time, without overlapping
agent-started builds/tests/benchmarks. Hardware/runtime match the comparisons
below. These are before/after suites, not a randomized or ABBA comparison.

| Generated polygon | Reference mean +/- error | Fast path mean +/- error | Allocated, both |
|---|---:|---:|---:|
| Triangle | 79.69 +/- 1.950 ns | 60.83 +/- 2.207 ns | 192 B |
| Quadrilateral | 110.67 +/- 3.288 ns | 70.94 +/- 1.803 ns | 216 B |
| Concave quadrilateral (fallback) | 104.28 +/- 2.897 ns | 105.38 +/- 1.760 ns | 192 B |

Error is the BenchmarkDotNet 99.9% confidence-interval half-width. Strict
triangle/quad runtime intervals are disjoint in the favourable direction:
observed mean creation time falls 23.7%/35.9%. Fallback intervals overlap;
no fallback improvement or statistical equivalence is claimed.

| Complete Voronoi workload | Reference mean +/- error | Fast path mean +/- error |
|---|---:|---:|
| Factory, 400 sites | 311.02 +/- 5.410 us | 283.41 +/- 6.869 us |
| Factory, 10,000 sites | 9,414.49 +/- 175.576 us | 8,952.91 +/- 230.124 us |
| Factory, 40,000 sites | 59,666.81 +/- 2,222.351 us | 57,900.50 +/- 3,307.984 us |
| Workload grid, 400 sites | 319.04 +/- 6.217 us | 276.01 +/- 1.770 us |
| Workload jittered grid, 400 sites | 443.44 +/- 12.928 us | 433.19 +/- 13.101 us |
| Workload high degree, 41 sites | 26.44 +/- 0.511 us | 25.98 +/- 0.738 us |

The 400-site factory/grid intervals are disjoint, with observed mean reductions
8.9%/13.5%; the 10,000-site factory intervals are also disjoint in this run
(4.9% lower mean). The other end-to-end intervals overlap. Some distributions,
including the large factory and direct triangle case, are multimodal.
Do not generalize these one-comparison percentages to all inputs or infer a
large-diagram speedup.

Output allocation and retention are unchanged: the owned point/edge arrays and
cached interface box remain. Measured small-diagram B/op is identical before
and after; small differences in large-input estimates are not a storage
optimization. The fast path uses at most 32 bytes of local point scratch.
No pooled storage, lazy work, public API change, or weakened validation is used.

Only strict three/four-point candidates enter the fast path. Exact signed
triangle areas establish every quadrilateral supporting half-plane, then output
is rotated to the lexicographic minimum with the fallback's positive winding.
Every failed check and every larger input uses the original sort-and-chain
hull unchanged. This also applies to generated intersection candidates; public
polygon construction still uses its original rejection/normalization path.

The independent `Int128` gift-wrap oracle was verified on the old normalizer
before implementation. Both versions agree on exact vertex order for all
7,290 triples/quads over a 3x3 integer grid and 3,000 seeded full-domain sets,
plus explicit star, full-domain winding/ownership and validation fixtures.
All eight full-diagram reference fingerprints remain unchanged.
Validation: Release solution build with zero warnings/errors, all 474 unit
tests and 173 integration tests passing.

Reproduce with the comparison command below, selecting
`*PolygonBenchmarks.FromRoundedConvexVertices*`,
`*D3VoronoiFactoryBenchmarks*`, and `*VoronoiWorkloadBenchmarks*`.
Raw reports are retained in session storage as
`d3-small-hull-before`/`d3-small-hull-after`.

## O3 storage step: bounded Voronoi clipping scratch (2026-10-26)

Reference: `44fd182`. Candidate: the bounded-clipping implementation committed
with this record. The six existing Voronoi benchmarks and their inputs are
unchanged. Reference and candidate suites ran serially, without overlapping
agent-started builds/tests, using two launches, four warmups, twelve measured
iterations and a requested 300 ms iteration time. Environment matches the ABBA
comparison below: BenchmarkDotNet 0.15.8, SDK 11.0.100-rc.2.26504.105, .NET
10.0.13, Intel Core i7-9700K.

| Voronoi workload | Reference mean +/- error | Bounded scratch mean +/- error | Reference allocated | Bounded scratch allocated |
|---|---:|---:|---:|---:|
| Factory, 400 sites | 289.99 +/- 9.222 us | 296.41 +/- 5.817 us | 233.21 KB | 228.89 KB |
| Factory, 10,000 sites | 9,480.15 +/- 430.515 us | 8,989.53 +/- 391.395 us | 5,655.45 KB | 5,651.76 KB |
| Factory, 40,000 sites | 56,752.22 +/- 2,554.362 us | 55,425.28 +/- 2,487.618 us | 22,877.45 KB | 22,874.06 KB |
| Workload grid, 400 sites | 302.30 +/- 9.687 us | 308.24 +/- 9.680 us | 233.21 KB | 228.89 KB |
| Workload jittered grid, 400 sites | 423.90 +/- 10.488 us | 415.67 +/- 10.405 us | 269.34 KB | 265.02 KB |
| Workload high degree, 41 sites | 26.55 +/- 0.830 us | 26.27 +/- 0.818 us | 29.95 KB | 25.63 KB |

Error is the BenchmarkDotNet 99.9% confidence-interval half-width. All paired
runtime intervals overlap, with some multimodal distributions; no runtime
improvement or runtime equivalence is established. These are single before/after
suites with two process launches each, not an ABBA experiment. The small-grid
mean increases are about 2%; the current evidence does not establish a
statistically distinct regression. A temporary-worktree repeat was not available
because the worktree-creation command required unavailable approval.

This is accepted as a bounded scratch-allocation reduction, not a demonstrated
CPU optimization. On this x64 runtime the eliminated coordinate list, its
backing array, and two other double arrays total four managed objects and 4,424
bytes per creation (4,320 payload bytes, three array headers and one list
object). Small-workload allocated-byte measurements reproduce the 4.32 KiB
reduction; small differences in large-input B/op include measurement overhead.
Retained output storage is unchanged; no peak-RSS improvement is claimed.

The factory now reserves 5,440 bytes of bounded stack scratch outside the cell
loop, including the existing quantized points. This is 4,320 more stack bytes
than the prior factory. The nested generated-hull point buffer can add 2,240
bytes, for at most 7,680 bytes of explicit cell/hull scratch, excluding ordinary
call frames. The 64/66/140 traversal/projected/clipped capacities are unchanged.
The span-backed buffer checks complete-pair capacity before either write,
shifts a middle insertion once, and exposes only its populated prefix.

Clipping math, cyclic simplification order, quantization, flags, bounds, polygon
order, neighbours and global directed-edge order are unchanged. Eight exact
full-output fingerprints were captured and verified on the reference before
changing storage, then verified on the candidate. They include corner sites,
seeded irregular/translated/thin inputs, full-domain endpoints, fractional
geometry, and open/closed traversal-limit cells. Buffer tests also compare
10,000 seeded insert/remove/clear operations with the original list operations,
check dirty scratch, exact capacity, atomic overflow, and allocation-free reuse.

Validation: 58 affected unit tests and 87 diagram integration tests pass,
including concurrent ownership/failure/reuse. The 400-site full-diagram
allocation regression is tightened from 240 to 230 KiB. Linear-time
simplification and `Step` arithmetic changes from O3 remain unimplemented;
this commit changes storage only. Reproduce with the command below, selecting
only `*D3VoronoiFactoryBenchmarks*` and `*VoronoiWorkloadBenchmarks*`.
Raw results are retained in session storage as `d3-span-before`/`d3-span-after`.

## Serial D3 reference/candidate comparison (2026-10-26)

After the user reported concurrent compilation during earlier measurements,
the correctness baseline `ea40865` and committed candidate `6cfaa5b` were
remeasured in separate worktrees. The benchmark project is unchanged between
these commits. The reference includes the seed/degeneracy/stack correctness
fixes; it is not the original, silently overflowing implementation.

Four complete suites ran serially in reference/candidate/candidate/reference
order (ABBA), without overlapping agent-started builds, tests, or benchmarks.
Each suite contained eleven benchmarks. Every benchmark used two process
launches, four warmups, twelve measured iterations, and a requested 300 ms
iteration time. Both worktrees used BenchmarkDotNet 0.15.8, SDK
11.0.100-rc.2.26504.105, .NET 10.0.13, and the same Intel Core i7-9700K.
The machine was not reserved or externally load-isolated; ABBA reduces the
one-way order bias but does not eliminate hardware, GC, or background-load noise.

### Runtime results

All values are microseconds, shown as mean +/- the BenchmarkDotNet 99.9%
confidence-interval half-width. Columns follow actual execution order; paired
comparisons are reference 1 versus candidate 1 and reference 2 versus candidate 2.
No pooled confidence interval or universal speedup is inferred.

| Workload | Reference 1 | Candidate 1 | Candidate 2 | Reference 2 |
|---|---:|---:|---:|---:|
| Delaunay, 400 sites | 74.55 +/- 1.680 | 67.36 +/- 1.646 | 66.16 +/- 1.249 | 70.04 +/- 1.755 |
| Delaunay, 10,000 sites | 3,590.60 +/- 195.376 | 3,373.92 +/- 69.537 | 3,440.86 +/- 126.224 | 3,345.10 +/- 22.518 |
| Delaunay, 40,000 sites | 15,923.03 +/- 141.503 | 15,653.94 +/- 378.833 | 16,352.34 +/- 822.623 | 16,203.27 +/- 357.315 |
| Voronoi, 400 sites | 351.05 +/- 9.897 | 286.23 +/- 7.181 | 291.13 +/- 9.440 | 349.16 +/- 8.975 |
| Voronoi, 10,000 sites | 15,548.46 +/- 841.748 | 8,514.85 +/- 223.783 | 9,218.96 +/- 341.942 | 14,587.75 +/- 368.719 |
| Voronoi, 40,000 sites | 81,458.05 +/- 2,292.242 | 54,811.31 +/- 3,464.458 | 59,436.57 +/- 2,484.120 | 79,505.77 +/- 2,401.591 |
| Voronoi workload, grid (400 sites) | 348.47 +/- 7.638 | 300.88 +/- 8.983 | 293.35 +/- 3.137 | 348.36 +/- 4.514 |
| Voronoi workload, jittered grid (400 sites) | 551.71 +/- 25.951 | 440.57 +/- 13.288 | 418.43 +/- 6.588 | 540.96 +/- 13.905 |
| Voronoi workload, high degree (41 sites) | 32.07 +/- 1.156 | 27.35 +/- 0.592 | 25.95 +/- 0.602 | 32.73 +/- 0.920 |
| Core, 40,000 sites, unchecked | 13,673.40 +/- 328.932 | 12,958.04 +/- 318.050 | 13,331.17 +/- 302.598 | 12,816.11 +/- 115.460 |
| Core, 40,000 sites, duplicate check | 13,679.89 +/- 424.705 | 13,946.92 +/- 440.504 | 13,601.99 +/- 324.199 | 13,418.32 +/- 268.011 |

Voronoi runtime intervals are disjoint in the favourable direction in both
paired comparisons for every measured workload. The 40,000-site mean reductions
are 32.7% and 25.2%; the 10,000-site reductions are 45.2% and 36.8%.
The small factory reductions are 18.5% and 16.6%. These are reductions in observed
mean creation time, not throughput percentages or guarantees for other inputs.
Large candidate Voronoi distributions were multimodal in both suites, so the
size of the speedup remains variable despite the repeatable direction.

The small Delaunay case also improves in both comparisons. Larger Delaunay
intervals overlap and their mean direction reverses between comparisons.
Unchecked-core mean direction also reverses, while checked-core intervals
overlap. Therefore the earlier O1 claim of an 11-15% core improvement is not
reproduced, and no core or large-Delaunay speedup is claimed. O1 retains the
simple local cursor/span and invariant-hash implementation; these end-to-end
measurements do not isolate its individual effects.

### Allocation results

Values are managed allocated KB per operation, where 1 KB = 1,024 bytes.
Ranges cover both suites for that revision, not confidence intervals.

| Voronoi workload | Reference allocated | Candidate allocated | Reduction |
|---|---:|---:|---:|
| 400 sites | 346.11 KB | 233.21 KB | 32.6% |
| 10,000 sites | 10,036.43 KB | 5,655.88-5,656.08 KB | 43.6% |
| 40,000 sites | 41,428.39-41,428.40 KB | 22,877.75-22,878.25 KB | 44.8% |
| Workload grid | 346.11 KB | 233.21 KB | 32.6% |
| Workload jittered grid | 485.67 KB | 269.34 KB | 44.5% |
| Workload high degree | 52.59 KB | 29.95 KB | 43.1% |

Core and Delaunay allocation is effectively unchanged. Allocated bytes do not
measure retained storage, peak working set, or total native memory. Results
remain eager and owned; the allocation improvement is not achieved by omitting
geometry or deferring output construction. Sanitization is not exercised by
these benchmark selectors; its heavy-filter memory correction is covered by
the dedicated preparation regressions described below.

### Reproduction and validation

From each worktree's own root, build the Release benchmark project, then run:

```powershell
dotnet run --project .\test\Kiyote\Geometry\Kiyote.Geometry.Benchmarks\Kiyote.Geometry.Benchmarks.csproj `
  -c Release --no-build --no-restore -- `
  --filter "*MapboxDelaunatorFactoryBenchmarks.Create_1000x1000*" `
           "*D3DelaunayFactoryBenchmarks*" `
           "*D3VoronoiFactoryBenchmarks*" `
           "*VoronoiWorkloadBenchmarks*" `
  --warmupCount 4 --iterationCount 12 --iterationTime 300 --launchCount 2 --join `
  --artifacts "<unique absolute results directory outside the worktree>"
```

Repeat in the ABBA order above, with no overlapping benchmark/build/test work.
Grid labels 100/500/1000 represent 400/10,000/40,000 sites, not site counts.
Raw logs and BenchmarkDotNet reports were retained outside the worktrees in
session storage; the temporary reference worktree is not part of the changes.

Candidate validation before measurement: Release solution build with no
warnings/errors, 454 unit tests and 165 integration tests passing. Every code
update is separately committed. Accepted/deferred plan scope is listed below;
this comparison validates the current batch, not completion of all fourteen
options. The next architectural changes should be selected using profiles and
expanded irregular/sanitized workload coverage, rather than the contaminated
incremental timings or an unconfirmed core-kernel gain.

## Earlier incremental D3 observations (2026-10-26)

**Timing status:** the user reported concurrent compilation during the earlier
measurement window. The incremental timing tables below are retained as raw
historical observations, but their speedup/regression conclusions are
provisional. Use the serial reference/candidate comparison above for
runtime decisions. Allocation figures and deterministic storage calculations
are separate from this CPU-load concern.

These focused runs use BenchmarkDotNet 0.15.8, .NET SDK
11.0.100-rc.2.26504.105, .NET runtime 10.0.13, and the Intel Core i7-9700K.
Each column uses two process launches, four warmups, twelve measured iterations,
and a requested 300 ms iteration time. Values are means, not guaranteed
improvements; some distributions were multimodal and allocations were unchanged
by O7. G0 is the correctness baseline at `ea40865`, not the older suite below.
Grid extents 100/500/1000 contain 400/10,000/40,000 sites respectively.

| Workload | G0 mean | O7 fused preparation mean |
|---|---:|---:|
| Delaunay, 400 sites | 82.33 us | 74.09 us |
| Delaunay, 10,000 sites | 3,800.41 us | 3,774.25 us |
| Delaunay, 40,000 sites | 18,256.22 us | 17,903.06 us |
| Voronoi, 400 sites | 398.78 us | 383.91 us |
| Voronoi, 10,000 sites | 17,315.27 us | 16,556.34 us |
| Voronoi, 40,000 sites | 91,459.14 us | 85,275.77 us |
| Voronoi workload, grid | 384.73 us | 371.83 us |
| Voronoi workload, jittered grid | 573.88 us | 568.82 us |
| Voronoi workload, high degree | 35.85 us | 30.69 us |

O7 fuses site validation, ownership, and coordinate conversion; it does not
eliminate the retained point snapshot or the temporary double-coordinate array.
No representation, deferred-output, or geometry approximation change is included.

### O8: on-demand hull rays

The next isolated change removes the `4n`-double vector array and derives rays
only for hull sites. Same two-launch settings as O7:

| Voronoi workload | O7 mean | O8 mean | O7 allocated | O8 allocated |
|---|---:|---:|---:|---:|
| 400 sites | 383.91 us | 342.69 us | 346.11 KB | 333.59 KB |
| 10,000 sites | 16,556.34 us | 12,881.30 us | 10,035.70 KB | 9,720.50 KB |
| 40,000 sites | 85,275.77 us | 73,218.06 us | 41,428.42 KB | 40,178.40 KB |
| Workload grid | 371.83 us | 350.82 us | 346.11 KB | 333.59 KB |
| Workload jittered grid | 568.82 us | 535.62 us | 485.67 KB | 473.15 KB |
| Workload high degree | 30.69 us | 31.21 us | 52.59 KB | 51.28 KB |

The high-degree runtime intervals overlap; no speedup is claimed there.
The 40,000-site runtime distribution is bimodal. The payload saving is
deterministically `32n` bytes plus one array header, independent of timing noise.

### O2, incremental variant: CSR adjacency

Replace cell-keyed dictionaries and per-cell neighbour arrays/wrappers with
owned offset/index arrays and `GetNeighbourIndices(int)`. All geometry and
adjacency are still computed eagerly. Same two-launch settings:

| Voronoi workload | O8 mean | CSR mean | O8 allocated | CSR allocated |
|---|---:|---:|---:|---:|
| 400 sites | 342.69 us | 318.88 us | 333.59 KB | 295.19 KB |
| 10,000 sites | 12,881.30 us | 10,002.88 us | 9,720.50 KB | 8,782.84 KB |
| 40,000 sites | 73,218.06 us | 56,807.16 us | 40,178.40 KB | 36,335.53 KB |
| Workload grid | 350.82 us | 310.44 us | 333.59 KB | 295.19 KB |
| Workload jittered grid | 535.62 us | 505.47 us | 473.15 KB | 434.26 KB |
| Workload high degree | 31.21 us | 28.01 us | 51.28 KB | 46.94 KB |

The 40,000-site means improve about 22% and allocated bytes about 9.6%
relative to O8. The 400-site factory distribution has multiple modes; its
timing is less conclusive than the large-input result. Neighbour traversal is
covered by a zero-allocation regression and compared with primal-mesh adjacency.
Cells and polygon objects remain unchanged; this is not the full flat-vertex
representation proposed in O2.

### O6: pre-sized compact directed-edge keys

Final polygon side counts size the edge set once. Keys contain two packed
32-bit points, use mixed endpoint hashing rather than plain `ulong` XOR hashing,
and preserve edge direction. Published output still contains complete `Edge`
values, produced eagerly. Same two-launch settings:

| Voronoi workload | CSR mean | Compact/pre-sized mean | CSR allocated | Compact/pre-sized allocated |
|---|---:|---:|---:|---:|
| 400 sites | 318.88 us | 295.17 us | 295.19 KB | 233.21 KB |
| 10,000 sites | 10,002.88 us | 9,330.42 us | 8,782.84 KB | 5,655.49 KB |
| 40,000 sites | 56,807.16 us | 57,296.33 us | 36,335.53 KB | 22,877.57 KB |
| Workload grid | 310.44 us | 300.38 us | 295.19 KB | 233.21 KB |
| Workload jittered grid | 505.47 us | 420.09 us | 434.26 KB | 269.34 KB |
| Workload high degree | 28.01 us | 25.98 us | 46.94 KB | 29.95 KB |

The 40,000-site runtime intervals overlap; this case is a memory win, not a
demonstrated incremental speedup. Allocated bytes decrease about 37% there.
An initial compact-key variant without capacity sizing regressed the small grid
workload (330.61 us versus 310.44 us); it was not accepted. Sizing from finalized
side counts removed repeated set growth and produced the results above.

### O1: local legalization cursor and invariant hull hashing

Keep the legalization cursor/span local while the call-scoped owner handles
only cold pooled growth. Hoist the hull probe key outside its inner loop.
Same two-launch settings; core/Delaunay allocation is unchanged.

| Workload | Relevant previous mean | O1 mean |
|---|---:|---:|
| Core, 40,000 sites, unchecked | 14,866.50 us (G0) | 12,693.43 us |
| Core, 40,000 sites, duplicate check | 14,985.24 us (G0) | 13,400.10 us |
| Delaunay, 400 sites | 74.09 us (O7) | 65.28 us |
| Delaunay, 10,000 sites | 3,774.25 us (O7) | 3,232.74 us |
| Delaunay, 40,000 sites | 17,903.06 us (O7) | 15,440.40 us |
| Voronoi, 40,000 sites | 57,296.33 us (O6) | 54,421.19 us |

The core and Delaunay code did not change between their named previous stage
and O1. The checked-core distribution has multiple modes. The main core result
is an approximately 11-15% mean reduction relative to G0, retaining the
growable-stack correctness fix rather than returning to silent overflow.

### Execution status and limits of these measurements

Accepted work covers G0's seed/degeneracy/stack gates, O7 preparation, O8 hull
rays, O2's incremental CSR variant, O6's compact/pre-sized directed-edge
publication, and O1's local cursor/invariant-key changes. The original result
still owns `Cell`/`Polygon` objects; no lazy output or reduced-work mode was used.

For 40,000-site full Voronoi creation, the earlier G0 versus O1 observation was
91.46 ms versus 54.42 ms, and 41,427.87 KB versus approximately 22,878 KB allocated
per call. This is an observed 40.5% lower mean time and 44.8% lower allocation,
not a confirmed uncontended speedup. These
are sequential, two-launch benchmark runs, not a randomized interleaved
experiment. Runtime variance, JIT tiering, hardware load, and GC can influence
the comparison. Allocated bytes are not retained-memory or peak-RSS figures.

The full flattened-cell/vertex rewrite, bounded clipping writers, polygon fast
paths, shared traversal, expanded workspace pooling, indexed Delaunay output,
alternative sorts/layouts, parallel creation, and half-plane clipping remain
unimplemented options. Further work should first collect current CPU/allocation
profiles and include irregular/clustered, translated thin, mostly-hull, and
sanitization workloads; existing end-to-end fixtures do not cover that complete
matrix. No claim is made that all fourteen plan options are complete or that
the sampled exact-predicate tests prove every integer-domain input correct.

Regression coverage now also includes a warm-pool full-diagram allocation
ceiling (400-site grid, 240 KiB) and old-result stability across concurrent
creation, duplicate rejection, and subsequent successful reuse.

### O7 follow-up: heavily sanitized input

The normal, unsanitized path still snapshots and fills coordinates in one pass.
The sanitized path now determines the accepted sites before allocating their
coordinates. This deliberately uses a second pass over accepted sites rather
than retaining coordinate capacity for every rejected input site.

For 10,000 input sites reduced to three, coordinate payload falls from 160,000
bytes in the initial O7 variant to 48 bytes. Regressions verify exact coordinate
length/order and total preparation allocation at most 82,048 bytes, including
the input-sized point snapshot, for both duplicate-heavy and outside-heavy
inputs. These tests failed before the fix and pass afterward. This restores
the original sanitized path's coordinate-memory scaling; no sanitized runtime
improvement is claimed.

## Earlier full-suite measurements

```
BenchmarkDotNet v0.15.8, Windows 11 (10.0.26100.8893/24H2/2024Update/HudsonValley)
Intel Core i7-9700K CPU 3.60GHz (Coffee Lake), 1 CPU, 8 logical and 8 physical cores
.NET SDK 10.0.400-preview.0.26322.102
  [Host] : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v3
```

## D3DelaunayFactoryBenchmarks

| Method           | Mean         | Error      | StdDev     | Allocated  |
|----------------- |-------------:|-----------:|-----------:|-----------:|
| Create_100x100   |     88.36 μs |   2.785 μs |   1.842 μs |   46.21 KB |
| Create_500x500   |  3,630.19 μs | 151.704 μs |  90.277 μs | 1167.74 KB |
| Create_1000x1000 | 16,986.10 μs | 723.838 μs | 478.774 μs | 4679.08 KB |

## D3VoronoiFactoryBenchmarks

| Method           | Mean        | Error       | StdDev      | Allocated   |
|----------------- |------------:|------------:|------------:|------------:|
| Create_100x100   |    371.2 μs |    10.59 μs |     7.01 μs |   346.11 KB |
| Create_500x500   | 15,670.5 μs |   892.56 μs |   590.38 μs | 10035.29 KB |
| Create_1000x1000 | 77,850.1 μs | 5,578.07 μs | 3,689.55 μs | 41427.86 KB |

## MapboxDelaunatorFactoryBenchmarks

| Method           | RejectDuplicates | Mean         | Error      | StdDev     | Allocated  |
|----------------- |----------------- |-------------:|-----------:|-----------:|-----------:|
| **Create_100x100**   | **False**            |     **67.03 μs** |   **3.202 μs** |   **2.118 μs** |   **19.05 KB** |
| Create_500x500   | False            |  3,070.85 μs | 183.497 μs | 121.372 μs |   470.4 KB |
| Create_1000x1000 | False            | 14,490.84 μs | 895.182 μs | 592.108 μs | 1878.35 KB |
| **Create_100x100**   | **True**             |     **67.92 μs** |   **5.185 μs** |   **3.430 μs** |   **19.05 KB** |
| Create_500x500   | True             |  3,149.22 μs | 217.698 μs | 143.994 μs |   470.4 KB |
| Create_1000x1000 | True             | 14,952.44 μs | 703.016 μs | 465.002 μs | 1878.34 KB |

## EdgeBenchmarks

| Method              | Mean       | Error     | StdDev    | Allocated |
|-------------------- |-----------:|----------:|----------:|----------:|
| HasIntersection     |  8.5958 ns | 0.4683 ns | 0.3098 ns |         - |
| TryFindIntersection | 16.0876 ns | 1.0070 ns | 0.6661 ns |         - |
| GetBoundingBox      |  4.3223 ns | 0.3039 ns | 0.2010 ns |         - |
| Interpolate         |  5.5754 ns | 0.2306 ns | 0.1525 ns |         - |
| Ctor_PointPoint     |  0.0162 ns | 0.0056 ns | 0.0037 ns |         - |
| Ctor_IntIntIntInt   |  0.2642 ns | 0.0121 ns | 0.0080 ns |         - |

## IntersectBenchmarks

| Method              | Mean     | Error    | StdDev   | Allocated |
|-------------------- |---------:|---------:|---------:|----------:|
| HasIntersection     | 10.83 ns | 0.097 ns | 0.064 ns |         - |
| TryFindIntersection | 18.25 ns | 0.075 ns | 0.045 ns |         - |

## GeometryWorkloadBenchmarks

| Method              | Workload  | Mean      | Error     | StdDev    | Allocated |
|-------------------- |---------- |----------:|----------:|----------:|----------:|
| **HasIntersection**     | **Small**     |  **9.517 ns** | **0.0349 ns** | **0.0231 ns** |         **-** |
| TryFindIntersection | Small     | 18.326 ns | 0.0642 ns | 0.0336 ns |         - |
| **HasIntersection**     | **Screen**    |  **9.534 ns** | **0.0885 ns** | **0.0585 ns** |         **-** |
| TryFindIntersection | Screen    | 18.263 ns | 0.1076 ns | 0.0640 ns |         - |
| **HasIntersection**     | **Boundary**  |  **9.472 ns** | **0.0915 ns** | **0.0545 ns** |         **-** |
| TryFindIntersection | Boundary  | 18.301 ns | 0.1013 ns | 0.0603 ns |         - |
| **HasIntersection**     | **Irregular** |  **9.475 ns** | **0.0546 ns** | **0.0286 ns** |         **-** |
| TryFindIntersection | Irregular | 18.109 ns | 0.3414 ns | 0.2031 ns |         - |

## VoronoiWorkloadBenchmarks

| Method | Workload     | Mean      | Error    | StdDev   | Allocated |
|------- |------------- |----------:|---------:|---------:|----------:|
| **Create** | **Grid**         | **388.17 μs** | **6.794 μs** | **4.494 μs** | **346.11 KB** |
| **Create** | **JitteredGrid** | **588.25 μs** | **7.783 μs** | **4.070 μs** | **485.67 KB** |
| **Create** | **HighDegree**   |  **34.23 μs** | **1.846 μs** | **1.221 μs** |  **52.59 KB** |

## PolygonBenchmarks

| Method                                                    | Mean      | Error     | StdDev    | Allocated |
|---------------------------------------------------------- |----------:|----------:|----------:|----------:|
| Ctor                                                      | 153.03 ns |  4.849 ns |  3.208 ns |     216 B |
| Contains_Polygon                                          |  23.61 ns |  0.692 ns |  0.458 ns |         - |
| HasOverlap                                                |  10.67 ns |  0.428 ns |  0.283 ns |         - |
| IsEquivalentTo                                            |  14.70 ns |  0.781 ns |  0.517 ns |         - |
| TryIntersect_WithIntersection                             | 446.70 ns | 23.179 ns | 15.331 ns |     264 B |
| TryIntersect_WithoutIntersection                          | 159.32 ns |  7.352 ns |  4.863 ns |         - |
| TryFindBoundaryIntersections_Edge_WithIntersections       |  72.59 ns |  4.623 ns |  3.058 ns |      64 B |
| TryFindBoundaryIntersections_Edge_WithoutIntersections    |  27.46 ns |  1.824 ns |  1.207 ns |         - |
| TryFindBoundaryIntersections_Polygon_WithIntersections    | 161.78 ns |  4.563 ns |  2.715 ns |      80 B |
| TryFindBoundaryIntersections_Polygon_WithoutIntersections |  98.82 ns |  4.982 ns |  3.295 ns |         - |
| HasIntersection_Edge                                      |  10.67 ns |  0.678 ns |  0.448 ns |         - |
| HasIntersection_Polygon                                   |  10.41 ns |  0.361 ns |  0.239 ns |         - |
| HasIntersection_EdgeArray                                 |  21.02 ns |  1.003 ns |  0.663 ns |         - |

## RectangleBenchmarks

| Method                      | Mean      | Error     | StdDev    | Allocated |
|---------------------------- |----------:|----------:|----------:|----------:|
| Contains_Rect               | 1.7004 ns | 0.1190 ns | 0.0787 ns |         - |
| Contains_IRect              | 2.5669 ns | 0.1576 ns | 0.0824 ns |         - |
| Contains_Point              | 1.1404 ns | 0.0846 ns | 0.0503 ns |         - |
| Contains_IntInt             | 0.4184 ns | 0.1132 ns | 0.0749 ns |         - |
| IsEquivalentTo_Rect         | 2.4333 ns | 0.2554 ns | 0.1689 ns |         - |
| IsEquivalentTo_IRect        | 2.7006 ns | 0.0793 ns | 0.0524 ns |         - |
| IsEquivalentTo_PointPoint   | 0.8603 ns | 0.0500 ns | 0.0331 ns |         - |
| IsEquivalentTo_IntIntIntInt | 0.8164 ns | 0.0636 ns | 0.0421 ns |         - |

## SimpleQuadTreeNodeBenchmarks

| Method             | Job        | InvocationCount | UnrollFactor | Mean            | Error          | StdDev         | Allocated |
|------------------- |----------- |---------------- |------------- |----------------:|---------------:|---------------:|----------:|
| Insert             | Job-NXGAMU | 1               | 1            |   2,320.0000 ns |    750.1955 ns |    496.2078 ns |         - |
| Count              | Job-AKPLXZ | Default         | 16           |       0.0807 ns |      0.1080 ns |      0.0714 ns |         - |
| GetSubTreeContents | Job-AKPLXZ | Default         | 16           | 355,693.4239 ns | 28,252.3682 ns | 18,687.1923 ns |  240103 B |
| Query              | Job-AKPLXZ | Default         | 16           |   2,246.1712 ns |     62.0565 ns |     41.0465 ns |     776 B |
| QueryVisitor       | Job-AKPLXZ | Default         | 16           |   1,482.1865 ns |     23.6556 ns |     14.0771 ns |         - |

## IntegerRasterizerBenchmarks

| Method                     | Mean         | Error        | StdDev       | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------- |-------------:|-------------:|-------------:|------:|--------:|----------:|------------:|
| FillSmallRaw_PerSpan       |     235.1 ns |      8.46 ns |      5.60 ns | 0.001 |    0.00 |         - |          NA |
| FillSmallValidated_PerSpan |     157.6 ns |      6.34 ns |      4.19 ns | 0.000 |    0.00 |         - |          NA |
| FillPolygon_PerPixel       | 324,961.6 ns | 16,878.52 ns | 11,164.09 ns | 1.001 |    0.05 |         - |          NA |
| FillPolygon_PerSpan        | 103,005.4 ns |  6,230.86 ns |  4,121.33 ns | 0.317 |    0.02 |         - |          NA |
| FillTriangle_PerPixel      | 195,515.6 ns | 31,703.35 ns | 20,969.80 ns | 0.602 |    0.06 |         - |          NA |
| FillTriangle_PerSpan       |  63,514.6 ns |  3,982.96 ns |  2,634.48 ns | 0.196 |    0.01 |         - |          NA |
| Outline_PerPixel           |   6,647.0 ns |    327.10 ns |    216.36 ns | 0.020 |    0.00 |         - |          NA |
| Outline_PerSpan            |   6,148.5 ns |    185.75 ns |    110.53 ns | 0.019 |    0.00 |         - |          NA |

## TriangleRepresentationBenchmarks

| Method             | Count | Mean           | Error           | StdDev         | Allocated |
|------------------- |------ |---------------:|----------------:|---------------:|----------:|
| **ConstructReference** | **16**    |     **123.313 ns** |       **4.7437 ns** |      **2.8229 ns** |     **792 B** |
| ConstructValue     | 16    |      56.520 ns |       4.6741 ns |      2.7815 ns |     408 B |
| TraverseReference  | 16    |      10.236 ns |       0.2998 ns |      0.1784 ns |         - |
| TraverseValue      | 16    |       8.847 ns |       0.2791 ns |      0.1661 ns |         - |
| CopyReference      | 16    |      11.498 ns |       0.7556 ns |      0.4496 ns |         - |
| CopyValue          | 16    |       9.863 ns |       0.5182 ns |      0.3428 ns |         - |
| **ConstructReference** | **2048**  |  **15,399.714 ns** |   **1,648.9538 ns** |  **1,090.6808 ns** |   **98328 B** |
| ConstructValue     | 2048  |   5,656.917 ns |     467.9060 ns |    309.4909 ns |   49176 B |
| TraverseReference  | 2048  |   1,591.787 ns |      37.9386 ns |     19.8426 ns |         - |
| TraverseValue      | 2048  |   1,324.015 ns |      48.1020 ns |     28.6247 ns |         - |
| CopyReference      | 2048  |     399.048 ns |      11.6250 ns |      6.9178 ns |         - |
| CopyValue          | 2048  |   1,050.252 ns |      34.1314 ns |     20.3111 ns |         - |
| **ConstructReference** | **4096**  |  **29,116.643 ns** |   **2,272.6129 ns** |  **1,503.1927 ns** |  **196632 B** |
| ConstructValue     | 4096  |  45,114.322 ns |   4,334.1033 ns |  2,866.7410 ns |   98338 B |
| TraverseReference  | 4096  |   3,467.532 ns |     217.7374 ns |    144.0198 ns |         - |
| TraverseValue      | 4096  |   2,793.185 ns |     272.2243 ns |    180.0595 ns |         - |
| CopyReference      | 4096  |   1,071.790 ns |      47.2039 ns |     31.2225 ns |         - |
| CopyValue          | 4096  |   2,614.137 ns |      44.3099 ns |     26.3681 ns |         - |
| **ConstructReference** | **16384** | **933,290.023 ns** | **114,847.3101 ns** | **68,343.7921 ns** |  **786467 B** |
| ConstructValue     | 16384 |  61,222.409 ns |   2,868.0194 ns |  1,897.0173 ns |  393249 B |
| TraverseReference  | 16384 |  18,010.208 ns |   1,032.4372 ns |    682.8933 ns |         - |
| TraverseValue      | 16384 |  12,997.640 ns |     448.0413 ns |    266.6222 ns |         - |
| CopyReference      | 16384 |   4,173.644 ns |     260.1456 ns |    172.0702 ns |         - |
| CopyValue          | 16384 |  12,474.066 ns |     787.7602 ns |    521.0546 ns |         - |

## SearchableVoronoiBenchmarks

| Method        | QuerySize | Mean       | Error     | StdDev    | Allocated |
|-------------- |---------- |-----------:|----------:|----------:|----------:|
| **Search**        | **20**        |   **289.8 ns** |  **21.52 ns** |  **14.23 ns** |      **88 B** |
| SearchVisitor | 20        |   210.2 ns |  13.10 ns |   8.67 ns |         - |
| **Search**        | **200**       | **7,920.5 ns** | **665.87 ns** | **440.43 ns** |    **8384 B** |
| SearchVisitor | 200       | 2,742.7 ns | 163.49 ns | 108.14 ns |         - |

## PointBenchmarks

| Method                  | Mean       | Error     | StdDev    | Median     | Allocated |
|------------------------ |-----------:|----------:|----------:|-----------:|----------:|
| Deconstruct             |  0.0000 ns | 0.0000 ns | 0.0000 ns |  0.0000 ns |         - |
| ToStringBenchmark       | 43.6398 ns | 3.3793 ns | 2.2352 ns | 43.3599 ns |      48 B |
| IsAdjacentTo_Orthogonal |  3.4669 ns | 0.1904 ns | 0.1260 ns |  3.4567 ns |         - |
| IsAdjacentTo_Diagonal   |  3.3978 ns | 0.2022 ns | 0.1338 ns |  3.3965 ns |         - |
| Add_Point               |  0.2284 ns | 0.0542 ns | 0.0323 ns |  0.2167 ns |         - |
| Add_IntInt              |  0.2482 ns | 0.0760 ns | 0.0503 ns |  0.2314 ns |         - |
| Subtract_Point          |  0.1470 ns | 0.0437 ns | 0.0228 ns |  0.1445 ns |         - |
| Subtract_IntInt         |  0.2945 ns | 0.1764 ns | 0.1049 ns |  0.2884 ns |         - |
| Negate                  |  0.2402 ns | 0.0740 ns | 0.0490 ns |  0.2235 ns |         - |
| Operator_Add            |  0.1882 ns | 0.0281 ns | 0.0147 ns |  0.1850 ns |         - |
| Operator_Subtract       |  0.2169 ns | 0.0381 ns | 0.0199 ns |  0.2110 ns |         - |
| Operator_Negate         |  0.3131 ns | 0.0871 ns | 0.0576 ns |  0.3183 ns |         - |
| ShiftRight              |  0.2138 ns | 0.0718 ns | 0.0475 ns |  0.1890 ns |         - |
| And                     |  0.2022 ns | 0.0571 ns | 0.0340 ns |  0.1919 ns |         - |
| Ctor                    |  0.0193 ns | 0.0405 ns | 0.0268 ns |  0.0064 ns |         - |
| ManhattanDistance       |  3.4305 ns | 0.2316 ns | 0.1532 ns |  3.3571 ns |         - |
| ChebyshevDistance       |  3.3396 ns | 0.2547 ns | 0.1685 ns |  3.2554 ns |         - |
| DistanceSquared         |  3.0078 ns | 0.1460 ns | 0.0869 ns |  2.9831 ns |         - |
| Operator_Equals         |  0.1926 ns | 0.0442 ns | 0.0263 ns |  0.1873 ns |         - |
| Operator_NotEquals      |  0.0214 ns | 0.0391 ns | 0.0259 ns |  0.0073 ns |         - |
| Equals_Object           |  0.2002 ns | 0.0343 ns | 0.0204 ns |  0.1945 ns |         - |
| Equals_IEquatable       |  0.2260 ns | 0.0286 ns | 0.0149 ns |  0.2229 ns |         - |
| GetHashCode_Single      |  0.7552 ns | 0.0369 ns | 0.0193 ns |  0.7502 ns |         - |
| HashSet_Contains        |  5.6320 ns | 0.2535 ns | 0.1677 ns |  5.6136 ns |         - |
| Dictionary_TryGetValue  |  5.8721 ns | 0.2532 ns | 0.1507 ns |  5.8312 ns |         - |
| HashSet_Build           |  7.1023 ns | 0.1668 ns | 0.0872 ns |  7.0853 ns |      22 B |
| Min                     |  0.1805 ns | 0.0713 ns | 0.0472 ns |  0.1542 ns |         - |
| Max                     |  0.2541 ns | 0.0586 ns | 0.0349 ns |  0.2449 ns |         - |

## DenseGridSourceBenchmarks

| Method                              | Size | Mean         | Error       | StdDev      | Allocated |
|------------------------------------ |----- |-------------:|------------:|------------:|----------:|
| **GetOccupiedRuns_Cached**              | **64**   |     **118.7 ns** |     **0.96 ns** |     **0.50 ns** |         **-** |
| TryClearCell_TrySetCell_RebuildRuns | 64   |     115.6 ns |     4.07 ns |     2.70 ns |         - |
| IsOccupied_Scan                     | 64   |   4,209.7 ns |   186.56 ns |   111.02 ns |         - |
| GetCell_Scan                        | 64   |   4,033.9 ns |   228.59 ns |   151.20 ns |         - |
| TryGetRow_Scan                      | 64   |   3,974.3 ns |   126.58 ns |    83.73 ns |         - |
| **GetOccupiedRuns_Cached**              | **256**  |     **494.2 ns** |     **7.41 ns** |     **4.90 ns** |         **-** |
| TryClearCell_TrySetCell_RebuildRuns | 256  |     656.1 ns |    19.30 ns |    11.49 ns |         - |
| IsOccupied_Scan                     | 256  | 124,137.4 ns | 1,280.68 ns |   669.82 ns |         - |
| GetCell_Scan                        | 256  |  65,188.4 ns | 1,777.62 ns | 1,175.79 ns |         - |
| TryGetRow_Scan                      | 256  |  63,142.5 ns | 1,954.48 ns | 1,292.77 ns |         - |

## GridAssemblyBenchmarks

| Method                            | Size | Mean           | Error         | StdDev       | Allocated |
|---------------------------------- |----- |---------------:|--------------:|-------------:|----------:|
| **TryAttach_TryDetach**               | **64**   |   **319,190.4 ns** |   **7,359.74 ns** |  **4,868.01 ns** |   **32208 B** |
| TryGetPlacementAt_Scan            | 64   |   100,632.8 ns |   5,622.71 ns |  3,719.08 ns |         - |
| TryRemoveCell_TryAddCell_Interior | 64   |       500.5 ns |      12.78 ns |      8.46 ns |         - |
| TryRemoveCell_TryAddCell_Seam     | 64   |       699.9 ns |       8.79 ns |      5.81 ns |         - |
| **TryAttach_TryDetach**               | **256**  | **5,383,918.1 ns** | **125,850.17 ns** | **74,891.42 ns** |  **330456 B** |
| TryGetPlacementAt_Scan            | 256  | 1,815,641.0 ns |  78,979.68 ns | 52,240.17 ns |         - |
| TryRemoveCell_TryAddCell_Interior | 256  |     1,899.1 ns |      72.96 ns |     48.26 ns |         - |
| TryRemoveCell_TryAddCell_Seam     | 256  |     2,310.7 ns |     116.52 ns |     77.07 ns |         - |

## GridCompilerBenchmarks

| Method  | Size | ChunkSize | Mean      | Error     | StdDev    | Allocated |
|-------- |----- |---------- |----------:|----------:|----------:|----------:|
| **Compile** | **64**   | **32**        |  **55.19 μs** |  **3.266 μs** |  **2.160 μs** | **114.28 KB** |
| **Compile** | **64**   | **64**        |  **42.24 μs** |  **2.930 μs** |  **1.938 μs** |  **93.23 KB** |
| **Compile** | **256**  | **32**        | **510.79 μs** | **19.282 μs** | **10.085 μs** | **937.03 KB** |
| **Compile** | **256**  | **64**        | **306.80 μs** | **23.948 μs** | **15.840 μs** | **595.37 KB** |

## CompiledGridAssemblyBenchmarks

| Method                              | Size | Fragmented | Mean             | Error          | StdDev         | Allocated |
|------------------------------------ |----- |----------- |-----------------:|---------------:|---------------:|----------:|
| **Commit_AllChunksDirty**               | **64**   | **False**      |    **11,765.612 ns** |    **478.5538 ns** |    **284.7797 ns** |         **-** |
| Commit_OneChunkDirty                | 64   | False      |       876.892 ns |     51.4922 ns |     34.0589 ns |         - |
| Commit_NothingDirty                 | 64   | False      |         8.565 ns |      0.6523 ns |      0.4314 ns |         - |
| TryRemoveCell_TryAddCell_Propagated | 64   | False      |     1,175.320 ns |     53.1676 ns |     35.1671 ns |         - |
| **Commit_AllChunksDirty**               | **64**   | **True**       |    **88,298.359 ns** |  **5,443.0678 ns** |  **3,600.2524 ns** |         **-** |
| Commit_OneChunkDirty                | 64   | True       |     6,229.585 ns |    123.1655 ns |     73.2938 ns |         - |
| Commit_NothingDirty                 | 64   | True       |         9.612 ns |      0.4560 ns |      0.3016 ns |         - |
| TryRemoveCell_TryAddCell_Propagated | 64   | True       |     1,805.689 ns |     70.7145 ns |     46.7733 ns |         - |
| **Commit_AllChunksDirty**               | **256**  | **False**      |   **184,416.575 ns** |  **9,558.4927 ns** |  **5,688.1057 ns** |         **-** |
| Commit_OneChunkDirty                | 256  | False      |       788.243 ns |     60.3433 ns |     39.9134 ns |         - |
| Commit_NothingDirty                 | 256  | False      |         8.413 ns |      0.3486 ns |      0.2074 ns |         - |
| TryRemoveCell_TryAddCell_Propagated | 256  | False      |     1,918.436 ns |     56.8822 ns |     33.8497 ns |         - |
| **Commit_AllChunksDirty**               | **256**  | **True**       | **1,459,640.657 ns** | **76,319.1440 ns** | **45,416.2984 ns** |         **-** |
| Commit_OneChunkDirty                | 256  | True       |     5,970.446 ns |    430.4545 ns |    284.7190 ns |         - |
| Commit_NothingDirty                 | 256  | True       |         9.619 ns |      1.1278 ns |      0.7459 ns |         - |
| TryRemoveCell_TryAddCell_Propagated | 256  | True       |     2,353.191 ns |     25.2697 ns |     13.2165 ns |         - |

## CompiledGridAssemblyMutationBenchmarks

| Method                    | Size | Mean        | Error       | StdDev      | Allocated  |
|-------------------------- |----- |------------:|------------:|------------:|-----------:|
| **Bind**                      | **64**   |    **186.0 μs** |    **16.86 μs** |     **8.82 μs** |   **64.77 KB** |
| ConnectivityBuilder_Build | 64   | 10,011.1 μs | 4,901.05 μs | 3,241.74 μs |   16.77 KB |
| CreateVacuumLayer         | 64   |    179.8 μs |    10.33 μs |     6.15 μs |   16.77 KB |
| **Bind**                      | **256**  |    **905.5 μs** |    **52.66 μs** |    **27.54 μs** | **1033.21 KB** |
| ConnectivityBuilder_Build | 256  | 17,113.0 μs |   320.70 μs |   190.84 μs |   265.2 KB |
| CreateVacuumLayer         | 256  |  2,545.9 μs |   260.44 μs |   172.27 μs |   265.2 KB |

## TopologyLocalityBenchmarks

| Method         | Scale | Workload      | Mean             | Error           | StdDev          | Allocated |
|--------------- |------ |-------------- |-----------------:|----------------:|----------------:|----------:|
| **EditUnobserved** | **16**    | **Chunks**        |       **251.765 ns** |       **5.5172 ns** |       **2.8856 ns** |         **-** |
| EditCompiled   | 16    | Chunks        |       725.738 ns |      14.3506 ns |       7.5056 ns |         - |
| CommitClean    | 16    | Chunks        |         8.573 ns |       0.4258 ns |       0.2534 ns |         - |
| CommitOneDirty | 16    | Chunks        |       719.007 ns |      14.6720 ns |       7.6737 ns |         - |
| CommitAllDirty | 16    | Chunks        |    12,120.412 ns |     737.4470 ns |     438.8429 ns |         - |
| CompileAndBind | 16    | Chunks        |    46,659.182 ns |   3,238.4821 ns |   2,142.0554 ns |  163248 B |
| **EditUnobserved** | **16**    | **Fragmentation** |       **270.246 ns** |      **10.1740 ns** |       **6.7295 ns** |         **-** |
| EditCompiled   | 16    | Fragmentation |       738.842 ns |      53.3080 ns |      35.2599 ns |         - |
| CommitClean    | 16    | Fragmentation |        10.082 ns |       0.5018 ns |       0.3319 ns |         - |
| CommitOneDirty | 16    | Fragmentation |       769.299 ns |      20.8474 ns |      13.7893 ns |         - |
| CommitAllDirty | 16    | Fragmentation |     6,051.967 ns |     276.5237 ns |     182.9033 ns |         - |
| CompileAndBind | 16    | Fragmentation |    31,023.728 ns |   2,520.8407 ns |   1,667.3800 ns |  130432 B |
| **EditUnobserved** | **16**    | **Placements**    |       **258.697 ns** |      **15.0213 ns** |       **9.9356 ns** |         **-** |
| EditCompiled   | 16    | Placements    |       699.712 ns |      29.2246 ns |      19.3303 ns |         - |
| CommitClean    | 16    | Placements    |         9.513 ns |       0.6481 ns |       0.4287 ns |         - |
| CommitOneDirty | 16    | Placements    |       721.478 ns |       8.8754 ns |       4.6420 ns |         - |
| CommitAllDirty | 16    | Placements    |     5,977.214 ns |      92.3156 ns |      61.0611 ns |         - |
| CompileAndBind | 16    | Placements    |   164,270.713 ns |  20,078.7597 ns |  13,280.8563 ns | 1281008 B |
| **EditUnobserved** | **16**    | **Seams**         |       **255.269 ns** |      **11.3269 ns** |       **7.4921 ns** |         **-** |
| EditCompiled   | 16    | Seams         |       878.230 ns |      44.5774 ns |      29.4852 ns |         - |
| CommitClean    | 16    | Seams         |         9.782 ns |       0.5783 ns |       0.3825 ns |         - |
| CommitOneDirty | 16    | Seams         |       804.853 ns |      32.5554 ns |      21.5334 ns |         - |
| CommitAllDirty | 16    | Seams         |   103,639.204 ns |   6,057.0202 ns |   4,006.3438 ns |         - |
| CompileAndBind | 16    | Seams         | 1,981,111.458 ns | 101,690.0054 ns |  67,261.6423 ns | 2408584 B |
| **EditUnobserved** | **256**   | **Chunks**        |       **220.080 ns** |       **8.4788 ns** |       **5.6082 ns** |         **-** |
| EditCompiled   | 256   | Chunks        |       824.831 ns |      29.7204 ns |      19.6582 ns |         - |
| CommitClean    | 256   | Chunks        |         9.821 ns |       0.2495 ns |       0.1485 ns |         - |
| CommitOneDirty | 256   | Chunks        |       846.219 ns |      26.9033 ns |      16.0097 ns |         - |
| CommitAllDirty | 256   | Chunks        |   218,207.967 ns |  13,251.5853 ns |   8,765.1032 ns |         - |
| CompileAndBind | 256   | Chunks        | 1,069,587.422 ns |  74,229.2707 ns |  49,098.0666 ns | 2295365 B |
| **EditUnobserved** | **256**   | **Fragmentation** |       **206.289 ns** |      **13.5063 ns** |       **8.9336 ns** |         **-** |
| EditCompiled   | 256   | Fragmentation |       761.548 ns |      33.8980 ns |      20.1722 ns |         - |
| CommitClean    | 256   | Fragmentation |         8.336 ns |       0.4653 ns |       0.3078 ns |         - |
| CommitOneDirty | 256   | Fragmentation |       757.086 ns |      49.2656 ns |      32.5862 ns |         - |
| CommitAllDirty | 256   | Fragmentation |    44,961.288 ns |     953.1461 ns |     498.5139 ns |         - |
| CompileAndBind | 256   | Fragmentation |   293,592.599 ns |  36,003.2117 ns |  23,813.8954 ns |  622174 B |
| **EditUnobserved** | **256**   | **Placements**    |       **266.369 ns** |       **7.7893 ns** |       **4.6353 ns** |         **-** |
| EditCompiled   | 256   | Placements    |       768.025 ns |      32.8946 ns |      21.7578 ns |         - |
| CommitClean    | 256   | Placements    |         8.078 ns |       0.3488 ns |       0.2307 ns |         - |
| CommitOneDirty | 256   | Placements    |       796.888 ns |      31.4749 ns |      20.8187 ns |         - |
| CommitAllDirty | 256   | Placements    |     6,895.566 ns |     396.6891 ns |     262.3853 ns |         - |
| CompileAndBind | 256   | Placements    |   156,615.204 ns |  12,707.4396 ns |   7,561.9935 ns | 1301240 B |
| **EditUnobserved** | **256**   | **Seams**         |       **701.348 ns** |      **30.6582 ns** |      **18.2442 ns** |         **-** |
| EditCompiled   | 256   | Seams         |     1,223.856 ns |      47.1661 ns |      31.1974 ns |         - |
| CommitClean    | 256   | Seams         |        10.256 ns |       0.3019 ns |       0.1796 ns |         - |
| CommitOneDirty | 256   | Seams         |       849.091 ns |      38.1032 ns |      25.2029 ns |         - |
| CommitAllDirty | 256   | Seams         |   109,254.610 ns |   5,111.5005 ns |   3,380.9411 ns |         - |
| CompileAndBind | 256   | Seams         | 2,886,456.429 ns | 270,227.5840 ns | 178,738.8155 ns | 3522478 B |

## ConnectivityBuilderBenchmarks

| Method            | Size | Mean       | Error     | StdDev    | Allocated |
|------------------ |----- |-----------:|----------:|----------:|----------:|
| **Update_SingleCell** | **64**   |   **1.023 μs** | **0.0453 μs** | **0.0300 μs** |         **-** |
| Update_SeamCell   | 64   |   1,127 μs | 0.0556 μs | 0.0368 μs |         - |
| Update_32x32      | 64   | 107.906 μs | 6.7642 μs | 4.4741 μs |         - |
| **Update_SingleCell** | **256**  |   **1.440 μs** | **0.1060 μs** | **0.0701 μs** |         **-** |
| Update_SeamCell   | 256  |   1.485 μs | 0.0720 μs | 0.0428 μs |         - |
| Update_32x32      | 256  | 105.604 μs | 6.0142 μs | 3.9780 μs |         - |

## DirectionExtensionsBenchmarks

| Method            | Mean     | Error     | StdDev    | Allocated |
|------------------ |---------:|----------:|----------:|----------:|
| ToOffset          | 2.770 ns | 0.1357 ns | 0.0897 ns |         - |
| Opposite          | 2.882 ns | 0.1251 ns | 0.0828 ns |         - |
| TryGetOrthogonals | 1.302 ns | 0.0444 ns | 0.0264 ns |         - |
