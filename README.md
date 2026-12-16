# ProgramBreeder

An experimental research prototype for **automatic synthesis of small programs from examples**: given a task as pairs of
inputs and expected outputs (e.g. "is the input a prime number?"), it searches the space of programs in a simple
imperative language for one that computes the expected outputs.

## How it works

- **Programs** are syntax trees of a small imperative language (project `Interpreter`): statements (`FOR`, `FOREACH`,
  `WHILE`, `IF`, `IF-ELSE`, assignment, increment and decrement, operations on lists, writing an output), and numeric and
  Boolean expressions (constants, arithmetic, comparisons, logical operators, reading inputs, variables and list items).
  The interpreter runs a program on given inputs; every loop stops after at most 100 iterations, so any program
  terminates.
- **Tasks** are generators of training samples (`TrainingSample.cs`), for example primality testing, the number of steps
  of the Collatz sequence ("erratic sequence"), the maximum of two numbers, copying the input or always returning one.
  Samples can be generated in a stratified way, so that all expected outputs are represented evenly.
- **Generating programs.** Random programs are created according to a **profile**: the frequencies of node types learned
  from a few example programs, optionally conditioned on the type of the parent node (`NodeTypeRelativizedFrequencyProfile`).
  Constraints on subtrees (`SubtreeConstrain.cs`) rule out meaningless programs.
- **Search.** `RandomMutationSearch` starts from a random program and repeatedly applies random mutations (replacing a
  subtree), keeping the best program; `RandomSearch` and `FullEnumerationSearch` are baselines. Selection operators
  (roulette wheel, tournament) are in `Selectors.cs`.
- **Evaluation** of a program is the share of correctly answered samples, combined with the correlation between the
  values computed inside the program and the expected outputs, which rewards programs that are on the right track even
  before they answer correctly.
- Programs can be drawn as trees (MSAGL).

The notes at the beginning of `ProgramBreeder/Program.cs` list ideas for further work (simplifying programs, search guided
by a heuristic based on an approximation of Kolmogorov complexity, Monte Carlo tree search, and others).

## Projects

| Project | Contents |
|---|---|
| `Interpreter` | the program language (syntax-tree nodes), its interpreter, constraints on subtrees |
| `ProgramBreeder` | tasks, profiles, random program generation, mutation, search algorithms, evaluation, visualization; `Program.cs` contains example programs and the experiments |
| `Utils` | printing and statistics (correlation) |
| `Interpreter/FormulaBreeder` | an unfinished attempt at evolving formulas on data sets (not part of the solution) |

## Building and running

Requires Windows and Visual Studio with .NET Framework 4.7.2 (the visualization uses Windows Forms). The MSAGL libraries
used for drawing the programs are in `Dependencies/MSAGL`.

Open `ProgramBreeder.sln`, build, and run the `ProgramBreeder` project. `Main` in `ProgramBreeder/Program.cs` runs one of
the experiments: `TestSearch` (search for a program for the selected task), `TestProgramGeneration` (random programs
generated from a profile), `TestEvaluationAndMutation` and others.

## Status

An unfinished experiment by Otakar Trunda; the first version is from 2012, the last changes from March 2025.
