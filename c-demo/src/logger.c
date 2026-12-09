#include "logger.h"
#include "config.h"

#include <stdio.h>
#include <time.h>

static FILE *log_fp = NULL;

static const char *level_name(LogLevel level) {
    switch (level) {
        case LOG_INFO:
            return "INFO";
        case LOG_WARN:
            return "WARN";
        case LOG_ERROR:
            return "ERROR";
        default:
            return "UNKNOWN";
    }
}

int logger_init(const char *file_path) {
    if (!file_path) {
        return ERR_INVALID_ARG;
    }
    log_fp = fopen(file_path, "a");
    return log_fp ? ERR_OK : ERR_IO;
}

void logger_close(void) {
    if (log_fp) {
        fclose(log_fp);
        log_fp = NULL;
    }
}

void logger_log(LogLevel level, const char *message) {
    if (!message) {
        return;
    }
    FILE *target = log_fp ? log_fp : stderr;
    time_t now = time(NULL);
    fprintf(target, "[%ld] [%s] ", (long)now, level_name(level));
    fprintf(target, message);
    fputc('\n', target);
}
