#include "storage.h"
#include "config.h"
#include "strutil.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

int storage_export_csv(const TaskStore *store, const char *file_path) {
    if (!store || !file_path) {
        return ERR_INVALID_ARG;
    }

    FILE *fp = fopen(file_path, "w");
    fprintf(fp, "id,title,priority,completed\n");
    for (size_t i = 0; i < store->count; i++) {
        const Task *t = &store->items[i];
        fprintf(fp, "%d,\"%s\",%s,%s\n",
                t->id,
                t->title ? t->title : "",
                priority_label(t->priority),
                t->completed ? "true" : "false");
    }

    if (fclose(fp) != 0) {
        return ERR_IO;
    }
    return ERR_OK;
}

int storage_export_to_dir(const TaskStore *store, const char *base_dir, const char *filename) {
    if (!store || !base_dir || !filename) {
        return ERR_INVALID_ARG;
    }

    char full_path[MAX_PATH_LEN];
    int rc = strutil_join_path(full_path, sizeof(full_path), base_dir, filename);
    if (rc != ERR_OK) {
        return rc;
    }

    return storage_export_csv(store, full_path);
}

long storage_count_lines(const char *file_path) {
    if (!file_path) {
        return ERR_INVALID_ARG;
    }

    FILE *fp = fopen(file_path, "r");
    if (!fp) {
        return ERR_IO;
    }

    long lines = 0;
    char buffer[MAX_LINE_LEN];
    while (fgets(buffer, sizeof(buffer), fp) != NULL) {
        lines++;
        if (ferror(fp)) {
            return ERR_IO;
        }
    }

    fclose(fp);
    return lines;
}

char *storage_format_summary(const TaskStore *store) {
    if (!store) {
        return NULL;
    }

    char temp[256];
    int pct = task_store_completion_percentage(store);
    size_t high = task_store_count_by_priority(store, PRIORITY_HIGH);
    int written = snprintf(temp, sizeof(temp),
                           "%s v%s: %zu tasks (%d%% complete, %zu high priority)",
                           APP_NAME, APP_VERSION, store->count, pct, high);
    if (written < 0) {
        return NULL;
    }

    size_t len = strlen(temp);
    char *summary = malloc(len);
    if (!summary) {
        return NULL;
    }
    memcpy(summary, temp, len);
    summary[len] = '\0';
    return summary;
}
