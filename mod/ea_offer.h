// The offer id the EA app holds this game under, read from the EA app's own log. For sws_launch.exe and sws_check.exe.
//
// The EA app's copy is started with EAConnectionId / EALicenseToken naming an offer id (sws_launch.cpp,
// set_ea_environment). The same installed game is held under different offer ids by different accounts. Seen on the
// development PC: Origin.OFR.50.0004097 with an EA Play subscription, Origin.OFR.50.0003112 with a purchase from the
// Epic Games Store. Named the wrong one, the EA app writes "Could not find entitlement for contentId [<offer>]" a few
// times, no licence request follows, and the game exits within seconds with no window and no crash (a user's report,
// then reproduced 2026-12-06: an Epic-only account with the mod naming 0004097). Named the right one, the same copy
// started and played a match (2026-12-06, first by launch.ini, then read from the log as below).
//
// The offer id is in no file of the install. It is in the EA app's log, in two kinds of line that also name the game's
// content id:
//   [GAME] Issuing launch: workingDirectory[...] offer[<offer>] content[<content id>] gameArgs [...]
//       the EA app itself starting the game (eax::components::launchCheck::ClientLauncher::requestLicenseAndLaunch)
//   Requesting license for offer [<offer>], contentId [<content id>]
//       the game asking for its licence, however it was started (eax::ContentHandlers::requestLicense). This line is
//       not written when the offer is the wrong one, so it only ever names an offer that worked.
// and the refusal names the offer alone, with no content id:
//   Could not find entitlement for contentId [<offer>]      (entitlementHelpers::findByContentId; yes, under "contentId")
//
// THIS GAME'S OFFERS are: those the log shows working for this content id, the ones this file knows (kEaKnownOffers),
// and launch.ini's. A refusal counts only for one of those. Any other refusal is another game's (the second review of
// PR 58: counted, another game's refusal named that game's offer in a report players post, hid the popup, and with
// sixteen of them the table held nothing of this game's).
//
// The choice (ea_offer_choose), in order:
//   1. launch.ini's ea_offer, if it has an offer id's shape;
//   2. the offer that last worked, among those the EA app has NOT refused since they last worked;
//   3. otherwise, of this game's offers that have worked plus the known ones, the one refused longest ago (never, if
//      there is one). So each failed start moves on to another offer, and comes round again: with the account changed
//      and changed back, the offer of two changes ago is tried next (the second review's finding 2: before this, two
//      changes left the default named for good).
// The log is plain text, lines in time order, tab-separated: number, [time, UTC], PID, TID, level, (function), message.
// Only offer ids and line times are taken from it, and an offer id only if it has an offer id's shape.
#pragma once
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <ctype.h>

// an EA Play subscription's; an Epic Games Store purchase's. The first is the default.
static const char* const kEaKnownOffers[] = { "Origin.OFR.50.0004097", "Origin.OFR.50.0003112" };
static const char* const kEaDefaultOffer = kEaKnownOffers[0];
static const wchar_t* const kEaLogsUnderLocalAppData = L"\\Electronic Arts\\EA Desktop\\Logs\\";

struct EaOfferChoice {
    char offer[48];          // the offer to name
    int why;                 // 1 launch.ini; 2 the log: the EA app last started the game under it; 3 the log: the game last got
                             // its licence under it; 4 one never refused, where none in the log still works; 5 the one
                             // refused longest ago, every one of this game's having been refused since it last worked
    char when[32];           // for 2 and 3: the line's time as the log writes it, UTC ("" if it had none)
    char refused[48];        // of this game's offers, the one the EA app most lately refused and that hasn't worked since
    char refusedWhen[32];
    bool overrideRefused;    // why 1, and the EA app has found no entitlement for that offer since it last worked
    bool badOverride;        // launch.ini's ea_offer was set and isn't an offer id; it was passed over
};
struct EaOfferSeen { char offer[48]; long ok, no; int how; char okWhen[32], noWhen[32]; };   // ok, no: positions in the log, 0 = never
struct EaOfferTable { EaOfferSeen t[16]; int n; long seq; const char* override; };

// letters, digits, and . : _ - only; 1 to 40 characters
static bool ea_offer_shaped(const char* s, size_t n) {
    if (!n || n > 40) return false;
    for (size_t i = 0; i < n; i++) if (!isalnum((unsigned char)s[i]) && !(s[i] && strchr(".:_-", s[i]))) return false;
    return true;
}
static bool ea_offer_is(const char* a, const char* b, size_t bn) { return strlen(a) == bn && !memcmp(a, b, bn); }
static bool ea_offer_known(const char* o, size_t n) { for (const char* k : kEaKnownOffers) if (ea_offer_is(k, o, n)) return true; return false; }
// in [from, end): the text between `open` and the next ']', if `open` is there
static const char* ea_bracket(const char* from, const char* end, const char* open, size_t* len) {
    size_t lo = strlen(open);
    for (const char* p = from; p + lo <= end; p++) {
        if (memcmp(p, open, lo)) continue;
        const char* v = p + lo; const char* c = (const char*)memchr(v, ']', (size_t)(end - v));
        if (!c) return nullptr;
        *len = (size_t)(c - v); return v;
    }
    return nullptr;
}
static EaOfferSeen* ea_seen_find(EaOfferTable* T, const char* offer, size_t len) {
    for (int i = 0; i < T->n; i++) if (ea_offer_is(T->t[i].offer, offer, len)) return &T->t[i];
    return nullptr;
}
// The entry for an offer, made if need be. A full table gives up the entry untouched longest that is neither a known
// offer nor launch.ini's; only this game's offers come here, so that takes more than a dozen of them in one log.
static EaOfferSeen* ea_seen(EaOfferTable* T, const char* offer, size_t len) {
    EaOfferSeen* e = ea_seen_find(T, offer, len); if (e) return e;
    const int cap = (int)(sizeof T->t / sizeof T->t[0]);
    if (T->n < cap) e = &T->t[T->n++];
    else {
        for (int i = 0; i < cap; i++) {
            EaOfferSeen* x = &T->t[i]; size_t xn = strlen(x->offer);
            if (ea_offer_known(x->offer, xn) || (T->override && ea_offer_is(T->override, x->offer, xn))) continue;
            long last = x->ok > x->no ? x->ok : x->no, elast = e ? (e->ok > e->no ? e->ok : e->no) : 0;
            if (!e || last < elast) e = x;
        }
        if (!e) return nullptr;
    }
    memset(e, 0, sizeof *e); memcpy(e->offer, offer, len); return e;
}
// a line's time, the first "[2...]" field: digits and - : . T Z only
static void ea_line_time(const char* line, const char* e, char* out, size_t n) {
    out[0] = 0;
    for (const char* q = line; q + 2 < e; q++) {
        if (q[0] != '[' || q[1] != '2') continue;
        const char* r = (const char*)memchr(q, ']', (size_t)(e - q)); size_t tn = r ? (size_t)(r - q - 1) : 0;
        bool ok = tn >= 10 && tn < n;
        for (size_t i = 0; ok && i < tn; i++) if (!isdigit((unsigned char)q[1 + i]) && !(q[1 + i] && strchr("-:.TZ", q[1 + i]))) ok = false;
        if (ok) { memcpy(out, q + 1, tn); out[tn] = 0; }
        return;
    }
}
// One log file into the table: where each of this game's offers last worked for this content id, and where it was last
// refused.
static void ea_offer_scan(const wchar_t* path, const char* contentId, EaOfferTable* T) {
    size_t idLen = strlen(contentId); if (!idLen || idLen > 30) return;
    HANDLE f = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr);
    if (f == INVALID_HANDLE_VALUE) return;
    LARGE_INTEGER size{}; if (!GetFileSizeEx(f, &size)) { CloseHandle(f); return; }
    const long long kMax = 32ll << 20; long long take = size.QuadPart < kMax ? size.QuadPart : kMax;   // its end is what matters
    LARGE_INTEGER at; at.QuadPart = size.QuadPart - take; SetFilePointerEx(f, at, nullptr, FILE_BEGIN);
    char* text = (char*)malloc((size_t)take + 1); if (!text) { CloseHandle(f); return; }
    size_t have = 0; DWORD got = 0;
    while (have < (size_t)take && ReadFile(f, text + have, (DWORD)(((size_t)take - have) < (1u << 20) ? ((size_t)take - have) : (1u << 20)), &got, nullptr) && got) have += got;
    CloseHandle(f); text[have] = 0;
    static const char kIssue[] = "Issuing launch:";
    for (const char* p = text, *stop = text + have; p < stop;) {
        const char* e = (const char*)memchr(p, '\n', (size_t)(stop - p)); if (!e) e = stop;
        const char* line = p; p = e + 1;
        if (!memchr(line, '\t', (size_t)(e - line))) continue;
        size_t on = 0, cn = 0; const char* o;
        if ((o = ea_bracket(line, e, "Could not find entitlement for contentId [", &on)) != nullptr) {   // a refusal
            if (!ea_offer_shaped(o, on)) continue;
            // it names no game: it counts only for an offer that is this game's (one seen working, a known one, launch.ini's)
            EaOfferSeen* s = ea_seen_find(T, o, on);
            if (!s && (ea_offer_known(o, on) || (T->override && ea_offer_is(T->override, o, on)))) s = ea_seen(T, o, on);
            if (!s) continue;
            s->no = ++T->seq; ea_line_time(line, e, s->noWhen, sizeof s->noWhen);
            continue;
        }
        int how = 0; const char* c = nullptr;
        if ((o = ea_bracket(line, e, "Requesting license for offer [", &on)) != nullptr) {   // the game asking for its licence
            how = 2; c = ea_bracket(o, e, "contentId [", &cn);
        } else {   // the EA app's own launch line: "Issuing launch:" then offer[...] and content[...]
            const char* il = nullptr;
            for (const char* q = line; q + sizeof kIssue - 1 <= e; q++) if (!memcmp(q, kIssue, sizeof kIssue - 1)) { il = q; break; }
            if (!il) continue;
            o = ea_bracket(il, e, " offer[", &on); c = ea_bracket(il, e, " content[", &cn); how = 1;
        }
        if (!o || !c || cn != idLen || memcmp(c, contentId, idLen) || !ea_offer_shaped(o, on)) continue;
        EaOfferSeen* s = ea_seen(T, o, on); if (!s) continue;
        s->ok = ++T->seq; s->how = how; ea_line_time(line, e, s->okWhen, sizeof s->okWhen);
    }
    free(text);
}
// The offer to name. logPath null: the EA app's log on this PC (its rotated copy EADesktop.bak first, if there is one,
// then EADesktop.log). override: launch.ini's ea_offer, or null or "".
static void ea_offer_choose(const wchar_t* logPath, const char* contentId, const char* override, EaOfferChoice* c) {
    memset(c, 0, sizeof *c);
    static EaOfferTable T; memset(&T, 0, sizeof T);
    bool shaped = override && override[0] && ea_offer_shaped(override, strlen(override));
    T.override = shaped ? override : nullptr;
    if (logPath) ea_offer_scan(logPath, contentId, &T);
    else {
        wchar_t dir[MAX_PATH], p[MAX_PATH]; DWORD got = GetEnvironmentVariableW(L"LOCALAPPDATA", dir, MAX_PATH);
        if (got && got < MAX_PATH && wcslen(dir) + wcslen(kEaLogsUnderLocalAppData) + 16 < MAX_PATH) {
            wcscat_s(dir, kEaLogsUnderLocalAppData);
            swprintf_s(p, L"%lsEADesktop.bak", dir); ea_offer_scan(p, contentId, &T);
            swprintf_s(p, L"%lsEADesktop.log", dir); ea_offer_scan(p, contentId, &T);
        }
    }
    EaOfferSeen* best = nullptr; EaOfferSeen* bad = nullptr;
    for (int i = 0; i < T.n; i++) {
        EaOfferSeen* x = &T.t[i];
        if (x->ok > x->no && (!best || x->ok > best->ok)) best = x;
        if (x->no > x->ok && (!bad || x->no > bad->no)) bad = x;
    }
    if (bad) { strcpy_s(c->refused, bad->offer); strcpy_s(c->refusedWhen, bad->noWhen); }
    if (override && override[0]) {
        if (shaped) {
            EaOfferSeen* s = ea_seen_find(&T, override, strlen(override));
            strcpy_s(c->offer, override); c->why = 1; c->overrideRefused = s && s->no > s->ok; return;
        }
        c->badOverride = true;
    }
    if (best) { strcpy_s(c->offer, best->offer); c->why = best->how == 1 ? 2 : 3; strcpy_s(c->when, best->okWhen); return; }
    // none still works as far as the log knows: of the known offers and those that have worked, the one refused longest
    // ago, a never-refused one first (the known ones in their order)
    const char* pick = nullptr; long pickNo = 0;
    for (const char* k : kEaKnownOffers) {
        EaOfferSeen* s = ea_seen_find(&T, k, strlen(k)); long no = s ? s->no : 0;
        if (!pick || no < pickNo) { pick = k; pickNo = no; }
    }
    for (int i = 0; i < T.n; i++) if (T.t[i].ok && T.t[i].no < pickNo) { pick = T.t[i].offer; pickNo = T.t[i].no; }
    strcpy_s(c->offer, pick); c->why = pickNo ? 5 : 4;
}
// Why that offer, in words (no full stop).
static void ea_offer_why(const EaOfferChoice* c, char* b, size_t n) {
    switch (c->why) {
    case 1: sprintf_s(b, n, "launch.ini's ea_offer"); break;
    case 2: sprintf_s(b, n, "from the EA app's log: the EA app last started the game under it%s%s", c->when[0] ? ", " : "", c->when); break;
    case 3: sprintf_s(b, n, "from the EA app's log: the game last got its licence under it%s%s", c->when[0] ? ", " : "", c->when); break;
    case 4:
        if (c->refused[0]) sprintf_s(b, n, "a known offer: the EA app's log shows none that still works for this game (it found no entitlement for %s%s%s)",
                                     c->refused, c->refusedWhen[0] ? " at " : "", c->refusedWhen);
        else sprintf_s(b, n, "the mod's default: the EA app's log names no offer for this game");
        break;
    default:
        sprintf_s(b, n, "the one refused longest ago: the EA app has found no entitlement for any of this game's offers since it last worked (most lately %s%s%s)",
                  c->refused, c->refusedWhen[0] ? " at " : "", c->refusedWhen);
        break;
    }
}
// What to tell the player, or "" where the choice needs no word. Each case starts with a one-line "Note: ..." (the
// settings app shows the launcher's Note lines under its Launch button) and goes on for a reader of the console.
static void ea_offer_note(const EaOfferChoice* c, char* b, size_t n) {
    b[0] = 0;
    if (c->badOverride)
        strcat_s(b, n, "Note: launch.ini's ea_offer isn't an offer id, so it was passed over.\n"
                       "(An offer id is letters, digits and . : _ - only, with nothing after it on the line.)\n");
    if (c->why == 1 && c->overrideRefused)
        strcat_s(b, n, "Note: the EA app has refused launch.ini's ea_offer since it last worked; if the game closes, delete that line.\n"
                       "(Without it the mod reads the offer from the EA app's log.)\n");
    if (c->why >= 4)
        strcat_s(b, n, "Note: the EA app's log shows no licence that still works for this game; if the game closes, start it once the normal way.\n"
                       "(From the EA app, or from the Epic Games launcher if you bought it there; quit, and try again. The mod reads from the\n"
                       "EA app's log which offer your account holds the game under.)\n");
}
