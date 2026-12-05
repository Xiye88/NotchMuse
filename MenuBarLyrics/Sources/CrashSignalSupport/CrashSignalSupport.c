#include "CrashSignalSupport.h"

#include <errno.h>
#include <fcntl.h>
#include <mach-o/dyld.h>
#include <mach-o/getsect.h>
#include <mach/machine/thread_status.h>
#include <signal.h>
#include <stdatomic.h>
#include <stdint.h>
#include <string.h>
#include <sys/stat.h>
#include <sys/ucontext.h>
#include <unistd.h>

#define CRASH_SIGNAL(name) { name, "SIGNAL " #name "\n", sizeof("SIGNAL " #name "\n") - 1 }
static const struct {
    int number;
    const char *header;
    size_t length;
} crash_signals[] = {
    CRASH_SIGNAL(SIGABRT), CRASH_SIGNAL(SIGSEGV), CRASH_SIGNAL(SIGBUS),
    CRASH_SIGNAL(SIGILL), CRASH_SIGNAL(SIGTRAP),
};
#define SIGNAL_COUNT (sizeof(crash_signals) / sizeof(crash_signals[0]))

// Initialized before registering any handlers and kept for the lifetime of the process.
static const char *pending_path;
static uintptr_t text_start;
static unsigned long text_size;
static struct sigaction previous[SIGNAL_COUNT];
static bool installed[SIGNAL_COUNT];
static atomic_bool capture_enabled;
static atomic_flag report_claimed = ATOMIC_FLAG_INIT;
_Static_assert(ATOMIC_BOOL_LOCK_FREE == 2, "Crash capture requires lock-free atomics");

static int open_report(void) {
    // Keep the first record if an Objective-C exception is followed by SIGABRT.
    if (!atomic_load_explicit(&capture_enabled, memory_order_acquire) ||
        atomic_flag_test_and_set_explicit(&report_claimed, memory_order_relaxed)) {
        return -1;
    }
    int fd = open(pending_path, O_WRONLY | O_CREAT | O_TRUNC | O_NOFOLLOW | O_NONBLOCK, 0600);
    if (fd >= 0 && fchmod(fd, 0600) != 0) {
        close(fd);
        return -1;
    }
    return fd;
}

static void write_bytes(int fd, const char *bytes, size_t length) {
    while (length > 0) {
        ssize_t written = write(fd, bytes, length);
        if (written < 0 && errno == EINTR) continue;
        if (written <= 0) return;
        bytes += written;
        length -= (size_t)written;
    }
}

void nm_write_crash_log(const void *bytes, size_t length) {
    int fd = open_report();
    if (fd >= 0) {
        write_bytes(fd, bytes, length);
        close(fd);
    }
}

static void write_app_frame(int fd, uintptr_t address) {
    if (address < text_start || address - text_start >= text_size) return;
    uintptr_t offset = address - text_start;
    static const char hex[] = "0123456789abcdef";
    char digits[2 * sizeof(offset) + 1];
    size_t begin = sizeof(digits) - 1;
    digits[begin] = '\n';
    do {
        digits[--begin] = hex[offset & 0xf];
        offset >>= 4;
    } while (offset != 0);
    write_bytes(fd, "NotchMuse + 0x", sizeof("NotchMuse + 0x") - 1);
    write_bytes(fd, digits + begin, sizeof(digits) - begin);
}

static void handle_crash(int number, siginfo_t *info, void *raw_context) {
    (void)info;
    int fd = open_report();
    if (fd >= 0) {
        for (size_t i = 0; i < SIGNAL_COUNT; i++) {
            if (crash_signals[i].number == number) {
                write_bytes(fd, crash_signals[i].header, crash_signals[i].length);
                break;
            }
        }
        // Darwin backtrace can allocate. Read registers from the signal context
        // and store only executable-relative offsets, without walking memory.
        const ucontext_t *context = raw_context;
        if (context != NULL && context->uc_mcontext != NULL) {
#if defined(__arm64__)
            write_app_frame(fd, arm_thread_state64_get_pc(context->uc_mcontext->__ss));
            write_app_frame(fd, arm_thread_state64_get_lr(context->uc_mcontext->__ss));
#elif defined(__x86_64__)
            write_app_frame(fd, context->uc_mcontext->__ss.__rip);
#endif
        }
        close(fd);
    }
    signal(number, SIG_DFL);
    raise(number);
}

bool nm_start_crash_capture(const char *path) {
    if (pending_path == NULL) {
        pending_path = strdup(path);
        if (pending_path == NULL) return false;
        const struct mach_header_64 *header = (const struct mach_header_64 *)_dyld_get_image_header(0);
        text_start = (uintptr_t)getsegmentdata(header, "__TEXT", &text_size);
    }
    atomic_store_explicit(&capture_enabled, true, memory_order_release);
    struct sigaction action = {0};
    sigfillset(&action.sa_mask);
    action.sa_sigaction = handle_crash;
    action.sa_flags = SA_SIGINFO;
    for (size_t i = 0; i < SIGNAL_COUNT; i++) {
        installed[i] = sigaction(crash_signals[i].number, &action, &previous[i]) == 0;
    }
    return true;
}

void nm_stop_crash_capture(void) {
    atomic_store_explicit(&capture_enabled, false, memory_order_release);
    for (size_t i = 0; i < SIGNAL_COUNT; i++) {
        if (installed[i]) sigaction(crash_signals[i].number, &previous[i], NULL);
        installed[i] = false;
    }
}
