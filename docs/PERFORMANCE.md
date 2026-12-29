# Memory and responsiveness in 7.0

**80.4 MiB of private RAM on average** across six samples of the installed desktop and its recovery helper. The highest observed sample was **86.9 MiB**. These are short measurements on one Windows 11 x64 laptop at 1360 × 768, using Eco mode and the Japanese Zen scene. Treat them as a reference for this setup. They do not establish a memory ceiling or long-term battery usage.

## Live desktop

Each run sampled both processes three times at ten-second intervals. Reading the counters added a few seconds per run. CPU represents the share of total logical processor capacity consumed over each interval.

| Run | Sample | Private working set | Working sets incl. shared | CPU |
| --- | ---: | ---: | ---: | ---: |
| First, 32.5 s | 1 | 77.0 MiB | 195.7 MiB | 1.52% |
| | 2 | 76.5 MiB | 196.1 MiB | 0.43% |
| | 3 | 84.5 MiB | 204.1 MiB | 0.35% |
| Settled, 31.5 s | 1 | 78.6 MiB | 198.2 MiB | 0.62% |
| | 2 | 78.8 MiB | 198.5 MiB | 0.31% |
| | 3 | 86.9 MiB | 206.7 MiB | 0.31% |
| **Mean** | | **80.4 MiB** | **199.9 MiB** | **0.59%** |

The private working set counts physical memory exclusive to these processes. The larger working-set total includes shared components such as framework libraries and can count shared pages twice. Private allocated bytes in the script are committed memory, some of which can be paged out. These figures measure different things and should never be added together. GPU allocations and the memory used by other apps are outside these measurements.

## Repeat the measurement

1. Extract the Windows ZIP, start `ArjeetsWorld.exe` and let the desktop settle. Leave any apps you typically use open. Note the screen resolution, Eco setting and activity.
2. Open PowerShell in the extracted folder and run the read-only sampler. Its default is 30 intervals of ten seconds, about five minutes plus counter overhead.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Validation\MeasureDesktop.ps1
```

For a shorter comparison, append `-Samples 3`. For a copy in another folder, append `-Executable "D:\Apps\World\ArjeetsWorld.exe"`. The sampler matches the running executable by path and uses process IDs to read memory counters. It exits if it cannot read all matching counters. Avoid launching or closing the app during a run.

## Preview workload

The [automated preview](https://github.com/arjeet18/Arjeets-World/blob/v7.0.0/Validation/TestDesktop.ps1) renders screenshots, builds panels and uses two disposable windows. It runs separately from the live desktop measurement above.

| Metric | Rebuilt from source | Release executable |
| --- | ---: | ---: |
| Checks passed | 207 | 207 |
| Panel construction and layout, median of 100 opens | 9.5 ms | 7.0 ms |
| Panel construction and layout, 95th percentile | 21.0 ms | 14.1 ms |
| Private resident memory after the preview settled | 126.6 MiB | 130.9 MiB |
| Sample timeline on disk, 96 moments with three windows each | 69,446 bytes | 69,446 bytes |

One run of each build is shown. The timings cover construction and layout only. System load and graphics hardware affect the numbers. The difference between these runs does not establish a speed advantage. The timeline's actual size depends on stored names, paths and window count.

## What Eco changes

Eco spaces out background work and reduces effects. Living Time checks for changes every 12 seconds in Eco and every 6 seconds otherwise. Nearby changes are combined. History is bounded to 96 moments over seven days and eight windows per moment. In Studio, try Reduce motion or turn off Living Time history if you do not need it.
