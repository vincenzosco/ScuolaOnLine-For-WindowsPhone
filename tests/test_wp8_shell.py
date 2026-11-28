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

    def test_password_is_never_persisted_on_the_device(self):
        store = read(STORE)
        self.assertNotIn("PasswordBox", store)
        self.assertNotIn("login_password", store)
        self.assertIn("SchoolCodeKey", store)
        self.assertIn("UsernameKey", store)
        self.assertIn("IsolatedStorageSettings", store)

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
        self.assertIn("catch (InvalidOperationException)", code)
        self.assertIn("Impossibile aprire il browser", code)

    def test_network_failures_are_reported_not_swallowed(self):
        code = read(CODE)
        modules = read(MODULE_PAGE)
        self.assertIn("ShowLoginError(result.Error)", code)
        self.assertIn("Fail(data, result)", modules)
        self.assertIn("data.Message = result.SessionExpired", modules)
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


if __name__ == "__main__":
    unittest.main()
