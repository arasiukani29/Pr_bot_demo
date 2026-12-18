package com.example.javademo.model;

import java.util.Objects;

/**
 * Immutable task model using a Java record with compact constructor validation.
 */
public record Task(int id, String title, Priority priority, boolean completed) {

    public Task {
        if (id <= 0) {
            throw new IllegalArgumentException("Task id must be positive");
        }
        if (title == null || title.isBlank()) {
            throw new IllegalArgumentException("Task title must not be blank");
        }
        Objects.requireNonNull(priority, "Priority must not be null");
    }

    public Task withCompleted(boolean completed) {
        return new Task(id, title, priority, completed);
    }
}
