package com.example.javademo.service;

import com.example.javademo.model.Priority;
import com.example.javademo.model.Task;

import java.io.BufferedWriter;
import java.io.FileWriter;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.NoSuchElementException;
import java.util.Objects;
import java.util.Optional;
import java.util.stream.Collectors;

/**
 * Manages tasks using Java collections, Optional, and the Streams API.
 */
public class TaskManager {
    private final Map<Integer, Task> tasks = new LinkedHashMap<>();
    private int nextId = 1;

    public Task addTask(String title, Priority priority) {
        var task = new Task(nextId++, title, priority, false);
        tasks.put(task.id(), task);
        return task;
    }

    public Optional<Task> findById(int id) {
        return Optional.ofNullable(tasks.get(id));
    }

    public Optional<Task> findByTitle(String title) {
        return tasks.values().stream()
                .filter(task -> Objects.equals(task.title(), title))
                .findFirst();
    }

    public Task completeTask(int id) {
        var existing = findById(id)
                .orElseThrow(() -> new NoSuchElementException("Task not found: " + id));
        var updated = existing.withCompleted(true);
        tasks.put(id, updated);
        return updated;
    }

    public int completionPercentage() {
        if (tasks.isEmpty()) {
            return 0;
        }
        long completed = tasks.values().stream()
                .filter(Task::completed)
                .count();
        return (int) ((completed * 100L) / tasks.size());
    }

    public void saveReport(String filePath) {
        try (var writer = new BufferedWriter(new FileWriter(filePath))) {
            for (Task task : tasks.values()) {
                writer.write(task.id() + ": " + task.title());
                writer.newLine();
            }
        } catch (IOException ex) {
            throw new UncheckedIOException("Failed to save task report to " + filePath, ex);
        }
    }

    public List<Task> listAll() {
        return List.copyOf(tasks.values());
    }

    public List<Task> filterByPriority(Priority priority) {
        return tasks.values().stream()
                .filter(task -> task.priority() == priority)
                .toList();
    }

    public Map<Priority, List<Task>> groupByPriority() {
        return tasks.values().stream()
                .collect(Collectors.groupingBy(Task::priority));
    }

    public List<Task> searchByKeyword(String keyword) {
        String normalized = keyword.toLowerCase(Locale.ROOT);
        return tasks.values().stream()
                .filter(task -> task.title().toLowerCase(Locale.ROOT).contains(normalized))
                .toList();
    }

    public int removeCompletedTasks() {
        int removed = 0;
        for (Task task : tasks.values()) {
            if (task.completed()) {
                tasks.remove(task.id());
                removed++;
            }
        }
        return removed;
    }

    public Path exportReportToDir(String baseDir, String fileName) {
        Path target = Path.of(baseDir).resolve(fileName);
        saveReport(target.toString());
        return target;
    }

    public long countReportLines(String filePath) {
        try {
            return Files.lines(Path.of(filePath)).count();
        } catch (IOException ex) {
            throw new UncheckedIOException("Failed to count lines in " + filePath, ex);
        }
    }
}
