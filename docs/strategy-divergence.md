# Strategy divergence investigation

The benchmark at commit `6e61ab2` reported different populations for the same seeded initial state. For the 102-agent row, BruteForce ended with 179 prey and SpatialHash with 184 prey after 200 ticks.

## Reproduction and first divergence

A temporary headless runner created the same `02_typical.json` scenario with seed 42, 100 prey and 2 predators. Both worlds started with byte-for-byte equal agent state and the same random source sequence.

At pre-tick 0 the neighbour sets were equal, but the result order was different. For agent 1, BruteForce returned `[48,52,59,83]` and SpatialHash returned `[52,83,48,59]`. The resulting steering force differed by `5.68434188608080149e-14` in one component. With the original code, the first state difference appeared after tick 1 for this run and the maximum position/velocity difference grew to `8.50655924717246876e+02` by tick 200. The populations were 179 and 184 prey.

The first observation confirms that floating-point summation is order-sensitive. It was not the only cause. `World.StepSimulation` rebuilt the index once, then updated agents sequentially. BruteForce reads the current positions on every query. SpatialHash kept each agent in the bucket from the start of the tick. After an agent crossed a bucket boundary, a later agent could see a stale candidate set. A focused test placed an agent at x=79 with velocity 140 and a stationary agent at x=82. After one tick the moved agent was within radius 2, but the stale SpatialHash bucket omitted it.

## Fix and verification

SpatialHash now updates an agent's bucket immediately after that agent's `Update` completes. The focused boundary test fails against the old implementation and passes after the fix.

A second temporary experiment sorted every query result by agent Id while preserving the incremental bucket update. With the same N=102, seed 42 and 200 ticks, the unsorted strategies first differed after tick 1 and reached a maximum difference of `5.17275111633352935e-12`, while the sorted strategies stayed exactly equal for all 200 ticks. This isolates the remaining divergence as expected floating-point order sensitivity. The corrected unsorted strategies returned the same final prey count, 179/179, in this reproduction.

The committed regression property is the neighbour-set test `BruteForceAndSpatialHash_KeepTheSameNeighborSetsAcrossTicks`, which checks all relevant query radii and species filters for 40 ticks. It guarantees the set of neighbours, not result order or bitwise-identical trajectories.
