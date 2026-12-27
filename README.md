# VR Framework for Amblyopia-Oriented Visual Training

A Unity VR application that combines visual training under controlled eye conditions with performance logging and a web dashboard.

> **Research prototype.** It is not a medical device. It has not been clinically validated and is not for diagnosis or treatment.

## Features

- Three viewing conditions: both eyes, right eye only and left eye only
- Baseline assessment under each condition
- 3D rod-catching task with targets released one at a time
- Event-level logging to JSON records
- Web dashboard with baseline results, session history and progress charts

## How it works

1. Start a participant session.
2. Complete the baseline under all three viewing conditions.
3. Catch the falling rods in the training task.
4. Review the results in the dashboard.

## Metrics

| Metric | Meaning |
|---|---|
| Catch accuracy | Targets caught ÷ targets presented × 100 |
| Reaction time | Mean time from release to successful catch |
| Depth-alignment error | Mean target-to-hand distance along the depth axis, for successful catches |

## Prototype results

The data archive holds 9 baseline records and 16 session records (801 target events in the sessions).

| Metric | Mean ± SD across sessions |
|---|---|
| Catch accuracy | 38.89 ± 13.22% |
| Reaction time | 0.479 ± 0.144 s |
| Depth-alignment error | 0.077 ± 0.034 m |

These figures show that the data pipeline works. They are not evidence of visual improvement.

## Tech stack

Unity, C#, JSON storage and a web dashboard.

## Setup

1. Clone the repository.
2. Open the project in Unity **[add version]**.
3. Connect your VR headset **[add model]**.
4. Open the scene **[add scene name]**, then build and run.
5. Start the dashboard: **[add steps]**.

## Limitations

- The baseline is not validated against standard eye examinations.
- The dataset is small and there has been no controlled clinical study.
- Results depend on the task setup and headset tracking.

## Team

Diddi Hemanth, Bandaru Ajay, Rajulapati Ramsai, Meravala Vignesh, Mummina Poornendra Kumar, Raheem Qudus and Ashok Kumar Pradhan, SRM University AP.
