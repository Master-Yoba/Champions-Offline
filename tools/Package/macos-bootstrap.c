// Built for both architectures and installed as ChampionsOffline and app/Host.
// macOS selects the slice. Replace this process with the corresponding .NET
// executable so arguments, exit status, signals and the working directory survive.
#include <mach-o/dyld.h>
#include <limits.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>

#if defined(__arm64__)
#define ARCH "arm64"
#elif defined(__x86_64__)
#define ARCH "x86_64"
#else
#error Unsupported macOS architecture
#endif

int main(int argc, char **argv) {
    (void)argc;
    char path[PATH_MAX], resolved[PATH_MAX], target[PATH_MAX];
    uint32_t size = sizeof(path);
    if (_NSGetExecutablePath(path, &size) != 0 || !realpath(path, resolved)) {
        fputs("Cannot locate the packaged executable.\n", stderr);
        return 1;
    }
    char *name = strrchr(resolved, '/');
    if (!name) return 1;
    *name++ = '\0';
    int length = snprintf(target, sizeof(target), "%s/%s/%s", resolved, ARCH, name);
    if (length < 0 || (size_t)length >= sizeof(target)) {
        fputs("Packaged executable path is too long.\n", stderr);
        return 1;
    }
    argv[0] = target;
    execv(target, argv);
    perror(target);
    return 1;
}
