#ifndef TASK_H
#define TASK_H

#include <stdbool.h>
#include <stddef.h>

typedef enum {
    PRIORITY_LOW = 0,
    PRIORITY_MEDIUM = 1,
    PRIORITY_HIGH = 2
} Priority;

typedef struct {
    int id;
    char *title;
    Priority priority;
    bool completed;
} Task;

typedef struct {
    Task *items;
    size_t count;
    size_t capacity;
    int next_id;
} TaskStore;

const char *priority_label(Priority priority);
int task_store_init(TaskStore *store, size_t initial_capacity);
void task_store_free(TaskStore *store);
int task_store_add(TaskStore *store, const char *title, Priority priority);
Task *task_store_find_by_id(TaskStore *store, int id);
Task *task_store_find_by_title(TaskStore *store, const char *title);
int task_store_complete(TaskStore *store, int id);
int task_store_remove_by_id(TaskStore *store, int id);
void task_store_clear(TaskStore *store);
int task_store_allocate_batch(int count, Task **out_batch);
int task_store_completion_percentage(const TaskStore *store);
size_t task_store_count_by_priority(const TaskStore *store, Priority priority);
void task_store_print_all(const TaskStore *store);

#endif /* TASK_H */
