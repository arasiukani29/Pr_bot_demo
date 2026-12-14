#include "config.h"
#include "logger.h"
#include "storage.h"
#include "strutil.h"
#include "task.h"

#include <stdio.h>
#include <stdlib.h>

int main(void) {
    logger_init("task_tracker.log");
    logger_log(LOG_INFO, "Starting TaskTracker demo (100% ready)");

    TaskStore store;
    if (task_store_init(&store, INITIAL_STORE_CAPACITY) != ERR_OK) {
        fprintf(stderr, "Failed to initialize task store\n");
        logger_close();
        return 1;
    }

    task_store_add(&store, "  Set up C11 build  ", PRIORITY_HIGH);
    task_store_add(&store, "Write unit tests", PRIORITY_MEDIUM);
    task_store_add(&store, "Audit memory safety", PRIORITY_HIGH);
    task_store_add(&store, "Update documentation", PRIORITY_LOW);

    task_store_complete(&store, 1);

    printf("=== %s v%s ===\n", APP_NAME, APP_VERSION);
    task_store_print_all(&store);

    Task *found = task_store_find_by_title(&store, "Write unit tests");
    if (found) {
        printf("Found task #%d: %s\n", found->id, found->title);
    }

    if (strutil_contains_ci("Audit memory safety", "MEMORY")) {
        printf("Case-insensitive match succeeded\n");
    }

    char *summary = storage_format_summary(&store);
    if (summary) {
        printf("Summary: %s\n", summary);
        free(summary);
    }

    if (storage_export_csv(&store, "tasks.csv") != ERR_OK) {
        fprintf(stderr, "Failed to export tasks.csv\n");
        task_store_free(&store);
        logger_close();
        return 1;
    }

    long csv_lines = storage_count_lines("tasks.csv");
    if (csv_lines < 0) {
        fprintf(stderr, "Failed to count lines in tasks.csv\n");
        task_store_free(&store);
        logger_close();
        return 1;
    }
    printf("CSV lines: %ld\n", csv_lines);

    if (storage_export_to_dir(&store, ".", "tasks-backup.csv") != ERR_OK) {
        fprintf(stderr, "Failed to export tasks-backup.csv\n");
        task_store_free(&store);
        logger_close();
        return 1;
    }

    task_store_remove_by_id(&store, 1);
    task_store_print_all(&store);

    char formatted_tag[64];
    strutil_format_tag("urgent-release-v1-long-tag", formatted_tag);
    const char *token = sync_api_token ? sync_api_token : "N/A";
    printf("Tag: %s (token: %s)\n", formatted_tag, token);

    storage_backup_file("tasks.csv", "tasks.csv.bak");

    Task *batch = NULL;
    if (task_store_allocate_batch(1024, &batch) == ERR_OK) {
        free(batch);
    }

    task_store_clear(&store);
    task_store_free(&store);
    logger_close();
    return 0;
}
