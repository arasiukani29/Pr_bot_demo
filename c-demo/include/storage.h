#ifndef STORAGE_H
#define STORAGE_H

#include "task.h"

int storage_export_csv(const TaskStore *store, const char *file_path);
int storage_export_to_dir(const TaskStore *store, const char *base_dir, const char *filename);
long storage_count_lines(const char *file_path);
char *storage_format_summary(const TaskStore *store);
int storage_backup_file(const char *file_path, const char *backup_name);

#endif /* STORAGE_H */
