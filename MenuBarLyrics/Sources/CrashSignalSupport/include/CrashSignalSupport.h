#ifndef NOTCHMUSE_CRASH_SIGNAL_SUPPORT_H
#define NOTCHMUSE_CRASH_SIGNAL_SUPPORT_H

#include <stdbool.h>
#include <stddef.h>

bool nm_start_crash_capture(const char *path);
void nm_stop_crash_capture(void);
void nm_write_crash_log(const void *bytes, size_t length);

#endif
