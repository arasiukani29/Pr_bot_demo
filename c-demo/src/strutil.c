#include "strutil.h"
#include "config.h"

#include <ctype.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

char *strutil_dup(const char *src) {
    if (!src) {
        return NULL;
    }
    size_t len = strlen(src);
    char *copy = malloc(len + 1);
    if (!copy) {
        return NULL;
    }
    memcpy(copy, src, len + 1);
    return copy;
}

void strutil_trim(char *str) {
    if (!str || *str == '\0') {
        return;
    }
    size_t len = strlen(str);
    size_t start = 0;
    while (start < len && isspace((unsigned char)str[start])) {
        start++;
    }

    size_t end = len;
    while (end > start && isspace((unsigned char)str[end - 1])) {
        end--;
    }

    size_t new_len = end - start;
    if (start > 0 && new_len > 0) {
        memmove(str, str + start, new_len);
    }
    str[new_len] = '\0';
}

bool strutil_contains_ci(const char *haystack, const char *needle) {
    if (!haystack || !needle) {
        return false;
    }
    if (*needle == '\0') {
        return true;
    }

    size_t needle_len = strlen(needle);
    size_t hay_len = strlen(haystack);
    if (needle_len > hay_len) {
        return false;
    }

    for (size_t i = 0; i <= hay_len - needle_len; i++) {
        size_t j = 0;
        while (j < needle_len &&
               tolower((unsigned char)haystack[i + j]) == tolower((unsigned char)needle[j])) {
            j++;
        }
        if (j == needle_len) {
            return true;
        }
    }
    return false;
}

int strutil_join_path(char *out, size_t out_size, const char *dir, const char *filename) {
    if (!out || !dir || !filename || out_size == 0) {
        return ERR_INVALID_ARG;
    }
    int written = snprintf(out, out_size, "%s/%s", dir, filename);
    if (written < 0 || (size_t)written >= out_size) {
        return ERR_INVALID_ARG;
    }
    return ERR_OK;
}

void strutil_format_tag(const char *tag, char *out) {
    if (!tag || !out) return;
    int written = snprintf(out, 64, "[%s]", tag);
    if (written < 0 || written >= 64) {
        out[0] = '\0';
    }
}
