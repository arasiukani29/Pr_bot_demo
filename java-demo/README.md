# Java Language Demo

A self-contained Java 17+ demo in `java-demo/` showcasing core and modern Java language features:

- **Records** (`Task.java`): Immutable data carriers with compact constructor validation.
- **Enums & Switch Expressions** (`Priority.java`): Type-safe constants with arrow `switch` expressions.
- **Collections & Generics** (`TaskManager.java`): `Map`, `List.copyOf`, and `Optional`.
- **Streams & Method References** (`TaskManager.java`, `Main.java`): Filtering, grouping (`Collectors.groupingBy`), and `forEach`.
- **Local Variable Type Inference (`var`) & Text Blocks (`"""`)** (`Main.java`).
- **Exception Handling** (`Main.java`, `TaskManager.java`): Throwing and catching `NoSuchElementException`.

## Prerequisites

- JDK 17 or newer (`java` and `javac` on your `PATH`).

## Compile and Run

From the repository root (`d:\Pr_bot_demo`):

```powershell
javac -d out (Get-ChildItem -Recurse -Filter *.java java-demo/src | ForEach-Object FullName)
java -cp out com.example.javademo.Main
```

Or on Linux/macOS:

```bash
javac -d out $(find java-demo/src -name "*.java")
java -cp out com.example.javademo.Main
```
