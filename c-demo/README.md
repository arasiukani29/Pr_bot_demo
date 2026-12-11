# C Task Tracker Demo

A self-contained C11 demo project under `c-demo/` organized into headers (`include/`) and modular source files (`src/`) covering dynamic memory management, string utilities, logging, and file storage.

## Build and Run

From `c-demo/`:

```bash
make
./task_tracker
```

Or compile directly with `gcc` / `clang`:

```bash
gcc -Wall -Wextra -std=c11 -Iinclude src/*.c -o task_tracker
./task_tracker
```
