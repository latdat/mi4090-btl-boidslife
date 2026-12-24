# Fault injection results

Each fault was applied alone and checked with `dotnet test tests/BoidsLife.Tests -c Release`. FI-01 to FI-04 were first run in the working tree and restored with `git checkout -- <that file>`; `git diff -- <that file>` was empty after every restoration. On 24/12/2026 all ten faults were run against the 85-test suite in temporary copies of the repository, so the working tree was not touched. The failing tests below come from that run.

| Fault | File and line | Temporary change | Failing tests | Restore check |
|---|---|---|---|---|
| FI-01 | `src/BoidsLife.Core/Model/LifeGrid.cs:15` | Conway survival `2 or 3` changed to `2 or 4` | 3 failures: `PlantGrass_CreatesStableBlockAfterOneTick`, `Preset02_Seed42_MatchesGoldenSnapshots`, `TC06_Block_RemainsUnchangedFor50Generations` | Empty diff for `LifeGrid.cs` |
| FI-02 | `src/BoidsLife.Core/Model/TorusSpace.cs:21` | `Wrap` returned the input position directly and skipped torus wrapping | 7 failures: `BruteForceAndSpatialHash_KeepTheSameNeighborSetsAcrossTicks`, `TC11_SameSeed_ProducesIdenticalPositionsAfter100Ticks`, `Controller_Reset_RestoresInitialStateWithSameSeed`, `Preset02_Seed42_MatchesGoldenSnapshots`, `TC08_TorusWrap_PositionBeyondBoundaryReappears`, `Controller_SwitchNeighborSearch_MatchesOtherAlgorithmNeighborSetsImmediatelyAndFor20Ticks` (2 cases) | Empty diff for `TorusSpace.cs` |
| FI-03 | `src/BoidsLife.Core/Model/SteeringBehaviors.cs:23` | Separation `force -= delta / distanceSquared` changed to `force += delta / distanceSquared` | 2 failures: `TC09_Separation_PushesAwayFromNeighbor`, `Preset02_Seed42_MatchesGoldenSnapshots` | Empty diff for `SteeringBehaviors.cs` |
| FI-04 | `src/BoidsLife.Core/Model/FlockMetrics.cs:19` | Removed the `agent.IsDead` filter so dead prey contributed to polarization | 1 failure: `Polarization_IgnoresDeadMovingPrey` | Empty diff for `FlockMetrics.cs` |
| FI-05 | `src/BoidsLife.Core/Model/AutonomousAgent.cs:76` | Starvation check `Energy <= 0` changed to `false` | 1 failure: `Prey_WithoutEnoughEnergy_StarvesAndIsRemoved` | Temporary copy |
| FI-06 | `src/BoidsLife.Core/Model/Predator.cs:41` | Energy gained from a catch doubled | 1 failure: `Predator_CatchingPrey_GainsCatchEnergyMinusItsOwnCost` | Temporary copy |
| FI-07 | `src/BoidsLife.Core/Model/World.cs:149` | `MaxAgents` check in `ResolveBirths` changed to `false` | 1 failure: `Births_StopAtMaxAgents` | Temporary copy |
| FI-08 | `src/BoidsLife.Core/Model/Predator.cs:44` | Predator used `PreyBaseEnergyCost` instead of `PredatorBaseEnergyCost` | 1 failure: `Predator_CatchingPrey_GainsCatchEnergyMinusItsOwnCost` | Temporary copy |
| FI-09 | `src/BoidsLife.Core/Model/SteeringBehaviors.cs:48` | Sign of the alignment result reversed | 2 failures: `Alignment_ReturnsMeanNeighborVelocityMinusOwnVelocity`, `Preset02_Seed42_MatchesGoldenSnapshots` | Temporary copy |
| FI-10 | `src/BoidsLife.Core/Model/SteeringBehaviors.cs:69` | Sign of the cohesion result reversed | 2 failures: `Cohesion_PointsToMeanNeighborPositionAcrossTheBoundary`, `Preset02_Seed42_MatchesGoldenSnapshots` | Temporary copy |

FI-04 is covered by `Polarization_IgnoresDeadMovingPrey`, which uses one moving prey and one dead moving prey and asserts that polarization ignores the dead agent. The existing metric tests also cover parallel, opposite, rotation and zero-moving cases.

The earlier 80-test suite did not detect FI-05 to FI-08, and detected FI-09 and FI-10 only through the golden regression test. `CoreRuleTests` was added on 24/12/2026 to close these gaps; the product code did not change.

No injected fault was committed. The clean implementation was rebuilt and the complete suite passed after the injection session.
