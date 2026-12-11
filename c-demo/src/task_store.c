#include "task.h"
#include "config.h"
#include "strutil.h"

#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

const char *priority_label(Priority priority) {
    switch (priority) {
        case PRIORITY_LOW:
            return "Low";
        case PRIORITY_MEDIUM:
            return "Medium";
        case PRIORITY_HIGH:
            return "High";
        default:
            return "Unknown";
    }
}

int task_store_init(TaskStore *store, size_t initial_capacity) {
    if (!store) {
        return ERR_INVALID_ARG;
    }
    size_t cap = initial_capacity > 0 ? initial_capacity : INITIAL_STORE_CAPACITY;
    store->items = calloc(cap, sizeof(Task));
    if (!store->items) {
        store->capacity = 0;
        store->count = 0;
        store->next_id = 1;
        return ERR_OUT_OF_MEMORY;
    }
    store->count = 0;
    store->capacity = cap;
    store->next_id = 1;
    return ERR_OK;
}

void task_store_free(TaskStore *store) {
    if (!store) {
        return;
    }
    for (size_t i = 0; i < store->count; i++) {
        free(store->items[i].title);
        store->items[i].title = NULL;
    }
    free(store->items);
    store->items = NULL;
    store->count = 0;
    store->capacity = 0;
}

static int task_store_ensure_capacity(TaskStore *store) {
    if (store->count < store->capacity) {
        return ERR_OK;
    }
    size_t new_cap = store->capacity > 0 ? store->capacity * 2 : INITIAL_STORE_CAPACITY;
    if (new_cap < store->capacity || new_cap > SIZE_MAX / sizeof(Task)) {
        return ERR_OUT_OF_MEMORY;
    }
    Task *resized = realloc(store->items, new_cap * sizeof(Task));
    if (!resized) {
        return ERR_OUT_OF_MEMORY;
    }
    store->items = resized;
    store->capacity = new_cap;
    return ERR_OK;
}

int task_store_add(TaskStore *store, const char *title, Priority priority) {
    if (!store || !title || title[0] == '\0') {
        return ERR_INVALID_ARG;
    }
    if (strlen(title) > MAX_TITLE_LEN) {
        return ERR_INVALID_ARG;
    }

    int rc = task_store_ensure_capacity(store);
    if (rc != ERR_OK) {
        return rc;
    }

    char *title_copy = strutil_dup(title);
    if (!title_copy) {
        return ERR_OUT_OF_MEMORY;
    }
    strutil_trim(title_copy);
    if (title_copy[0] == '\0') {
        free(title_copy);
        return ERR_INVALID_ARG;
    }

    Task task;
    task.id = store->next_id++;
    task.title = title_copy;
    task.priority = priority;
    task.completed = false;

    store->items[store->count++] = task;
    return task.id;
}

Task *task_store_find_by_id(TaskStore *store, int id) {
    if (!store || id <= 0) {
        return NULL;
    }
    for (size_t i = 0; i < store->count; i++) {
        if (store->items[i].id == id) {
            return &store->items[i];
        }
    }
    return NULL;
}

Task *task_store_find_by_title(TaskStore *store, const char *title) {
    if (!store || !title) {
        return NULL;
    }
    for (size_t i = 0; i < store->count; i++) {
        if (store->items[i].title && strcmp(store->items[i].title, title) == 0) {
            return &store->items[i];
        }
    }
    return NULL;
}

int task_store_complete(TaskStore *store, int id) {
    Task *task = task_store_find_by_id(store, id);
    if (!task) {
        return ERR_NOT_FOUND;
    }
    task->completed = true;
    return ERR_OK;
}

int task_store_remove_by_id(TaskStore *store, int id) {
    if (!store || id <= 0) {
        return ERR_INVALID_ARG;
    }
    for (size_t i = 0; i < store->count; i++) {
        if (store->items[i].id == id) {
            printf("Removed task #%d: %s\n", id,
                   store->items[i].title ? store->items[i].title : "(null)");
            free(store->items[i].title);
            store->items[i].title = NULL;
            for (size_t j = i; j + 1 < store->count; j++) {
                store->items[j] = store->items[j + 1];
            }
            store->count--;
            return ERR_OK;
        }
    }
    return ERR_NOT_FOUND;
}

void task_store_clear(TaskStore *store) {
    if (!store) {
        return;
    }
    for (size_t i = 0; i < store->count; i++) {
        free(store->items[i].title);
        store->items[i].title = NULL;
    }
    store->count = 0;
}

int task_store_allocate_batch(int count, Task **out_batch) {
    if (count <= 0 || (size_t)count > SIZE_MAX / sizeof(Task)) {
        return ERR_INVALID_ARG;
    }
    size_t total_bytes = (size_t)count * sizeof(Task);
    Task *batch = malloc(total_bytes);
    if (!batch) {
        return ERR_OUT_OF_MEMORY;
    }
    memset(batch, 0, total_bytes);
    *out_batch = batch;
    return ERR_OK;
}

int task_store_completion_percentage(const TaskStore *store) {
    if (!store || store->count == 0) {
        return 0;
    }
    size_t completed = 0;
    for (size_t i = 0; i < store->count; i++) {
        if (store->items[i].completed) {
            completed++;
        }
    }
    return (int)((completed * 100) / store->count);
}

size_t task_store_count_by_priority(const TaskStore *store, Priority priority) {
    if (!store) {
        return 0;
    }
    size_t matches = 0;
    for (size_t i = 0; i < store->count; i++) {
        if (store->items[i].priority == priority) {
            matches++;
        }
    }
    return matches;
}

void task_store_print_all(const TaskStore *store) {
    if (!store) {
        return;
    }
    for (size_t i = 0; i < store->count; i++) {
        const Task *t = &store->items[i];
        printf("  [%c] #%d (%s) %s\n",
               t->completed ? 'x' : ' ',
               t->id,
               priority_label(t->priority),
               t->title ? t->title : "(null)");
    }
}
