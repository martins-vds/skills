# From raw outcomes to a defensible result

- **Killed:** verify an intended behavior failed, not a port conflict, broken fixture or infrastructure error.
- **Survived:** compare the original and replacement on valid inputs. Find a distinguishing boundary, state transition or error. A possible equivalent needs a reason covering the supported domain; keep it visible unless approved policy says otherwise.
- **No coverage:** check source mapping, selection, activation and whether the behavior was reached. Add an observable case, not a private call assertion.
- **Timeout:** distinguish genuine nontermination from contention or startup overhead. Stryker can count timeouts as detected; report native scoring separately from verified kills. Never shorten a timeout to improve a score.
- **Compile errors, runtime errors, ignored, pending:** separate these counts. They are not demonstrated kills. Resolve failed infrastructure and untested work before claiming completion.

Use an isolated copy for exact probes. Check the reported original substring before replacement; StrykerJS plan events can be zero-based while final JSON locations are one-based. Show the regression fails on the mutant and passes on the original. Rerun the affected module with all mutators. Do not change assertions merely to mirror a constant or unreachable state.

For a fixed policy denominator N, confirmed kills K and remaining eligible P, the best possible kill fraction is (K+P)/N. For a strict percentage target T compare 100*(K+P) > T*N without rounding. If N is zero, report unknown. Do not assume this denominator if exclusions or eligibility are unresolved. Evaluate required files and groups independently. Merge raw counts only across disjoint, complete, comparable batches with unchanged input hashes and test membership. Reduced-discovery diagnostics cannot stand in for full scope.
