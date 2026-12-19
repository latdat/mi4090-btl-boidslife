# Fault injection results

All injections were temporary and ran against the full command `dotnet test tests/BoidsLife.Tests -c Release`. Each fault was applied alone, the test run completed, and the modified file was restored with `git checkout -- <that file>`. The restore check was `git diff -- <that file>`, which was empty after every restoration.

| Fault | File and line | Temporary change | Failing tests | Restore check |
|---|---|---|---|---|
| FI-01 | `src/BoidsLife.Core/Model/LifeGrid.cs:15` | Conway survival `2 or 3` changed to `2 or 4` | 2 failures: `Preset02_Seed42_MatchesGoldenSnapshots`, `TC06_Block_RemainsUnchangedFor50Generations` | Empty diff for `LifeGrid.cs` |
| FI-02 | `src/BoidsLife.Core/Model/TorusSpace.cs:21` | `Wrap` returned the input position directly and skipped torus wrapping | 5 failures: `BruteForceAndSpatialHash_KeepTheSameNeighborSetsAcrossTicks`, `TC11_SameSeed_ProducesIdenticalPositionsAfter100Ticks`, `Controller_Reset_RestoresInitialStateWithSameSeed`, `Preset02_Seed42_MatchesGoldenSnapshots`, `TC08_TorusWrap_PositionBeyondBoundaryReappears` | Empty diff for `TorusSpace.cs` |
| FI-03 | `src/BoidsLife.Core/Model/SteeringBehaviors.cs:23` | Separation `force -= delta / distanceSquared` changed to `force += delta / distanceSquared` | 3 failures: `FleePredator_PreyAcceleratesAwayFromPredator`, `TC09_Separation_PushesAwayFromNeighbor`, `Preset02_Seed42_MatchesGoldenSnapshots` | Empty diff for `SteeringBehaviors.cs` |
| FI-04 | `src/BoidsLife.Core/Model/FlockMetrics.cs:19` | Removed the `agent.IsDead` filter so dead prey contributed to polarization | 0 failures, 56 passed | Empty diff for `FlockMetrics.cs` |

FI-04 is a test gap. Add a metric test with one moving prey and one dead moving prey, then assert that polarization ignores the dead agent. The existing metric tests cover parallel, opposite, rotation and zero-moving cases, but they do not cover dead prey.

No injected fault was committed. The clean implementation was rebuilt and the complete suite passed after the injection session.
