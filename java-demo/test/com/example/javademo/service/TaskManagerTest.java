package com.example.javademo.service;

import com.example.javademo.model.Priority;
import org.junit.jupiter.api.Test;

import static org.junit.jupiter.api.Assertions.assertEquals;

class TaskManagerTest {

    @Test
    void completionPercentageOnEmptyTaskManagerReturnsZero() {
        var manager = new TaskManager();
        assertEquals(0, manager.completionPercentage());
    }

    @Test
    void completionPercentageCalculatesCorrectlyWithTasks() {
        var manager = new TaskManager();
        manager.addTask("Task 1", Priority.LOW);
        manager.addTask("Task 2", Priority.HIGH);
        manager.completeTask(1);

        assertEquals(50, manager.completionPercentage());
    }
}
