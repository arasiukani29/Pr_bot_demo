package com.example.javademo.service;

import com.example.javademo.model.Priority;
import com.example.javademo.model.Task;

import java.util.List;
import java.util.Objects;

/**
 * Standalone unit tests for TaskManager.searchByKeyword().
 */
public class TaskManagerTest {
    public static void main(String[] args) {
        testSearchByKeywordReturnsEmptyListWhenNull();
        testSearchByKeywordReturnsEmptyListWhenEmptyAndNull();
        testSearchByKeywordMatchesCaseInsensitively();
        testSearchByKeywordReturnsEmptyListWhenNoMatch();
        testSearchByKeywordReturnsMultipleMatchesInOrder();
        System.out.println("All TaskManagerTest checks passed.");
    }

    private static void testSearchByKeywordReturnsEmptyListWhenNull() {
        var manager = new TaskManager();
        manager.addTask("Set up CI pipeline", Priority.HIGH);
        manager.addTask("Write unit tests", Priority.MEDIUM);

        List<Task> result = manager.searchByKeyword(null);
        assertEquals(List.of(), result, "Expected empty list when keyword is null");
    }

    private static void testSearchByKeywordReturnsEmptyListWhenEmptyAndNull() {
        var manager = new TaskManager();

        List<Task> result = manager.searchByKeyword(null);
        assertEquals(List.of(), result, "Expected empty list for empty manager with null keyword");
    }

    private static void testSearchByKeywordMatchesCaseInsensitively() {
        var manager = new TaskManager();
        var expected = manager.addTask("Write unit tests", Priority.MEDIUM);
        manager.addTask("Update README", Priority.LOW);

        assertEquals(List.of(expected), manager.searchByKeyword("unit"), "Lowercase match failed");
        assertEquals(List.of(expected), manager.searchByKeyword("UNIT"), "Uppercase match failed");
        assertEquals(List.of(expected), manager.searchByKeyword("UnIt"), "Mixed-case match failed");
    }

    private static void testSearchByKeywordReturnsEmptyListWhenNoMatch() {
        var manager = new TaskManager();
        manager.addTask("Set up CI pipeline", Priority.HIGH);

        List<Task> result = manager.searchByKeyword("database");
        assertEquals(List.of(), result, "Expected empty list when no task matches keyword");
    }

    private static void testSearchByKeywordReturnsMultipleMatchesInOrder() {
        var manager = new TaskManager();
        var first = manager.addTask("Review PR #1", Priority.HIGH);
        manager.addTask("Update README", Priority.LOW);
        var second = manager.addTask("Review PR #2", Priority.MEDIUM);

        List<Task> result = manager.searchByKeyword("review");
        assertEquals(List.of(first, second), result, "Expected matching tasks in insertion order");
    }

    private static void assertEquals(Object expected, Object actual, String message) {
        if (!Objects.equals(expected, actual)) {
            throw new AssertionError(message + " (expected: " + expected + ", actual: " + actual + ")");
        }
    }
}
