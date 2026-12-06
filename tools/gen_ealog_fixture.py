"""Writes mod/test_profiles/eadesktop_sample.log: a made-up EA app log in the real line format
(number, [time UTC], PID, TID, level, (function), message; tab-separated), for sws_check's licence-lines test.
Nothing in it comes from a real log except the shape of the lines."""
import sys
rows = [
    # the EA app starts an Epic-bought copy: its own launch line, then the launch request that carries arguments
    ("2026-01-10T20:00:00.100Z", "INFO", "eax::components::launchCheck::ClientLauncher::requestLicenseAndLaunch",
     r'[GAME] Issuing launch: workingDirectory[C:\Games\STAR WARS Squadrons] offer[Origin.OFR.50.0003112] content[16124549] gameArgs ["C:\Games\STAR WARS Squadrons\starwarssquadrons.exe" ]'),
    ("2026-01-10T20:00:00.200Z", "INFO", "eax::components::gameLocalServices::ProcessCoordinator::handleLaunchGame",
     r'Processing launch request: offerId[Origin.OFR.50.0003112] contentId[16124549] exe[C:\Program Files\Electronic Arts\EA Desktop\EA Desktop\EAEgsProxy.exe] args[SECRETLAUNCHARGUMENT]'),
    ("2026-01-10T20:00:20.000Z", "INFO", "eax::ContentHandlers::requestLicense",
     "Requesting license for offer [Origin.OFR.50.0003112], contentId [16124549]"),
    ("2026-01-10T20:00:27.000Z", "INFO", "eax::components::gameLocalServices::GlsComponent::Impl::handleGameConnectionChange",
     "[GLS] Game SDK connection changed: sdkName:[OriginSDK] connected[true] id[Origin.OFR.50.0003112]"),
    # another game's licence, and its SDK connection: none of this is ours
    ("2026-01-10T20:05:00.000Z", "INFO", "eax::ContentHandlers::requestLicense",
     "Requesting license for offer [Origin.OFR.50.0009999], contentId [1999999]"),
    ("2026-01-10T20:05:05.000Z", "INFO", "eax::components::gameLocalServices::GlsComponent::Impl::handleGameConnectionChange",
     "[GLS] Game SDK connection changed: sdkName:[OriginSDK] connected[true] id[Origin.OFR.50.0009999]"),
    # telemetry and presence carry account fields: never copied, whatever they mention
    ("2026-01-10T20:06:00.000Z", "INFO", "eax::services::telemetry::TelemetryManagerV2::processEvent",
     'Telemetry Event [title_launch]: [{"license":"yes","contentId":"16124549","userId":"TELEMETRYUSER"}]'),
    ("2026-01-10T20:06:01.000Z", "ERROR", "eax::PresenceSystem::setPresence::<lambda_1>::operator ()",
     "[SocialSDK] onUpdatePresence error: code[21] license 16124549 PRESENCEUSER"),
    # a start by the mod: the default offer is asked for and refused
    ("2026-01-10T21:00:00.000Z", "INFO", "eax::ContentHandlers::requestLicense",
     "Requesting license for offer [Origin.OFR.50.0004097], contentId [16124549]"),
    ("2026-01-10T21:00:00.010Z", "INFO", "eax::services::LicenseManager::requestLicense",
     "Requesting license: requestSource[Origin SDK], slug[star-wars-squadrons], contentId[16124549]."),
    ("2026-01-10T21:00:00.500Z", "WARN", "eax::services::drm::checkLicenseData",
     "Failed to get license data, contentId[16124549], error[Entitlement not found]"),
    ("2026-01-10T21:00:01.000Z", "ERROR", "eax::services::LicenseManager::onResponse",
     "License denied by the server"),
    # in the same three seconds: the EA app's unrelated complaints, one with a URL
    ("2026-01-10T21:00:01.200Z", "WARN", "SPA",
     "[JS:1] [https://signin.example/login?launch=1&state=URLSTATEVALUE] An error occurred"),
    ("2026-01-10T21:00:01.300Z", "WARN", "eax::services::cefQtUtils::CefQmlItem::setUrl",
     "setUrl called before browser is initialized, deferring URL: []"),
    ("2026-01-10T21:00:01.400Z", "ERROR", "eax::apps::DesktopComponent::Impl::handleMessage",
     "Reconcile system config failed."),
    # long after: an error that is about a licence but not after a request of ours
    ("2026-01-10T21:30:00.000Z", "ERROR", "eax::services::LicenseManager::onResponse",
     "License denied by the server, much later"),
    # a licence line of ours with an address in it is dropped; one with a long value keeps its text without the value
    ("2026-01-10T22:00:00.000Z", "INFO", "eax::services::LicenseManager::requestLicense",
     "Requesting license: slug[star-wars-squadrons], contentId[16124549], account[someone@example.com]"),
    ("2026-01-10T22:00:05.000Z", "INFO", "eax::services::LicenseManager::storeLicense",
     "License stored for contentId[16124549], ticket[ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnop0123456789]"),
]
with open(sys.argv[1], "wb") as f:
    f.write(b"\r\n")
    for n, (ts, level, func, msg) in enumerate(rows, 1):
        f.write(("%6d\t[%s]\tPID:  1234\tTID:  5678\t%-8s\t(%s)\t%s\r\n" % (n, ts, level, func, msg)).encode("utf-8"))
print(len(rows), "lines written")
