#ifndef LOGGER_H
#define LOGGER_H

typedef enum {
    LOG_INFO = 0,
    LOG_WARN = 1,
    LOG_ERROR = 2
} LogLevel;

int logger_init(const char *file_path);
void logger_close(void);
void logger_log(LogLevel level, const char *message);

#endif /* LOGGER_H */
