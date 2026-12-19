// Vybora Hook (native mod for vodka-rdna pre3)
// Freestanding x64 Windows DLL: no C runtime dependency.
// Loaded by vodka.exe from mods\ before the title starts.
//
// While VyboraOverlay.exe is alive:
//  - swallows F9/F10 from the layer's input polling
//    (the external overlay owns both keys).
// While the overlay F10 menu is open (named event signaled):
//  - hides every key from GetAsyncKeyState / GetKeyState / GetKeyboardState;
//  - hides raw mouse input (GetRawInputData) so the camera/look stops;
//  - zeroes the XInput state returned by XInputGetState (pads stay connected
//    but every button/stick/trigger reads neutral);
//  - hides GetCursorPos (menu mouse look);
//  - the overlay process owns the foreground window and swallows input.
// Every module loaded in the game process gets its import table patched
// (main module immediately, later-loaded modules by a background watcher).

typedef unsigned char BYTE;
typedef unsigned short WORD;
typedef unsigned short WCHAR;
typedef unsigned int UINT;
typedef unsigned int DWORD;
typedef unsigned long long ULONGLONG;
typedef unsigned long long ULONG_PTR;
typedef unsigned long long SIZE_T;
typedef int BOOL;
typedef short SHORT;
typedef void *HANDLE;
typedef void *HMODULE;
typedef void *HINSTANCE;
typedef void *LPVOID;
typedef void *LPSECURITY_ATTRIBUTES;
typedef void *HRAWINPUT;
typedef UINT *PUINT;
typedef DWORD (__stdcall *LPTHREAD_START_ROUTINE)(LPVOID);

#define TRUE 1
#define FALSE 0
#define WINAPI __stdcall
#define DLL_PROCESS_ATTACH 1
#define PAGE_READWRITE 0x04
#define CREATE_SUSPENDED 0x00000004
#define TH32CS_SNAPMODULE 0x00000008
#define TH32CS_SNAPMODULE32 0x00000010
#define INVALID_HANDLE_VALUE ((HANDLE)(long long)-1)

typedef struct { long x; long y; } POINT;
typedef struct { long left; long top; long right; long bottom; } RECT;

typedef struct {
    WORD e_magic;
    WORD e_cblp, e_cp, e_crlc, e_cparhdr, e_minalloc, e_maxalloc, e_ss, e_sp;
    WORD e_csum, e_ip, e_cs, e_lfarlc, e_ovno, e_res[4], e_oemid, e_oeminfo, e_res2[10];
    int e_lfanew;
} IMAGE_DOS_HEADER;

typedef struct {
    DWORD OriginalFirstThunk;
    DWORD TimeDateStamp;
    DWORD ForwarderChain;
    DWORD Name;
    DWORD FirstThunk;
} IMPORT_DESC;

typedef struct {
    DWORD dwSize;
    DWORD th32ModuleID;
    DWORD th32ProcessID;
    DWORD GlblcntUsage;
    DWORD ProccntUsage;
    BYTE *modBaseAddr;
    DWORD modBaseSize;
    HMODULE hModule;
    WCHAR szModule[256];
    WCHAR szExePath[260];
} MODULEENTRY32W;

__declspec(dllimport) HMODULE WINAPI GetModuleHandleW(const WCHAR *name);
__declspec(dllimport) HANDLE WINAPI OpenEventW(DWORD access, BOOL inherit, const WCHAR *name);
__declspec(dllimport) BOOL WINAPI CloseHandle(HANDLE h);
__declspec(dllimport) DWORD WINAPI GetTickCount(void);
__declspec(dllimport) DWORD WINAPI WaitForSingleObject(HANDLE h, DWORD ms);
__declspec(dllimport) BOOL WINAPI VirtualProtect(LPVOID addr, SIZE_T size, DWORD protect, DWORD *old);
__declspec(dllimport) BOOL WINAPI DisableThreadLibraryCalls(HMODULE mod);
__declspec(dllimport) HANDLE WINAPI CreateThread(LPSECURITY_ATTRIBUTES attrs, SIZE_T stack, LPTHREAD_START_ROUTINE start, LPVOID param, DWORD flags, DWORD *tid);
__declspec(dllimport) DWORD WINAPI ResumeThread(HANDLE thread);
__declspec(dllimport) DWORD WINAPI GetCurrentProcessId(void);
__declspec(dllimport) HANDLE WINAPI CreateToolhelp32Snapshot(DWORD flags, DWORD pid);
__declspec(dllimport) BOOL WINAPI Module32FirstW(HANDLE snap, MODULEENTRY32W *me);
__declspec(dllimport) BOOL WINAPI Module32NextW(HANDLE snap, MODULEENTRY32W *me);
__declspec(dllimport) void WINAPI Sleep(DWORD ms);

typedef short (WINAPI *GetAsyncKeyStateFn)(int);
typedef short (WINAPI *GetKeyStateFn)(int);
typedef BOOL (WINAPI *GetKeyboardStateFn)(BYTE *);
typedef UINT (WINAPI *GetRawInputDataFn)(HRAWINPUT, UINT, LPVOID, PUINT, UINT);
typedef DWORD (WINAPI *XInputGetStateFn)(DWORD, LPVOID);
typedef BOOL (WINAPI *GetCursorPosFn)(POINT *);

ULONGLONG _tls_index = 0;
static GetAsyncKeyStateFn g_orig_GetAsyncKeyState = 0;
static GetKeyStateFn g_orig_GetKeyState = 0;
static GetKeyboardStateFn g_orig_GetKeyboardState = 0;
static GetRawInputDataFn g_orig_GetRawInputData = 0;
static XInputGetStateFn g_orig_XInputGetState = 0;
static GetCursorPosFn g_orig_GetCursorPos = 0;
static DWORD g_last_check = 0;
static BOOL g_alive_cached = 0;
static BOOL g_menu_cached = 0;
static HMODULE g_patched[256];
static int g_patched_count = 0;

static void RefreshState(void)
{
    DWORD now = GetTickCount();
    if (g_last_check != 0 && (DWORD)(now - g_last_check) <= 40u) return;
    g_last_check = now;
    HANDLE h = OpenEventW(0x00100000u /* SYNCHRONIZE */, FALSE, L"Local\\VyboraOverlayAlive");
    g_alive_cached = (h != 0);
    if (h != 0) CloseHandle(h);
    h = OpenEventW(0x00100000u /* SYNCHRONIZE */, FALSE, L"Local\\VyboraMenuOpen");
    g_menu_cached = (h != 0 && WaitForSingleObject(h, 0) == 0);
    if (h != 0) CloseHandle(h);
}

static short WINAPI HookGetAsyncKeyState(int vKey)
{
    RefreshState();
    if (g_alive_cached)
    {
        if (g_menu_cached) return 0;
        if (vKey == 0x78 || vKey == 0x79) return 0;
    }
    if (g_orig_GetAsyncKeyState != 0) return g_orig_GetAsyncKeyState(vKey);
    return 0;
}

static short WINAPI HookGetKeyState(int vKey)
{
    RefreshState();
    if (g_alive_cached)
    {
        if (g_menu_cached) return 0;
        if (vKey == 0x78 || vKey == 0x79) return 0;
    }
    if (g_orig_GetKeyState != 0) return g_orig_GetKeyState(vKey);
    return 0;
}

static BOOL WINAPI HookGetKeyboardState(BYTE *lpKeyState)
{
    BOOL r = 0;
    if (g_orig_GetKeyboardState != 0) r = g_orig_GetKeyboardState(lpKeyState);
    RefreshState();
    if (lpKeyState != 0 && g_alive_cached)
    {
        if (g_menu_cached)
        {
            for (int i = 0; i < 256; i++) lpKeyState[i] = 0;
        }
        else
        {
            lpKeyState[0x78] = 0;
            lpKeyState[0x79] = 0;
        }
    }
    return r;
}

static UINT WINAPI HookGetRawInputData(HRAWINPUT hRawInput, UINT uiCommand, LPVOID pData, PUINT pcbSize, UINT cbSizeHeader)
{
    RefreshState();
    if (g_alive_cached && g_menu_cached) return 0xFFFFFFFFu;
    if (g_orig_GetRawInputData != 0) return g_orig_GetRawInputData(hRawInput, uiCommand, pData, pcbSize, cbSizeHeader);
    return 0xFFFFFFFFu;
}

static DWORD WINAPI HookXInputGetState(DWORD dwUserIndex, LPVOID pState)
{
    DWORD result = 1167u; // ERROR_DEVICE_NOT_CONNECTED
    if (g_orig_XInputGetState != 0) result = g_orig_XInputGetState(dwUserIndex, pState);
    RefreshState();
    if (g_alive_cached && g_menu_cached && result == 0 && pState != 0)
    {
        // Keep the packet number (first DWORD), zero the XINPUT_GAMEPAD (12 bytes).
        volatile unsigned char *p = (volatile unsigned char *)pState;
        for (int i = 4; i < 16; i++) p[i] = 0;
    }
    return result;
}

static BOOL WINAPI HookGetCursorPos(POINT *lpPoint)
{
    RefreshState();
    if (g_alive_cached && g_menu_cached) return FALSE;
    if (g_orig_GetCursorPos != 0) return g_orig_GetCursorPos(lpPoint);
    return FALSE;
}

static int NameIs(const char *a, const char *b)
{
    while (*a != 0 && *a == *b) { a++; b++; }
    return *a == *b;
}

static void PatchIat(HMODULE mod)
{
    if (mod == 0) return;
    BYTE *base = (BYTE *)mod;
    IMAGE_DOS_HEADER *dos = (IMAGE_DOS_HEADER *)base;
    if (dos->e_magic != 0x5A4D) return;
    BYTE *nt = base + dos->e_lfanew;
    if (*(DWORD *)nt != 0x00004550u) return;
    WORD magic = *(WORD *)(nt + 4 + 20);
    if (magic != 0x020Bu) return; // PE32+ (x64)
    DWORD importRva = *(DWORD *)(nt + 4 + 20 + 112 + 8);
    if (importRva == 0) return;
    IMPORT_DESC *imp = (IMPORT_DESC *)(base + importRva);
    for (; imp->Name != 0; imp++)
    {
        ULONGLONG *names = (ULONGLONG *)(base + (imp->OriginalFirstThunk != 0 ? imp->OriginalFirstThunk : imp->FirstThunk));
        ULONGLONG *iat = (ULONGLONG *)(base + imp->FirstThunk);
        for (; *names != 0; names++, iat++)
        {
            if ((*names & 0x8000000000000000ULL) != 0) continue;
            BYTE *ibn = base + (DWORD)(*names);
            const char *fn = (const char *)(ibn + 2);
            ULONGLONG replacement = 0;
            if (NameIs(fn, "GetAsyncKeyState"))
            {
                if (g_orig_GetAsyncKeyState == 0) g_orig_GetAsyncKeyState = (GetAsyncKeyStateFn)(ULONG_PTR)(*iat);
                replacement = (ULONGLONG)(ULONG_PTR)&HookGetAsyncKeyState;
            }
            else if (NameIs(fn, "GetKeyState"))
            {
                if (g_orig_GetKeyState == 0) g_orig_GetKeyState = (GetKeyStateFn)(ULONG_PTR)(*iat);
                replacement = (ULONGLONG)(ULONG_PTR)&HookGetKeyState;
            }
            else if (NameIs(fn, "GetKeyboardState"))
            {
                if (g_orig_GetKeyboardState == 0) g_orig_GetKeyboardState = (GetKeyboardStateFn)(ULONG_PTR)(*iat);
                replacement = (ULONGLONG)(ULONG_PTR)&HookGetKeyboardState;
            }
            else if (NameIs(fn, "GetRawInputData"))
            {
                if (g_orig_GetRawInputData == 0) g_orig_GetRawInputData = (GetRawInputDataFn)(ULONG_PTR)(*iat);
                replacement = (ULONGLONG)(ULONG_PTR)&HookGetRawInputData;
            }
            else if (NameIs(fn, "XInputGetState"))
            {
                if (g_orig_XInputGetState == 0) g_orig_XInputGetState = (XInputGetStateFn)(ULONG_PTR)(*iat);
                replacement = (ULONGLONG)(ULONG_PTR)&HookXInputGetState;
            }
            else if (NameIs(fn, "GetCursorPos"))
            {
                if (g_orig_GetCursorPos == 0) g_orig_GetCursorPos = (GetCursorPosFn)(ULONG_PTR)(*iat);
                replacement = (ULONGLONG)(ULONG_PTR)&HookGetCursorPos;
            }
            if (replacement == 0) continue;
            DWORD oldProtect = 0;
            if (VirtualProtect(iat, sizeof(void *), PAGE_READWRITE, &oldProtect))
            {
                *iat = replacement;
                VirtualProtect(iat, sizeof(void *), oldProtect, &oldProtect);
            }
        }
    }
}

static int AlreadyPatched(HMODULE mod)
{
    int n = g_patched_count;
    if (n > 256) n = 256;
    for (int i = 0; i < n; i++)
    {
        if (g_patched[i] == mod) return 1;
    }
    return 0;
}

static void PatchModuleOnce(HMODULE mod)
{
    if (mod == 0) return;
    if (AlreadyPatched(mod)) return;
    if (g_patched_count >= 256) return;
    g_patched[g_patched_count++] = mod;
    PatchIat(mod);
}

static DWORD WINAPI PatchThread(LPVOID param)
{
    param = param;
    for (;;)
    {
        HANDLE snap = CreateToolhelp32Snapshot(TH32CS_SNAPMODULE | TH32CS_SNAPMODULE32, GetCurrentProcessId());
        if (snap != INVALID_HANDLE_VALUE && snap != 0)
        {
            MODULEENTRY32W me;
            me.dwSize = (DWORD)sizeof(MODULEENTRY32W);
            if (Module32FirstW(snap, &me))
            {
                do
                {
                    PatchModuleOnce((HMODULE)me.modBaseAddr);
                } while (Module32NextW(snap, &me));
            }
            CloseHandle(snap);
        }
        Sleep(200);
    }
    return 0;
}

BOOL WINAPI DllMain(HINSTANCE hinst, DWORD reason, LPVOID reserved)
{
    reserved = reserved;
    if (reason == DLL_PROCESS_ATTACH)
    {
        DisableThreadLibraryCalls(hinst);
        HMODULE mainMod = GetModuleHandleW(0);
        PatchModuleOnce(mainMod);
        HANDLE th = CreateThread(0, 0, PatchThread, 0, CREATE_SUSPENDED, 0);
        if (th != 0)
        {
            ResumeThread(th);
            CloseHandle(th);
        }
    }
    return TRUE;
}

BOOL WINAPI DllMainCRTStartup(HINSTANCE hinst, DWORD reason, LPVOID reserved)
{
    return DllMain(hinst, reason, reserved);
}
