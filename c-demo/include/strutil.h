#ifndef STRUTIL_H
#define STRUTIL_H

#include <stdbool.h>
#include <stddef.h>

char *strutil_dup(const char *src);
void strutil_trim(char *str);
bool strutil_contains_ci(const char *haystack, const char *needle);
int strutil_join_path(char *out, size_t out_size, const char *dir, const char *filename);
void strutil_format_tag(const char *tag, char *out);

#endif /* STRUTIL_H */
