package com.example.javademo.model;

/**
 * Represents task priority levels and demonstrates Java enums with switch expressions.
 */
public enum Priority {
    LOW,
    MEDIUM,
    HIGH;

    public String label() {
        return switch (this) {
            case LOW -> "Low";
            case MEDIUM -> "Medium";
            case HIGH -> "High";
        };
    }
}
