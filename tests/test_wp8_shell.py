import unittest
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / "ScuolaOnLine"
XAML = APP / "MainPage.xaml"
CODE = APP / "MainPage.xaml.cs"
MODULES = APP / "ModuleCatalog.cs"
MODULE_PAGE = APP / "ModulePage.xaml.cs"
DETAIL_PAGE = APP / "DetailPage.xaml.cs"
PROTOCOL = APP / "Api" / "ApiProtocol.cs"
CLIENT = APP / "Api" / "ScuolaOnLineClient.cs"
STORE = APP / "Api" / "SessionStore.cs"
APP_LOG = APP / "Api" / "AppLog.cs"
LOG_PAGE = APP / "LogPage.xaml.cs"
ERRORS = APP / "ErrorReport.cs"
EXPORT = ROOT / "tools" / "esporta-log.ps1"

EXPECTED_MODULES = {
    "Registro di classe", "Lezioni", "Compiti", "Aula virtuale", "Assenze", "Mensa",
    "Attività extra-scolastica 1", "Attività extra-scolastica 2", "Colloqui",
    "Planner", "Voti", "Pagelle", "Note e comunicazioni", "Avvisi",
    "Messaggi", "Questionari", "Documenti", "Movimenti", "Borsellino",
}


def read(path):
    return path.read_text(encoding="utf-8-sig")


class Wp8ShellTests(unittest.TestCase):
    def test_main_page_contains_native_pivot_and_all_modules(self):
        tree = ET.parse(XAML)
        tags = [node.tag.rsplit("}", 1)[-1] for node in tree.iter()]
        self.assertIn("Pivot", tags)
        source = read(MODULES) + read(CODE)
        missing = sorted(name for name in EXPECTED_MODULES if name not in source)
        self.assertEqual([], missing, f"Moduli mancanti: {missing}")

    def test_login_collects_credentials_and_calls_the_extracted_api(self):
        markup = read(XAML)
        code = read(CODE)
        self.assertIn('x:Name="SchoolCodeBox"', markup)
        self.assertIn('x:Name="UsernameBox"', markup)
        self.assertIn('x:Name="PasswordBox"', markup)
        self.assertIn("client.LoginAsync", code)
        self.assertIn("ScuolaOnLineClient.Shared", code)
        self.assertIn("UsernameBox.Text", code)
        self.assertIn("PasswordBox.Password", code)

    def test_password_is_stored_only_encrypted_for_the_background_tile(self):
        store = read(STORE)
        self.assertNotIn("PasswordBox", store)
        self.assertIn("SchoolCodeKey", store)
        self.assertIn("UsernameKey", store)
        self.assertIn("IsolatedStorageSettings", store)
        credentials = read(APP / "Api" / "CredentialStore.cs")
        self.assertIn("ProtectedData.Protect", credentials)
        self.assertIn("ProtectedData.Unprotect", credentials)
        self.assertIn("credentials.dat", credentials)
        self.assertIn("CredentialStore.Clear", read(CODE))

    def test_live_tiles_cover_flip_iconic_and_cycle_with_wide_support(self):
        manifest = read(APP / "Properties" / "WMAppManifest.xml")
        self.assertIn("<HasLarge>true</HasLarge>", manifest)
        self.assertIn("BackgroundServiceAgent", manifest)
        self.assertIn('Source="ScuolaOnLine.Agent"', manifest)
        self.assertIn("ScuolaOnLine.Agent.ScheduledAgent", manifest)
        updater = read(APP / "Api" / "TileUpdater.cs")
        for token in [
            "FlipTileData", "IconicTileData", "CycleTileData",
            "WideBackContent", "WideBackgroundImage", "WideContent1",
            "CycleImages", "isostore:/Shared/ShellContent",
        ]:
            self.assertIn(token, updater)
        project = read(APP / "ScuolaOnLine.csproj")
        self.assertIn("ScuolaOnLine.Agent.csproj", project)
        self.assertIn("TilePage.xaml", project)

    def test_tile_updates_run_periodically_and_in_the_background(self):
        service = read(APP / "Api" / "TileService.cs")
        self.assertIn("PeriodicTask", service)
        self.assertIn("ScheduledActionService.Add", service)
        self.assertIn("TimeoutMilliseconds = 4000", service)
        self.assertIn("TileState.Save", service)
        self.assertIn("TileUpdater.Apply", service)
        agent = read(ROOT / "ScuolaOnLine.Agent" / "ScheduledAgent.cs")
        self.assertIn("ScheduledTaskAgent", agent)
        self.assertIn("TileService.RefreshInBackground", agent)
        self.assertIn("NotifyComplete", agent)

    def test_lessons_module_uses_the_full_class_history(self):
        client = read(APP / "Api" / "ScuolaOnLineClient.cs")
        self.assertIn('Create("get_class_lex")', client)
        modules = read(MODULE_PAGE)
        self.assertIn("private void LoadLessons", modules)
        self.assertIn('GetLong("giorno", 0)', modules)

    def test_dashboard_reads_homework_grouped_by_child(self):
        code = read(CODE)
        self.assertIn('GetObject("domani_compiti")', code)
        self.assertIn("homeworkByChild.GetList", code)
        self.assertIn('GetString("me")', code)

    def test_class_subjects_and_disabled_menu_names_are_complete(self):
        state = read(APP / "Api" / "AppState.cs")
        self.assertIn('"materieTutte"', state)
        catalog = read(MODULES)
        for name in [
            "Comunicazioni e note", "Note disciplinari", "Borsellino ed estratto conto mensa",
            "Questionari", "Voti periodo", "Voti quotidiani", "Documenti", "Movimenti",
        ]:
            self.assertIn(name, catalog, "Nome menu mancante: " + name)

    def test_attachments_accept_arrays_and_indexed_objects(self):
        json_code = read(APP / "Api" / "Json.cs")
        self.assertIn("public static List<object> AsList", json_code)
        detail = read(APP / "DetailPage.xaml.cs")
        self.assertIn('GetList("allegati")', detail)
        self.assertIn('GetList("al")', detail)

    def test_votes_and_report_card_show_the_overall_average(self):
        modules = read(MODULE_PAGE)
        self.assertIn("Media generale", modules)
        self.assertIn('GetString("media")', modules)
        self.assertIn("esito_finale", modules)
        self.assertIn("giudizio_idoneita", modules)
        self.assertIn("consiglio_orientativo", modules)

    def test_tile_shows_today_tomorrow_and_overall_average(self):
        snapshot = read(APP / "Api" / "TileSnapshot.cs")
        self.assertIn('"data_scadenza"', snapshot)
        self.assertIn('"fatto"', snapshot)
        self.assertIn('"media"', snapshot)
        self.assertIn('"peso"', snapshot)
        self.assertIn("WideBackText", snapshot)
        self.assertIn("MediaLine", snapshot)
        self.assertIn("Media 7,25", read(ROOT / "tests" / "tile_harness.cs"))
        page = read(APP / "TilePage.xaml.cs")
        self.assertIn("TileService.RefreshNow", page)
        self.assertIn("TileUpdater.Pin", page)
        self.assertIn("TileImages.Ensure", page)

    def test_protocol_uses_the_official_endpoint_and_jsonp_wrapper(self):
        protocol = read(PROTOCOL)
        self.assertIn("https://scuolaonline.soluzione-web.it/App2/controller.scuola25.php", protocol)
        self.assertIn('AppId = "solApp16"', protocol)
        self.assertIn('Callback = "response"', protocol)
        self.assertIn("Convert.ToBase64String", protocol)
        self.assertIn("UnwrapJsonp", protocol)

    def test_client_implements_the_extracted_requests(self):
        client = read(CLIENT)
        for method in [
            "login", "get_figli_id", "get_classi", "get_badge", "get_menu",
            "get_oggi_domani", "get_giornata", "get_compiti", "get_voti",
            "get_quad", "get_note", "get_avvisi", "get_messaggi_destinatari",
            "get_documenti", "get_movimenti", "get_borsellino", "get_lezione",
            "get_compito", "get_nota", "get_avviso", "update_documento",
        ]:
            self.assertIn(f'"{method}"', client, f"Metodo mancante: {method}")
        self.assertIn('payload["token"]', client)
        self.assertIn('payload["session"]', client)
        self.assertIn('payload["codeSession"]', client)

    def test_modules_open_native_pages_instead_of_the_browser(self):
        code = read(CODE)
        modules = read(MODULE_PAGE)
        self.assertIn("/ModulePage.xaml?m=", code)
        self.assertIn("/DetailPage.xaml?m=", modules)
        for key in ["registro", "compiti", "assenze", "voti", "pagelle", "note", "avvisi", "messaggi"]:
            self.assertIn(f'case "{key}"', modules, f"Caricamento mancante: {key}")

    def test_official_portal_remains_available_as_fallback(self):
        code = read(CODE)
        self.assertIn("PortalLink.CreateUri(SchoolCodeBox.Text)", code)
        self.assertIn("WebBrowserTask task = new WebBrowserTask { Uri = portalUri };", code)
        self.assertIn("catch (InvalidOperationException ex)", code)
        self.assertIn("Impossibile aprire il browser", code)

    def test_network_failures_are_reported_not_swallowed(self):
        code = read(CODE)
        modules = read(MODULE_PAGE)
        self.assertIn("ErrorReport.Compose(\"Accesso non riuscito\", result.Error)", code)
        self.assertIn("Fail(data, result)", modules)
        self.assertIn("result.SessionExpired", modules)
        self.assertNotRegex(code, r"catch\s*\([^)]*\)\s*\{\s*\}")

    def test_invalid_school_code_reveals_the_code_field_instead_of_silently_failing(self):
        code = read(CODE)
        self.assertIn("MainPivot.SelectedItem = AccessPivot", code)
        self.assertIn("SchoolCodeBox.Focus()", code)

    def test_session_expiry_sends_the_user_back_to_login(self):
        code = read(CODE)
        self.assertIn("HandleExpiredSession", code)
        self.assertIn("client.ClearSession()", code)
        self.assertIn("AppState.Reset()", code)

    def test_detailed_logs_are_written_and_masked(self):
        log = read(APP_LOG)
        client = read(CLIENT)
        self.assertIn('FolderName = "log"', log)
        self.assertIn("IsolatedStorageFile", log)
        self.assertIn("TotalLimit = 15L * 1024 * 1024", log)
        self.assertIn("DeleteAllLocked", log)
        self.assertIn("ApiRequest", client)
        self.assertIn("ApiResponse", client)
        self.assertIn("DescribePayload", log)
        self.assertIn('"password"', log)
        self.assertIn('"token"', log)
        self.assertIn('builder.Append("***")', log)

    def test_errors_point_to_the_log_files(self):
        errors = read(ERRORS)
        code = read(CODE)
        modules = read(MODULE_PAGE)
        details = read(DETAIL_PAGE)
        self.assertIn("LogHintShort", errors)
        self.assertIn("ErrorReport.Compose", code)
        self.assertIn("ErrorReport.LogHintShort", modules)
        self.assertIn("ErrorReport.LogHintShort", details)

    def test_log_page_reads_files_and_exports_them(self):
        page = read(LOG_PAGE)
        xaml = read(APP / "LogPage.xaml")
        self.assertIn("AppLog.GetFileNames", page)
        self.assertIn("AppLog.ReadFile", page)
        self.assertIn("EmailComposeTask", page)
        self.assertIn("AppLog.Clear", page)
        self.assertIn('x:Name="ContentBox"', xaml)

    def test_logging_is_enabled_in_release_builds_too(self):
        log = read(APP_LOG)
        project = read(APP / "ScuolaOnLine.csproj")
        self.assertNotIn("#if DEBUG", log)
        self.assertNotIn("#if !DEBUG", log)
        self.assertIn("Release|AnyCPU", project)
        self.assertIn("TotalLimit", log)

    def test_export_script_copies_logs_to_downloads(self):
        self.assertTrue(EXPORT.exists(), "script di esportazione mancante")
        script = read(EXPORT)
        self.assertIn("ISETool.exe", script)
        self.assertIn("Downloads\\ScuolaOnLine-log", script)
        self.assertIn("70ab0229-2863-4d4d-8709-0e9b26621445", script)

    def test_unhandled_errors_are_logged_and_shown(self):
        app = read(APP / "App.xaml.cs")
        self.assertIn('AppLog.Error("crash"', app)
        self.assertIn("AppLog.LogHint", app)
        self.assertIn("e.Handled = true", app)


if __name__ == "__main__":
    unittest.main()
