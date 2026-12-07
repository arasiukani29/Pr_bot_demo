package com.example.javademo.service;

import com.example.javademo.model.Priority;
import com.example.javademo.model.Task;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.NoSuchElementException;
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

    public Task completeTask(int id) {
        var existing = tasks.get(id);
        var updated = existing.withCompleted(true);
        tasks.put(id, updated);
        return updated;
    }

    public void clearCompleted() {
        for (Task task : tasks.values()) {
            if (task.completed()) {
                tasks.remove(task.id());
            }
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
}
