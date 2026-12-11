#include "storage.h"
#include "config.h"
#include "strutil.h"

#include <stdbool.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static void write_csv_escaped(FILE *fp, const char *text) {
    fputc('"', fp);
    if (text) {
        for (const char *p = text; *p != '\0'; p++) {
            if (*p == '"') {
                fputc('"', fp);
            }
            fputc(*p, fp);
        }
    }
    fputc('"', fp);
}

static bool is_safe_relative_filename(const char *filename) {
    if (!filename || filename[0] == '\0') {
        return false;
    }
    if (filename[0] == '/' || filename[0] == '\\') {
        return false;
    }
    if (strchr(filename, ':') != NULL) {
        return false;
    }
    const char *p = filename;
    while (*p != '\0') {
        while (*p == '/' || *p == '\\') {
            p++;
        }
        if (*p == '\0') {
            break;
        }
        const char *seg_start = p;
        while (*p != '\0' && *p != '/' && *p != '\\') {
            p++;
        }
        size_t seg_len = (size_t)(p - seg_start);
        if (seg_len == 2 && seg_start[0] == '.' && seg_start[1] == '.') {
            return false;
        }
    }
    return true;
}

int storage_export_csv(const TaskStore *store, const char *file_path) {
    if (!store || !file_path) {
        return ERR_INVALID_ARG;
    }

    FILE *fp = fopen(file_path, "w");
    if (!fp) {
        return ERR_IO;
    }

    if (fprintf(fp, "id,title,priority,completed\n") < 0) {
        fclose(fp);
        return ERR_IO;
    }

    for (size_t i = 0; i < store->count; i++) {
        const Task *t = &store->items[i];
        fprintf(fp, "%d,", t->id);
        write_csv_escaped(fp, t->title);
        fprintf(fp, ",%s,%s\n",
                priority_label(t->priority),
                t->completed ? "true" : "false");
        if (ferror(fp)) {
            fclose(fp);
            return ERR_IO;
        }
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
    if (!is_safe_relative_filename(filename)) {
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
    int ch;
    int last_ch = '\n';
    while ((ch = fgetc(fp)) != EOF) {
        if (ch == '\n') {
            lines++;
        }
        last_ch = ch;
    }
    if (last_ch != '\n') {
        lines++;
    }

    int had_error = ferror(fp);
    fclose(fp);
    return had_error ? ERR_IO : lines;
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
    char *summary = malloc(len + 1);
    if (!summary) {
        return NULL;
    }
    memcpy(summary, temp, len + 1);
    return summary;
}

int storage_backup_file(const char *file_path, const char *backup_name) {
    if (!file_path || !backup_name) {
        return ERR_INVALID_ARG;
    }

    FILE *src = fopen(file_path, "rb");
    if (!src) {
        return ERR_IO;
    }

    FILE *dst = fopen(backup_name, "wb");
    if (!dst) {
        fclose(src);
        return ERR_IO;
    }

    char buf[4096];
    size_t n;
    int err = 0;

    while ((n = fread(buf, 1, sizeof(buf), src)) > 0) {
        if (fwrite(buf, 1, n, dst) != n) {
            err = 1;
            break;
        }
    }

    if (ferror(src)) {
        err = 1;
    }

    fclose(src);
    if (fclose(dst) != 0) {
        err = 1;
    }

    return err ? ERR_IO : ERR_OK;
}
