"""Writes mod/test_profiles/eadesktop_sample.log: a made-up EA app log in the real line format
(number, [time UTC], PID, TID, level, (function), message; tab-separated), for sws_check's licence-lines test
in mod/run_standin.sh. Nothing in it comes from a real log except the shape of the lines. The words in capitals
are what the test looks for: each stands for something that must not reach the report. Several cases are the
second reader's, from the review of PR 57.

    python tools/gen_ealog_fixture.py mod/test_profiles/eadesktop_sample.log
"""
import sys
L = "eax::services::LicenseManager::"
rows = [
    # the EA app starts a copy bought in the Epic Games Store: its launch line (a user folder and arguments in it),
    # the launch request (an argument in it), the game's licence request (a web address in it), the SDK connection
    ("2026-01-10T20:00:00.100Z", "INFO", "eax::components::launchCheck::ClientLauncher::requestLicenseAndLaunch",
     r'[GAME] Issuing launch: workingDirectory[C:\Users\SOMEUSER\Games\STAR WARS Squadrons] offer[Origin.OFR.50.0003112] content[16124549] gameArgs ["-epicusername=EPICNAME" -AUTH_PASSWORD=SHORTPW ]'),
    ("2026-01-10T20:00:00.200Z", "INFO", "eax::components::gameLocalServices::ProcessCoordinator::handleLaunchGame",
     r'Processing launch request: offerId[Origin.OFR.50.0003112] contentId[16124549] exe[C:\Program Files\Electronic Arts\EA Desktop\EA Desktop\EAEgsProxy.exe] args[SECRETLAUNCHARGUMENT]'),
    ("2026-01-10T20:00:20.000Z", "INFO", "eax::ContentHandlers::requestLicense",
     "Requesting license via https://lic.example/path?u=URLUSER for offer [Origin.OFR.50.0003112], contentId [16124549]"),
    ("2026-01-10T20:00:27.000Z", "INFO", "eax::components::gameLocalServices::GlsComponent::Impl::handleGameConnectionChange",
     "[GLS] Game SDK connection changed: sdkName:[OriginSDK] connected[true] id[Origin.OFR.50.0003112]"),
    # another game's licence and SDK connection: not ours
    ("2026-01-10T20:05:00.000Z", "INFO", "eax::ContentHandlers::requestLicense",
     "Requesting license for offer [Origin.OFR.50.0009999], contentId [1999999]"),
    ("2026-01-10T20:05:05.000Z", "INFO", "eax::components::gameLocalServices::GlsComponent::Impl::handleGameConnectionChange",
     "[GLS] Game SDK connection changed: sdkName:[OriginSDK] connected[true] id[Origin.OFR.50.0009999]"),
    # telemetry and presence carry account fields: never, whatever they mention
    ("2026-01-10T20:06:00.000Z", "INFO", "eax::services::telemetry::TelemetryManagerV2::processEvent",
     'Telemetry Event [title_launch]: [{"license":"yes","contentId":"16124549","userId":"TELEMETRYUSER"}]'),
    ("2026-01-10T20:06:01.000Z", "ERROR", "eax::PresenceSystem::setPresence::<lambda_1>::operator ()",
     "[SocialSDK] onUpdatePresence error: code[21] license 16124549 PRESENCEUSER"),
    # a start by the mod: the default offer is asked for and refused. What follows in the next twenty seconds:
    ("2026-01-10T21:00:00.000Z", "INFO", "eax::ContentHandlers::requestLicense",
     "Requesting license for offer [Origin.OFR.50.0004097], contentId [16124549]"),
    ("2026-01-10T21:00:00.010Z", "INFO", L + "requestLicense",
     "Requesting license: requestSource[Origin SDK], slug[star-wars-squadrons], contentId[16124549]."),
    ("2026-01-10T21:00:00.500Z", "WARN", "eax::services::drm::checkLicenseData",
     "Failed to get license data, contentId[16124549], error[Entitlement not found]"),
    ("2026-01-10T21:00:08.000Z", "ERROR", L + "onResponse", "License denied by the server"),          # 8 s after
    ("2026-01-10T21:00:09.000Z", "WARN", "eax::services::drm::checkLicenseData",
     "Failed to get license data, contentId[1999999], error[OTHERGAMEERROR]"),                           # another game's
    ("2026-01-10T21:00:10.000Z", "ERROR", "eax::services::entitlement::refresh",
     "Entitlement refresh failed for user KIND3USER (nucleus 1000123456789)"),                           # names an account
    ("2026-01-10T21:00:11.000Z", "WARN", "SPA",
     "[JS:1] [https://signin.example/login?license=1&state=URLSTATEVALUE] An error occurred"),           # a web address
    ("2026-01-10T21:00:12.000Z", "WARN", "eax::services::cefQtUtils::CefQmlItem::setUrl",
     "setUrl called before browser is initialized, deferring URL: []"),                                   # not about a licence
    ("2026-01-10T21:00:13.000Z", "ERROR", "eax::apps::DesktopComponent::Impl::handleMessage", "Reconcile system config failed."),
    ("2026-01-10T21:00:15.000Z", "FATAL", L + "fail", "License subsystem failed with code 12345678"),   # another level; a number
    ("2026-01-10T21:00:16.000Z", "ERROR", L + "onResponse", "License request denied for offer [Origin.OFR.50.0003112]"),   # names only the offer
    # outside the twenty seconds, with a time that doesn't parse, and with a time that goes backwards
    ("2026-01-10T21:30:00.000Z", "ERROR", L + "onResponse", "License denied by the server, MUCHLATER"),
    ("2026-01-10 21:30:01.000Z", "WARN", L + "onResponse", "License oddly stamped SPACESTAMP"),
    ("2026-01-10T20:59:59.000Z", "WARN", L + "onResponse", "License warning BACKWARDS"),
    # lines of ours with other values in them: only the allowed keys' values are printed
    ("2026-01-10T22:00:00.000Z", "INFO", L + "requestLicense",
     "Requesting license: slug[star-wars-squadrons], contentId[16124549], account[someone@example.com], personaId[PERSONA77], userId[1000999888777], ticket[eyJhbGciOi.eyJzdWIiOiIx.SIGPART]"),
    ("2026-01-10T22:00:05.000Z", "INFO", L + "storeLicense",
     "License stored for contentId[16124549], ticket[ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnop0123456789]"),
    ("2026-01-10T22:00:06.000Z", "INFO", L + "check", "License check LOOSEID a16124549f"),                # the id inside another word
    ("2026-01-10T22:00:07.000Z", "INFO", L + "list", "License check for contentIds [16124549, 1888888, 1777777]"),
    ("2026-01-10T22:00:08.000Z", "INFO", "eax::ContentHandlers::requestLicense", "Requesting license for offer [], contentId [16124549]"),
    # the second reader's cases from PR 58: a name under a content key in a line of ours (must not be printed), and an
    # entitlement line of ours that carries an offer key (not a licence request: that offer isn't "asked for")
    ("2026-01-10T22:00:09.000Z", "WARN", L + "check", "License warning for contentId[16124549] content[JANEQPUBLIC]"),
    ("2026-01-10T22:00:10.000Z", "INFO", "eax::services::entitlement::cache", "Entitlement cached for offer [Origin.OFR.50.0005555], contentId [16124549]"),
    # the mod starting a copy the account holds under another offer (seen 2026-12-06 with an Epic Games Store copy):
    # the EA app finds no entitlement for the offer the mod's launcher names, and no licence request follows.
    # The third line is another game's.
    ("2026-01-10T23:00:00.000Z", "INFO", "eax::domain::model::content::entitlementHelpers::findByContentId",
     "Could not find entitlement for contentId [Origin.OFR.50.0004097]"),
    ("2026-01-10T23:00:00.060Z", "INFO", "eax::domain::model::content::entitlementHelpers::findByContentId",
     "Could not find entitlement for contentId [Origin.OFR.50.0004097]"),
    ("2026-01-10T23:00:00.120Z", "INFO", "eax::domain::model::content::entitlementHelpers::findByContentId",
     "Could not find entitlement for contentId [Origin.OFR.50.0009999]"),
    # then the player starts the game the normal way again: the last line that names an offer for this game, and so
    # the offer the mod's launcher takes (mod/ea_offer.h)
    ("2026-01-10T23:30:00.000Z", "INFO", "eax::components::launchCheck::ClientLauncher::requestLicenseAndLaunch",
     r'[GAME] Issuing launch: workingDirectory[C:\Games\STAR WARS Squadrons] offer[Origin.OFR.50.0003112] content[16124549] gameArgs []'),
    # and after it another game asks for its licence: the last offer line in the log, but not this game's
    ("2026-01-10T23:40:00.000Z", "INFO", "eax::ContentHandlers::requestLicense",
     "Requesting license for offer [Origin.OFR.50.0009999], contentId [1999999]"),
]
def write(path, rows, tail=b""):
    with open(path, "wb") as f:
        f.write(b"\r\n")
        for n, (ts, level, func, msg) in enumerate(rows, 1):
            f.write(("%6d\t[%s]\tPID:  1234\tTID:  5678\t%-8s\t(%s)\t%s\r\n" % (n, ts, level, func, msg)).encode("utf-8"))
        f.write(tail)
    print(path, len(rows) + (1 if tail else 0), "lines written")
write(sys.argv[1], rows, b"a line with no tabs at all, license 16124549 NOTABSLINE " + b"x" * 5000 + b"\r\n")

# A second, short log beside the first (..._sample2.log): the account changed. The game last got its licence as one
# offer, and since then the EA app has found no entitlement for it. The launcher would still name it, and sws_check
# says so and what to do.
rows2 = [
    ("2026-01-11T10:00:00.000Z", "INFO", "eax::ContentHandlers::requestLicense",
     "Requesting license for offer [Origin.OFR.50.0004097], contentId [16124549]"),
    ("2026-01-11T10:00:07.000Z", "INFO", "eax::components::gameLocalServices::GlsComponent::Impl::handleGameConnectionChange",
     "[GLS] Game SDK connection changed: sdkName:[OriginSDK] connected[true] id[Origin.OFR.50.0004097]"),
    ("2026-01-11T10:05:00.000Z", "INFO", "eax::domain::model::content::entitlementHelpers::findByContentId",
     "Could not find entitlement for contentId [Origin.OFR.50.0004097]"),
    ("2026-01-11T10:05:00.060Z", "INFO", "eax::domain::model::content::entitlementHelpers::findByContentId",
     "Could not find entitlement for contentId [Origin.OFR.50.0004097]"),
]
write(sys.argv[1].replace("_sample.log", "_sample2.log"), rows2)

# Three more, for the second review of PR 58 (each was shown failing by a run).
REQ = "eax::ContentHandlers::requestLicense"; NO = "eax::domain::model::content::entitlementHelpers::findByContentId"
def req(ts, offer, content="16124549"): return (ts, "INFO", REQ, "Requesting license for offer [%s], contentId [%s]" % (offer, content))
def no(ts, offer): return (ts, "INFO", NO, "Could not find entitlement for contentId [%s]" % offer)
# 3: other games' refusals come after this game's. They name no game; only this game's offers count, so neither tool
# may blame, or print, another game's offer (or anything else shaped like one).
write(sys.argv[1].replace("_sample.log", "_sample3.log"), [
    req("2026-01-12T10:00:00.000Z", "Origin.OFR.50.0003112"),
    no("2026-01-12T11:00:00.000Z", "Origin.OFR.50.0003112"),
    no("2026-01-12T12:00:00.000Z", "Origin.OFR.50.0009999"),
    no("2026-01-12T12:00:01.000Z", "JANEQOFFER"),
])
# 4: the account changed and changed back. Both known offers have worked and been refused since; the next start takes
# the one refused longest ago, not the default for good.
write(sys.argv[1].replace("_sample.log", "_sample4.log"), [
    req("2026-01-13T10:00:00.000Z", "Origin.OFR.50.0003112"),
    no("2026-01-13T11:00:00.000Z", "Origin.OFR.50.0003112"),
    req("2026-01-13T12:00:00.000Z", "Origin.OFR.50.0004097"),
    no("2026-01-13T13:00:00.000Z", "Origin.OFR.50.0004097"),
])
# 5: twenty other games' offers are refused before this game's lines. They must not fill the table.
write(sys.argv[1].replace("_sample.log", "_sample5.log"),
      [no("2026-01-14T09:00:%02d.000Z" % i, "Other.OFR.%d" % i) for i in range(20)] + [
    req("2026-01-14T10:00:00.000Z", "Origin.OFR.50.0003112"),
    no("2026-01-14T11:00:00.000Z", "Origin.OFR.50.0003112"),
])
