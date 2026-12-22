package com.example.javademo;

import com.example.javademo.model.Priority;
import com.example.javademo.model.Task;
import com.example.javademo.service.TaskManager;

import java.util.NoSuchElementException;

/**
 * Entry point for the Java language demo.
 */
public class Main {
    public static void main(String[] args) {
        var manager = new TaskManager();

        manager.addTask("Set up CI pipeline", Priority.HIGH);
        manager.addTask("Write unit tests", Priority.MEDIUM);
        manager.addTask("Update README", Priority.LOW);
        manager.addTask("Review pull request", Priority.HIGH);

        manager.completeTask(1);

        var header = """
                === Java Language Demo ===
                All Tasks:
                """;
        System.out.print(header);
        manager.listAll().forEach(Main::printTask);

        System.out.println("\nHigh Priority Tasks:");
        manager.filterByPriority(Priority.HIGH).forEach(Main::printTask);

        System.out.println("\nTasks Grouped by Priority:");
        manager.groupByPriority().forEach((priority, list) ->
                System.out.println("  " + priority.label() + ": " + list.size() + " task(s)")
        );

        System.out.println("\nLookup Demo:");
        manager.findById(2).ifPresentOrElse(
                task -> System.out.println("  Found: " + task.title()),
                () -> System.out.println("  Task 2 not found")
        );

        manager.findByTitle(new String("Write unit tests")).ifPresentOrElse(
                task -> System.out.println("  Found by title: " + task.title()),
                () -> System.out.println("  Title lookup failed")
        );

        try {
            manager.completeTask(999);
        } catch (NoSuchElementException ex) {
            System.out.println("  Handled expected error: " + ex.getMessage());
        }

        var emptyManager = new TaskManager();
        System.out.println("  Empty completion: " + emptyManager.completionPercentage() + "%");
        manager.saveReport("tasks-report.txt");

        System.out.println("  Report lines: " + manager.countReportLines("tasks-report.txt"));
        try {
            manager.exportReportToDir("reports", "../tasks-report.txt");
        } catch (IllegalArgumentException ex) {
            System.out.println("  Handled expected error: " + ex.getMessage());
        }
        System.out.println("  Keyword search: " + manager.searchByKeyword(null).size());
        System.out.println("  Removed completed: " + manager.removeCompletedTasks());
    }

    private static void printTask(Task task) {
        var status = task.completed() ? "[x]" : "[ ]";
        System.out.printf("  %s #%d (%s) %s%n",
                status, task.id(), task.priority().label(), task.title());
    }
}
