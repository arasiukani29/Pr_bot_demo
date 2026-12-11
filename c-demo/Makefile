CC = gcc
CFLAGS = -Wall -Wextra -std=c11 -Iinclude -MMD -MP -g
SRCS = src/main.c src/task_store.c src/storage.c src/strutil.c src/logger.c
OBJS = $(SRCS:.c=.o)
DEPS = $(OBJS:.o=.d)
TARGET = task_tracker

.PHONY: all clean

all: $(TARGET)

$(TARGET): $(OBJS)
	$(CC) $(CFLAGS) -o $@ $^

%.o: %.c
	$(CC) $(CFLAGS) -c -o $@ $<

-include $(DEPS)

clean:
	rm -f $(OBJS) $(DEPS) $(TARGET)
