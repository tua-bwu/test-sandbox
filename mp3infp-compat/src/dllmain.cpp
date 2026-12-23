#define WIN32_LEAN_AND_MEAN
#include <windows.h>

// Build-system probe only.
// This DLL intentionally exports no mp3infp API and is NOT a replacement plugin.
BOOL WINAPI DllMain(HINSTANCE, DWORD, LPVOID) {
    return TRUE;
}
