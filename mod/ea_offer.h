// The offer id the EA app holds this game under, read from the EA app's own log. For sws_launch.exe and sws_check.exe.
//
// The EA app's copy is started with EAConnectionId / EALicenseToken naming an offer id (sws_launch.cpp,
// set_ea_environment). The same installed game is held under different offer ids by different accounts. Seen on the
// development PC: Origin.OFR.50.0004097 with an EA Play subscription, Origin.OFR.50.0003112 with a purchase from the
// Epic Games Store. Named the wrong one, the EA app writes "Could not find entitlement for contentId [<offer>]" a few
// times, no licence request follows, and the game exits within seconds with no window and no crash (a user's report,
// then reproduced 2026-12-06: an Epic-only account with the mod naming 0004097). Named the right one in launch.ini, the
// same copy started and played a match (2026-12-06).
//
// The offer id is in no file of the install. It is in the EA app's log, in two kinds of line that also name the game's
// content id:
//   [GAME] Issuing launch: workingDirectory[...] offer[<offer>] content[<content id>] gameArgs [...]
//       the EA app itself starting the game (eax::components::launchCheck::ClientLauncher::requestLicenseAndLaunch)
//   Requesting license for offer [<offer>], contentId [<content id>]
//       the game asking for its licence, however it was started (eax::ContentHandlers::requestLicense). This line is
//       not written when the offer is the wrong one, so it only ever names an offer that worked.
// The last such line in the log is taken: what last worked on this PC. The log is plain text, lines in time order,
// tab-separated: number, [time, UTC], PID, TID, level, (function), message. Only the offer id and the line's time are
// taken from it, and the offer id only if it has an offer id's shape.
#pragma once
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <ctype.h>

static const char* const kEaDefaultOffer = "Origin.OFR.50.0004097";   // named when the log says nothing
static const wchar_t* const kEaLogUnderLocalAppData = L"\\Electronic Arts\\EA Desktop\\Logs\\EADesktop.log";

struct EaOfferFound {
    char offer[48];   // e.g. Origin.OFR.50.0003112
    char when[32];    // the line's time as the log writes it, UTC, e.g. 2026-12-06T18:12:50.971Z ("" if it had none)
    int how;          // 1: the EA app started the game under it; 2: the game asked for its licence under it
};

// letters, digits, and . : _ - only; 1 to 40 characters
static bool ea_offer_shaped(const char* s, size_t n) {
    if (!n || n > 40) return false;
    for (size_t i = 0; i < n; i++) if (!isalnum((unsigned char)s[i]) && !strchr(".:_-", s[i])) return false;
    return true;
}
// in [line, end): the text between `open` and the next ']', if `open` is there
static const char* ea_bracket(const char* line, const char* end, const char* open, size_t* len) {
    size_t lo = strlen(open);
    for (const char* p = line; p + lo <= end; p++) {
        if (memcmp(p, open, lo)) continue;
        const char* v = p + lo; const char* c = (const char*)memchr(v, ']', (size_t)(end - v));
        if (!c) return nullptr;
        *len = (size_t)(c - v); return v;
    }
    return nullptr;
}
// The default log's path, or false where there is no LOCALAPPDATA.
static bool ea_log_path(wchar_t* out, size_t n) {
    wchar_t la[MAX_PATH]; DWORD got = GetEnvironmentVariableW(L"LOCALAPPDATA", la, MAX_PATH);
    if (!got || got >= MAX_PATH || wcslen(la) + wcslen(kEaLogUnderLocalAppData) + 1 > n) return false;
    wcscpy_s(out, n, la); wcscat_s(out, n, kEaLogUnderLocalAppData);
    return true;
}
// The offer id of the last line in the log that names this content id with an offer. `path` null: the EA app's log on
// this PC. False if there is no log, it can't be read, or no line names an offer for this game.
static bool ea_offer_from_log(const wchar_t* path, const char* contentId, EaOfferFound* out) {
    wchar_t def[MAX_PATH];
    if (!path) { if (!ea_log_path(def, MAX_PATH)) return false; path = def; }
    size_t idLen = strlen(contentId); if (!idLen || idLen > 30) return false;
    HANDLE f = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr);
    if (f == INVALID_HANDLE_VALUE) return false;
    LARGE_INTEGER size{}; if (!GetFileSizeEx(f, &size)) { CloseHandle(f); return false; }
    const long long kMax = 32ll << 20; long long take = size.QuadPart < kMax ? size.QuadPart : kMax;   // its end is what matters
    LARGE_INTEGER at; at.QuadPart = size.QuadPart - take; SetFilePointerEx(f, at, nullptr, FILE_BEGIN);
    char* text = (char*)malloc((size_t)take + 1); if (!text) { CloseHandle(f); return false; }
    size_t have = 0; DWORD got = 0;
    while (have < (size_t)take && ReadFile(f, text + have, (DWORD)(((size_t)take - have) < (1u << 20) ? ((size_t)take - have) : (1u << 20)), &got, nullptr) && got) have += got;
    CloseHandle(f); text[have] = 0;
    bool found = false;
    for (const char* p = text, *stop = text + have; p < stop;) {
        const char* e = (const char*)memchr(p, '\n', (size_t)(stop - p)); if (!e) e = stop;
        const char* line = p; p = e + 1;
        if (!memchr(line, '\t', (size_t)(e - line))) continue;
        int how = 0; size_t on = 0, cn = 0; const char* o = nullptr; const char* c = nullptr;
        if ((o = ea_bracket(line, e, "Requesting license for offer [", &on)) != nullptr) {   // the game asking for its licence
            how = 2; c = ea_bracket(o, e, "contentId [", &cn);
        } else {   // the EA app's own launch line: "Issuing launch:" then offer[...] and content[...]
            const char* il = nullptr; static const char kIssue[] = "Issuing launch:";
            for (const char* q = line; q + sizeof kIssue - 1 <= e; q++) if (!memcmp(q, kIssue, sizeof kIssue - 1)) { il = q; break; }
            if (!il) continue;
            o = ea_bracket(il, e, " offer[", &on); c = ea_bracket(il, e, " content[", &cn); how = 1;
        }
        if (!o || !c || cn != idLen || memcmp(c, contentId, idLen) || !ea_offer_shaped(o, on)) continue;
        memcpy(out->offer, o, on); out->offer[on] = 0; out->how = how; out->when[0] = 0;
        // the line's time: the first "[2...]" field
        for (const char* q = line; q + 2 < e; q++) {
            if (q[0] != '[' || q[1] != '2') continue;
            const char* r = (const char*)memchr(q, ']', (size_t)(e - q)); size_t tn = r ? (size_t)(r - q - 1) : 0;
            bool ok = tn >= 10 && tn < sizeof out->when;
            for (size_t i = 0; ok && i < tn; i++) if (!isdigit((unsigned char)q[1 + i]) && !strchr("-:.TZ", q[1 + i])) ok = false;
            if (ok) { memcpy(out->when, q + 1, tn); out->when[tn] = 0; }
            break;
        }
        found = true;
    }
    free(text);
    return found;
}
